using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ZavClient;

internal sealed class ModpackInstaller
{
	private readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromMinutes(3L)
	};

	public async Task<InstalledPack> InstallAsync(string archivePath, string instancePath, string? curseForgeApiKey, IProgress<string>? progress, CancellationToken cancellationToken)
	{
		using ZipArchive archive = ZipFile.OpenRead(archivePath);
		ZipArchiveEntry entry = archive.GetEntry("modrinth.index.json");
		ZipArchiveEntry entry2 = archive.GetEntry("manifest.json");
		if (entry == null && entry2 == null)
		{
			throw new InvalidDataException("The archive has no Modrinth or CurseForge manifest.");
		}
		Directory.CreateDirectory(instancePath);
		return (entry == null) ? (await InstallCurseForgeAsync(archive, entry2, instancePath, curseForgeApiKey, progress, cancellationToken)) : (await InstallModrinthAsync(archive, entry, instancePath, progress, cancellationToken));
	}

	private async Task<InstalledPack> InstallModrinthAsync(ZipArchive archive, ZipArchiveEntry manifest, string instancePath, IProgress<string>? progress, CancellationToken ct)
	{
		using Stream stream = manifest.Open();
		CancellationToken cancellationToken = ct;
		using JsonDocument document = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), cancellationToken);
		JsonElement rootElement = document.RootElement;
		int @int = rootElement.GetProperty("formatVersion").GetInt32();
		if (@int != 1)
		{
			throw new InvalidDataException($"Unsupported Modrinth pack format version: {@int}.");
		}
		string name = GetString(rootElement, "name") ?? "Modrinth modpack";
		JsonElement property = rootElement.GetProperty("dependencies");
		string mc = GetString(property, "minecraft") ?? throw new InvalidDataException("The pack manifest does not specify a Minecraft version.");
		string loader = "vanilla";
		string loaderVersion = null;
		string[] array = new string[4] { "fabric-loader", "quilt-loader", "forge", "neoforge" };
		foreach (string text in array)
		{
			if (property.TryGetProperty(text, out var value))
			{
				loader = text.Replace("-loader", "", StringComparison.Ordinal);
				loaderVersion = value.GetString();
				break;
			}
		}
		JsonElement[] files = rootElement.GetProperty("files").EnumerateArray().ToArray();
		int installed = 0;
		int skipped = 0;
		for (int j = 0; j < files.Length; j++)
		{
			ct.ThrowIfCancellationRequested();
			JsonElement element = files[j];
			if (element.TryGetProperty("env", out var value2) && value2.TryGetProperty("client", out var value3) && value3.GetString() == "unsupported")
			{
				skipped++;
				continue;
			}
			string text2 = SafeRelativePath(GetString(element, "path") ?? throw new InvalidDataException("A Modrinth file is missing its path."));
			if (!element.TryGetProperty("downloads", out var value4) || value4.ValueKind != JsonValueKind.Array || value4.GetArrayLength() == 0)
			{
				throw new InvalidDataException("Modrinth file " + text2 + " has no download URL.");
			}
			string sha = GetString(element.GetProperty("hashes"), "sha1") ?? throw new InvalidDataException("Modrinth file " + text2 + " has no SHA-1 hash.");
			JsonElement value5;
			long? expectedSize = (element.TryGetProperty("fileSize", out value5) ? new long?(value5.GetInt64()) : ((long?)null));
			string[] urls = (from x in value4.EnumerateArray()
				select x.GetString() into x
				where !string.IsNullOrWhiteSpace(x)
				select x).ToArray();
			string destination = SafeDestination(instancePath, text2);
			progress?.Report($"Downloading pack files: {j + 1}/{files.Length} — {text2}");
			await DownloadVerifiedAsync(urls, destination, sha, expectedSize, null, ct);
			installed++;
		}
		int num = CopyOverlay(archive, "overrides/", instancePath, ct);
		num += CopyOverlay(archive, "client-overrides/", instancePath, ct);
		return new InstalledPack(name, mc, loader, loaderVersion, "modrinth", installed + num, skipped);
	}

	private async Task<InstalledPack> InstallCurseForgeAsync(ZipArchive archive, ZipArchiveEntry manifest, string instancePath, string? apiKey, IProgress<string>? progress, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiKey))
		{
			throw new InvalidOperationException("CurseForge pack downloads require your CurseForge API key. Add it under Settings, then import the pack again.");
		}
		using Stream stream = manifest.Open();
		CancellationToken cancellationToken = ct;
		using JsonDocument document = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), cancellationToken);
		JsonElement root = document.RootElement;
		if (!root.TryGetProperty("minecraft", out var value) || !value.TryGetProperty("version", out var value2))
		{
			throw new InvalidDataException("The CurseForge manifest does not specify a Minecraft version.");
		}
		string name = GetString(root, "name") ?? "CurseForge modpack";
		string gameVersion = value2.GetString() ?? throw new InvalidDataException("Invalid CurseForge Minecraft version.");
		string id = null;
		if (value.TryGetProperty("modLoaders", out var value3) && value3.GetArrayLength() > 0)
		{
			id = GetString(value3[0], "id");
		}
		(string, string) tuple = ParseCurseForgeLoader(id);
		string loader = tuple.Item1;
		string loaderVersion = tuple.Item2;
		JsonElement[] files = root.GetProperty("files").EnumerateArray().ToArray();
		int installed = 0;
		int skipped = 0;
		using HttpClient api = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(45L)
		};
		api.DefaultRequestHeaders.TryAddWithoutValidation("x-api-key", apiKey.Trim());
		api.DefaultRequestHeaders.UserAgent.ParseAdd("ZavClient/0.6.0");
		for (int i = 0; i < files.Length; i++)
		{
			ct.ThrowIfCancellationRequested();
			JsonElement jsonElement = files[i];
			JsonElement value4;
			bool required = !jsonElement.TryGetProperty("required", out value4) || value4.GetBoolean();
			long projectId = jsonElement.GetProperty("projectID").GetInt64();
			long fileId = jsonElement.GetProperty("fileID").GetInt64();
			progress?.Report($"Looking up CurseForge file {i + 1}/{files.Length}…");
			using HttpResponseMessage response = await api.GetAsync($"https://api.curseforge.com/v1/mods/{projectId}/files/{fileId}", ct);
			if (!response.IsSuccessStatusCode)
			{
				bool flag = !required;
				if (flag)
				{
					HttpStatusCode statusCode = response.StatusCode;
					bool flag2 = (uint)(statusCode - 403) <= 1u;
					flag = flag2;
				}
				if (flag)
				{
					skipped++;
					continue;
				}
				throw new InvalidOperationException((response.StatusCode == HttpStatusCode.Forbidden) ? "CurseForge rejected the API key. Check that it is valid and enabled for modpack downloads." : $"CurseForge could not retrieve file {fileId} for project {projectId} ({response.StatusCode}).");
			}
			Stream utf8Json = await response.Content.ReadAsStreamAsync(ct);
			cancellationToken = ct;
			using JsonDocument fileDocument = await JsonDocument.ParseAsync(utf8Json, default(JsonDocumentOptions), cancellationToken);
			JsonElement property = fileDocument.RootElement.GetProperty("data");
			string text = GetString(property, "downloadUrl");
			if (string.IsNullOrWhiteSpace(text))
			{
				if (!required)
				{
					skipped++;
					continue;
				}
				string text2 = GetString(property, "fileName") ?? fileId.ToString();
				throw new InvalidOperationException("CurseForge marks " + text2 + " as unavailable for direct download. The mod author may require a manual download.");
			}
			string text3 = SafeRelativePath(GetString(property, "fileName") ?? $"{projectId}-{fileId}.jar");
			string destination = SafeDestination(Path.Combine(instancePath, "mods"), text3);
			object obj;
			if (!property.TryGetProperty("hashes", out var value5))
			{
				obj = null;
			}
			else
			{
				JsonElement value7;
				JsonElement element = value5.EnumerateArray().FirstOrDefault((JsonElement h) => h.TryGetProperty("algo", out value7) && value7.GetInt32() == 1);
				obj = ((element.ValueKind == JsonValueKind.Object) ? GetString(element, "value") : null);
			}
			string sha = (string)obj;
			progress?.Report($"Downloading CurseForge files: {i + 1}/{files.Length} — {Path.GetFileName(text3)}");
			await DownloadVerifiedAsync(new string[1] { text }, destination, sha, property.TryGetProperty("fileLength", out var value6) ? new long?(value6.GetInt64()) : ((long?)null), apiKey.Trim(), ct);
			installed++;
		}
		string path = GetString(root, "overrides") ?? "overrides";
		int num = CopyOverlay(archive, SafeRelativePath(path).TrimEnd('/') + "/", instancePath, ct);
		return new InstalledPack(name, gameVersion, loader, loaderVersion, "curseforge", installed + num, skipped);
	}

	private static (string Loader, string? Version) ParseCurseForgeLoader(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return (Loader: "vanilla", Version: null);
		}
		int num = id.IndexOf('-');
		string text = ((num < 0) ? id : id.Substring(0, num));
		object obj;
		if (num >= 0)
		{
			string text2 = id;
			int num2 = num + 1;
			obj = text2.Substring(num2, text2.Length - num2);
		}
		else
		{
			obj = null;
		}
		string item = (string)obj;
		return (Loader: text.ToLowerInvariant() switch
		{
			"fabric" => "fabric", 
			"forge" => "forge", 
			"neoforge" => "neoforge", 
			"quilt" => "quilt", 
			_ => text.ToLowerInvariant(), 
		}, Version: item);
	}

	private async Task DownloadVerifiedAsync(string?[] urls, string destination, string? sha1, long? expectedSize, string? curseForgeKey, CancellationToken ct)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(destination));
		string temporary = destination + ".zavdownload";
		Exception ex = null;
		for (int i = 0; i < urls.Length; i++)
		{
			if (!Uri.TryCreate(urls[i], UriKind.Absolute, out Uri result) || result.Scheme != Uri.UriSchemeHttps)
			{
				ex = new InvalidDataException("A pack contains an invalid or non-HTTPS download URL.");
				continue;
			}
			if (curseForgeKey != null && !result.Host.EndsWith(".forgecdn.net", StringComparison.OrdinalIgnoreCase) && !result.Host.Equals("forgecdn.net", StringComparison.OrdinalIgnoreCase))
			{
				ex = new InvalidDataException("CurseForge returned a download outside its approved CDN host.");
				continue;
			}
			try
			{
				using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, result);
				request.Headers.UserAgent.ParseAdd("ZavClient/0.6.0");
				if (curseForgeKey != null)
				{
					request.Headers.TryAddWithoutValidation("x-api-key", curseForgeKey);
				}
				using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
				response.EnsureSuccessStatusCode();
				if (expectedSize.HasValue)
				{
					long valueOrDefault = expectedSize.GetValueOrDefault();
					long? contentLength = response.Content.Headers.ContentLength;
					if (contentLength.HasValue)
					{
						long valueOrDefault2 = contentLength.GetValueOrDefault();
						if (valueOrDefault2 != valueOrDefault)
						{
							throw new InvalidDataException($"Downloaded file size is wrong (expected {valueOrDefault}, got {valueOrDefault2}).");
						}
					}
				}
				await using (FileStream output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
				{
					await response.Content.CopyToAsync(output, ct);
				}
				long length = new FileInfo(temporary).Length;
				if (expectedSize.HasValue)
				{
					long valueOrDefault3 = expectedSize.GetValueOrDefault();
					if (length != valueOrDefault3)
					{
						throw new InvalidDataException($"Downloaded file size is wrong (expected {valueOrDefault3}, got {length}).");
					}
				}
				if (!string.IsNullOrWhiteSpace(sha1))
				{
					await using FileStream output = File.OpenRead(temporary);
					if (!Convert.ToHexString(await SHA1.HashDataAsync(output, ct)).ToLowerInvariant().Equals(sha1, StringComparison.OrdinalIgnoreCase))
					{
						throw new InvalidDataException("A downloaded file failed its SHA-1 check.");
					}
				}
				File.Move(temporary, destination, overwrite: true);
				return;
			}
			catch (Exception ex2) when (((ex2 is HttpRequestException || ex2 is IOException || ex2 is InvalidDataException) ? 1 : 0) != 0)
			{
				ex = ex2;
				if (File.Exists(temporary))
				{
					File.Delete(temporary);
				}
			}
		}
		throw new IOException("Could not download a modpack file: " + (ex?.Message ?? "No usable download URL."), ex);
	}

	private static int CopyOverlay(ZipArchive archive, string prefix, string target, CancellationToken ct)
	{
		int num = 0;
		foreach (ZipArchiveEntry entry in archive.Entries)
		{
			ct.ThrowIfCancellationRequested();
			if (!entry.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || entry.FullName.EndsWith('/'))
			{
				continue;
			}
			string fullName = entry.FullName;
			int length = prefix.Length;
			string relative = SafeRelativePath(fullName.Substring(length, fullName.Length - length));
			string path = SafeDestination(target, relative);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			using Stream stream = entry.Open();
			using FileStream destination = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
			stream.CopyTo(destination);
			num++;
		}
		return num;
	}

	private static string SafeRelativePath(string path)
	{
		string text = path.Replace('\\', '/');
		if (string.IsNullOrWhiteSpace(text) || text.StartsWith('/') || Path.IsPathRooted(text) || text.Split('/').Any((string part) => (part == ".." || part == ".") ? true : false) || text.Contains(':'))
		{
			throw new InvalidDataException("The modpack contains an unsafe destination path.");
		}
		return text;
	}

	private static string SafeDestination(string baseDirectory, string relative)
	{
		string value = Path.GetFullPath(baseDirectory) + Path.DirectorySeparatorChar;
		string fullPath = Path.GetFullPath(Path.Combine(baseDirectory, relative.Replace('/', Path.DirectorySeparatorChar)));
		if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("The modpack destination escapes its instance folder.");
		}
		return fullPath;
	}

	private static string? GetString(JsonElement element, string property)
	{
		if (!element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
		{
			return null;
		}
		return value.GetString();
	}
}
