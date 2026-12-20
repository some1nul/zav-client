using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ZavClient;

internal sealed record ZavDeviceCode(string UserCode, string DeviceCode, string VerificationUrl, int ExpiresIn, int Interval);

internal sealed class AuthService
{
	// The official Minecraft Java Launcher app registration works with the
	// legacy Microsoft account device-code endpoints and is already approved
	// by Xbox Live. A private Azure app without that approval gets 401.
	private const string MicrosoftDeviceCodeUrl = "https://login.live.com/oauth20_connect.srf";
	private const string MicrosoftTokenUrl = "https://login.live.com/oauth20_token.srf";
	private const string MicrosoftScope = "service::user.auth.xboxlive.com::MBI_SSL";

	private static readonly JsonSerializerOptions ApiJsonOptions = new JsonSerializerOptions
	{
		PropertyNamingPolicy = null
	};

	private readonly string dataFolder;

	private readonly string clientId;

	private readonly string refreshTokenPath;

	public AuthService(string dataFolder, string clientId)
	{
		this.dataFolder = dataFolder;
		this.clientId = clientId;
		refreshTokenPath = Path.Combine(dataFolder, "microsoft-refresh-token.bin");
	}

	public async Task<MinecraftAccount> SignInAsync(Func<ZavDeviceCode, Task> showDeviceCode, CancellationToken cancellationToken)
	{
		string microsoftToken = await GetMicrosoftAccessTokenAsync(showDeviceCode, cancellationToken);
		using HttpClient http = CreateHttpClient();
		(string xboxToken, string userHash) = await GetXboxTokenAsync(http, microsoftToken);
		string xstsToken = await GetXstsTokenAsync(http, xboxToken);
		string minecraftToken = await GetMinecraftTokenAsync(http, userHash, xstsToken);
		(string id, string name) = await GetMinecraftProfileAsync(http, minecraftToken, cancellationToken);
		MinecraftAccount result = new MinecraftAccount(id, name, DateTimeOffset.UtcNow);
		Directory.CreateDirectory(dataFolder);
		await File.WriteAllTextAsync(Path.Combine(dataFolder, "account.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions
		{
			WriteIndented = true
		}), cancellationToken);
		return result;
	}

	public async Task<MinecraftLaunchSession> GetLaunchSessionAsync(Func<ZavDeviceCode, Task> showDeviceCode, CancellationToken cancellationToken)
	{
		string microsoftToken = await GetMicrosoftAccessTokenAsync(showDeviceCode, cancellationToken);
		using HttpClient http = CreateHttpClient();
		(string xboxToken, string userHash) = await GetXboxTokenAsync(http, microsoftToken);
		string xstsToken = await GetXstsTokenAsync(http, xboxToken);
		string minecraftToken = await GetMinecraftTokenAsync(http, userHash, xstsToken);
		(string id, string name) = await GetMinecraftProfileAsync(http, minecraftToken, cancellationToken);
		return new MinecraftLaunchSession(id, name, minecraftToken);
	}

	public Task SignOutAsync()
	{
		DeleteIfExists(Path.Combine(dataFolder, "account.json"));
		DeleteIfExists(Path.Combine(dataFolder, "microsoft-account.json"));
		DeleteIfExists(Path.Combine(dataFolder, "microsoft-auth.cache"));
		DeleteIfExists(refreshTokenPath);
		return Task.CompletedTask;
	}

	private static HttpClient CreateHttpClient()
	{
		return new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(30.0)
		};
	}

	private async Task<string> GetMicrosoftAccessTokenAsync(Func<ZavDeviceCode, Task> showDeviceCode, CancellationToken cancellationToken)
	{
		string? refreshToken = ReadRefreshToken();
		if (!string.IsNullOrWhiteSpace(refreshToken))
		{
			try
			{
				return await RefreshMicrosoftAccessTokenAsync(http: CreateHttpClient(), refreshToken, cancellationToken);
			}
			catch (AuthFlowException)
			{
				DeleteIfExists(refreshTokenPath);
			}
		}
		using HttpClient http = CreateHttpClient();
		Dictionary<string, string> deviceForm = new Dictionary<string, string>
		{
			{ "client_id", clientId },
			{ "scope", MicrosoftScope },
			{ "response_type", "device_code" }
		};
		using HttpResponseMessage deviceResponse = await PostFormAsync(http, MicrosoftDeviceCodeUrl, deviceForm);
		string deviceBody = await deviceResponse.Content.ReadAsStringAsync(cancellationToken);
		if (!deviceResponse.IsSuccessStatusCode)
		{
			throw new AuthFlowException("Microsoft sign-in could not start: " + ReadJsonError(deviceBody, deviceResponse.ReasonPhrase));
		}
		using JsonDocument deviceDocument = JsonDocument.Parse(deviceBody);
		JsonElement deviceRoot = deviceDocument.RootElement;
		string userCode = RequiredString(deviceRoot, "user_code");
		string deviceCodeValue = RequiredString(deviceRoot, "device_code");
		string verificationUrl = GetString(deviceRoot, "verification_uri") ?? GetString(deviceRoot, "verification_url") ?? "https://www.microsoft.com/link";
		int expiresIn = GetInt(deviceRoot, "expires_in", 900);
		int pollInterval = Math.Max(1, GetInt(deviceRoot, "interval", 5));
		await showDeviceCode(new ZavDeviceCode(userCode, deviceCodeValue, verificationUrl, expiresIn, pollInterval));
		DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
		while (DateTimeOffset.UtcNow < deadline)
		{
			await Task.Delay(TimeSpan.FromSeconds(pollInterval), cancellationToken);
			Dictionary<string, string> tokenForm = new Dictionary<string, string>
			{
				{ "client_id", clientId },
				{ "device_code", deviceCodeValue },
				{ "grant_type", "urn:ietf:params:oauth:grant-type:device_code" }
			};
			using HttpResponseMessage tokenResponse = await PostFormAsync(http, MicrosoftTokenUrl, tokenForm);
			string tokenBody = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);
			if (tokenResponse.IsSuccessStatusCode)
			{
				using JsonDocument tokenDocument = JsonDocument.Parse(tokenBody);
				string accessToken = RequiredString(tokenDocument.RootElement, "access_token");
				string? newRefreshToken = GetString(tokenDocument.RootElement, "refresh_token");
				if (!string.IsNullOrWhiteSpace(newRefreshToken))
				{
					SaveRefreshToken(newRefreshToken);
				}
				return accessToken;
			}
			string error = GetJsonErrorValue(tokenBody);
			if (string.Equals(error, "authorization_pending", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (string.Equals(error, "slow_down", StringComparison.OrdinalIgnoreCase))
			{
				pollInterval = Math.Min(pollInterval + 5, 30);
				continue;
			}
			if (string.Equals(error, "expired_token", StringComparison.OrdinalIgnoreCase))
			{
				throw new AuthFlowException("The Microsoft sign-in code expired. Sign in again.");
			}
			if (string.Equals(error, "access_denied", StringComparison.OrdinalIgnoreCase))
			{
				throw new AuthFlowException("Microsoft sign-in was cancelled or denied.");
			}
			throw new AuthFlowException("Microsoft sign-in failed: " + ReadJsonError(tokenBody, tokenResponse.ReasonPhrase));
		}
		throw new AuthFlowException("Microsoft sign-in timed out. Sign in again.");
	}

	private async Task<string> RefreshMicrosoftAccessTokenAsync(HttpClient http, string refreshToken, CancellationToken cancellationToken)
	{
		Dictionary<string, string> form = new Dictionary<string, string>
		{
			{ "client_id", clientId },
			{ "scope", MicrosoftScope },
			{ "grant_type", "refresh_token" },
			{ "refresh_token", refreshToken }
		};
		using HttpResponseMessage response = await PostFormAsync(http, MicrosoftTokenUrl, form);
		string body = await response.Content.ReadAsStringAsync(cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFlowException("Microsoft sign-in expired. Sign in again.");
		}
		using JsonDocument document = JsonDocument.Parse(body);
		string accessToken = RequiredString(document.RootElement, "access_token");
		string? newRefreshToken = GetString(document.RootElement, "refresh_token");
		if (!string.IsNullOrWhiteSpace(newRefreshToken))
		{
			SaveRefreshToken(newRefreshToken);
		}
		return accessToken;
	}

	private static async Task<HttpResponseMessage> PostFormAsync(HttpClient http, string url, Dictionary<string, string> form)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url)
		{
			Content = new FormUrlEncodedContent(form)
		};
		request.Headers.Accept.ParseAdd("application/json");
		return await http.SendAsync(request);
	}

	private static async Task<(string Token, string UserHash)> GetXboxTokenAsync(HttpClient http, string microsoftToken)
	{
		JsonElement element = await PostJsonAsync(http, "https://user.auth.xboxlive.com/user/authenticate", new
		{
			Properties = new
			{
				AuthMethod = "RPS",
				SiteName = "user.auth.xboxlive.com",
				RpsTicket = microsoftToken
			},
			RelyingParty = "http://auth.xboxlive.com",
			TokenType = "JWT"
		}, "Xbox sign-in");
		string token = RequiredString(element, "Token");
		string userHash = element.GetProperty("DisplayClaims").GetProperty("xui")[0].GetProperty("uhs").GetString() ?? throw new AuthFlowException("Xbox sign-in did not return a user identifier.");
		return (token, userHash);
	}

	private static async Task<string> GetXstsTokenAsync(HttpClient http, string xboxToken)
	{
		JsonElement element = await PostJsonAsync(http, "https://xsts.auth.xboxlive.com/xsts/authorize", new
		{
			Properties = new
			{
				SandboxId = "RETAIL",
				UserTokens = new string[1] { xboxToken }
			},
			RelyingParty = "rp://api.minecraftservices.com/",
			TokenType = "JWT"
		}, "Xbox security check");
		return RequiredString(element, "Token");
	}

	private static async Task<string> GetMinecraftTokenAsync(HttpClient http, string userHash, string xstsToken)
	{
		JsonElement element = await PostJsonAsync(http, "https://api.minecraftservices.com/authentication/login_with_xbox", new
		{
			identityToken = "XBL3.0 x=" + userHash + ";" + xstsToken
		}, "Minecraft sign-in");
		return RequiredString(element, "access_token");
	}

	private static async Task<(string Id, string Name)> GetMinecraftProfileAsync(HttpClient http, string minecraftToken, CancellationToken cancellationToken)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "https://api.minecraftservices.com/minecraft/profile");
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", minecraftToken);
		using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			if (response.StatusCode == HttpStatusCode.NotFound)
			{
				throw new AuthFlowException("This Microsoft account does not have a Minecraft Java profile. Check that the account owns Java Edition or has an active entitlement.");
			}
			if (response.StatusCode == HttpStatusCode.Forbidden)
			{
				throw new AuthFlowException("Minecraft Services refused this app registration. Use Zav Client’s built-in Microsoft Client ID, or register an app approved for Minecraft access.");
			}
			string value = await ReadServiceErrorAsync(response);
			throw new AuthFlowException($"Minecraft profile check failed ({response.StatusCode}): {value}");
		}
		using JsonDocument profile = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), default(JsonDocumentOptions), cancellationToken);
		return (RequiredString(profile.RootElement, "id"), RequiredString(profile.RootElement, "name"));
	}

	private static async Task<JsonElement> PostJsonAsync(HttpClient http, string url, object body, string stage)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url)
		{
			Content = JsonContent.Create(body, null, ApiJsonOptions)
		};
		request.Headers.TryAddWithoutValidation("x-xbl-contract-version", "1");
		request.Headers.Accept.ParseAdd("application/json");
		using HttpResponseMessage response = await http.SendAsync(request);
		if (!response.IsSuccessStatusCode)
		{
			string value = await ReadServiceErrorAsync(response);
			if (response.StatusCode == HttpStatusCode.Forbidden && url.Contains("minecraftservices.com", StringComparison.OrdinalIgnoreCase))
			{
				throw new AuthFlowException("Minecraft Services refused this app registration. Use Zav Client’s built-in Microsoft Client ID, or register an app approved for Minecraft access.");
			}
			if (response.StatusCode == HttpStatusCode.Unauthorized && stage == "Xbox sign-in")
			{
				throw new AuthFlowException("Xbox refused the Microsoft sign-in. Use Zav Client’s built-in Microsoft Client ID; custom client IDs need Xbox Live and Minecraft approval. Also check that this PC’s date and time are correct.");
			}
			throw new AuthFlowException($"{stage} failed ({response.StatusCode}): {value}");
		}
		using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
		return document.RootElement.Clone();
	}

	private string? ReadRefreshToken()
	{
		try
		{
			if (!File.Exists(refreshTokenPath))
			{
				return null;
			}
			byte[] bytes = ProtectedData.Unprotect(File.ReadAllBytes(refreshTokenPath), null, DataProtectionScope.CurrentUser);
			using JsonDocument document = JsonDocument.Parse(bytes);
			string? savedClientId = GetString(document.RootElement, "clientId");
			if (!string.Equals(savedClientId, clientId, StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			return GetString(document.RootElement, "refreshToken");
		}
		catch
		{
			return null;
		}
	}

	private void SaveRefreshToken(string refreshToken)
	{
		try
		{
			Directory.CreateDirectory(dataFolder);
			string json = JsonSerializer.Serialize(new
			{
				clientId,
				refreshToken,
				savedAt = DateTimeOffset.UtcNow
			});
			byte[] protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(json), null, DataProtectionScope.CurrentUser);
			File.WriteAllBytes(refreshTokenPath, protectedBytes);
		}
		catch
		{
		}
	}

	private static void DeleteIfExists(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}

	private static string RequiredString(JsonElement element, string property)
	{
		if (!element.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
		{
			throw new AuthFlowException("The sign-in response did not contain " + property + ".");
		}
		return value.GetString()!;
	}

	private static string? GetString(JsonElement element, string property)
	{
		if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.String)
		{
			return null;
		}
		return value.GetString();
	}

	private static int GetInt(JsonElement element, string property, int fallback)
	{
		if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out JsonElement value))
		{
			return fallback;
		}
		if (value.TryGetInt32(out int result))
		{
			return result;
		}
		return int.TryParse(value.GetString(), out result) ? result : fallback;
	}

	private static string GetJsonErrorValue(string body)
	{
		try
		{
			using JsonDocument document = JsonDocument.Parse(body);
			return GetString(document.RootElement, "error") ?? GetString(document.RootElement, "error_description") ?? GetString(document.RootElement, "message") ?? "";
		}
		catch
		{
			return "";
		}
	}

	private static string ReadJsonError(string body, string? fallback)
	{
		string error = GetJsonErrorValue(body);
		return string.IsNullOrWhiteSpace(error) ? (fallback ?? "Request rejected") : error;
	}

	private static async Task<string> ReadServiceErrorAsync(HttpResponseMessage response)
	{
		_ = 1;
		try
		{
			string body = await response.Content.ReadAsStringAsync();
			string[] properties = new string[5] { "XErr", "errorMessage", "error_description", "message", "error" };
			using JsonDocument document = JsonDocument.Parse(body);
			foreach (string property in properties)
			{
				string? value = GetString(document.RootElement, property);
				if (!string.IsNullOrWhiteSpace(value))
				{
					return value;
				}
			}
		}
		catch
		{
		}
		return response.ReasonPhrase ?? "Request rejected";
	}
}
