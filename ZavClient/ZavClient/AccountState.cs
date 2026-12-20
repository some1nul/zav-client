using System;
using System.IO;
using System.Text.Json;

namespace ZavClient;

// Keeps the saved Microsoft login separate from the account currently used for
// play. Selecting an offline account must never erase the Microsoft session,
// so offline mode is stored in its own file and can be switched back instantly.
internal static class AccountState
{
	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

	public static string ActiveOfflinePath(string root) => Path.Combine(root, "active-offline.json");

	public static string MicrosoftAccountPath(string root) => Path.Combine(root, "microsoft-account.json");

	public static MinecraftAccount? ReadMicrosoft(string root)
	{
		MinecraftAccount? backedUp = ReadJson<MinecraftAccount>(MicrosoftAccountPath(root));
		if (backedUp != null && !backedUp.IsOffline)
		{
			return backedUp;
		}
		MinecraftAccount? current = ReadJson<MinecraftAccount>(Path.Combine(root, "account.json"));
		if (current != null && !current.IsOffline)
		{
			WriteJson(MicrosoftAccountPath(root), current);
			return current;
		}
		return null;
	}

	public static void SaveMicrosoft(string root, MinecraftAccount account)
	{
		Directory.CreateDirectory(root);
		WriteJson(MicrosoftAccountPath(root), account);
		WriteJson(Path.Combine(root, "account.json"), account);
		ClearActiveOffline(root);
	}

	public static OfflineAccount? ReadActiveOffline(string root)
	{
		OfflineAccount? active = ReadJson<OfflineAccount>(ActiveOfflinePath(root));
		if (active != null)
		{
			return active;
		}
		MinecraftAccount? legacy = ReadJson<MinecraftAccount>(Path.Combine(root, "account.json"));
		if (legacy == null || !legacy.IsOffline)
		{
			return null;
		}
		active = new OfflineAccount(legacy.Name, legacy.Id, legacy.SignedInAt);
		WriteJson(ActiveOfflinePath(root), active);
		MinecraftAccount? microsoft = ReadMicrosoft(root);
		if (microsoft != null)
		{
			WriteJson(Path.Combine(root, "account.json"), microsoft);
		}
		else
		{
			Delete(Path.Combine(root, "account.json"));
		}
		return active;
	}

	public static MinecraftAccount? ReadActive(string root)
	{
		OfflineAccount? offline = ReadActiveOffline(root);
		if (offline != null)
		{
			return new MinecraftAccount(offline.Id, offline.Name, DateTimeOffset.UtcNow, IsOffline: true);
		}
		return ReadMicrosoft(root);
	}

	public static void SetActiveOffline(string root, OfflineAccount account)
	{
		Directory.CreateDirectory(root);
		WriteJson(ActiveOfflinePath(root), account);
	}

	public static void ClearActiveOffline(string root)
	{
		Delete(ActiveOfflinePath(root));
	}

	public static bool IsOfflineActive(string root) => File.Exists(ActiveOfflinePath(root));

	public static void DeleteMicrosoftFiles(string root)
	{
		Delete(MicrosoftAccountPath(root));
		Delete(Path.Combine(root, "account.json"));
	}

	private static T? ReadJson<T>(string path) where T : class
	{
		try
		{
			return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) : null;
		}
		catch
		{
			return null;
		}
	}

	private static void WriteJson<T>(string path, T value)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOptions));
		}
		catch
		{
		}
	}

	private static void Delete(string path)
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
}
