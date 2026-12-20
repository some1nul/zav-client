using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ZavClient;

internal static class OfflineAccounts
{
	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

	public static string GetPath(string root)
	{
		return Path.Combine(root, "offline-accounts.json");
	}

	public static List<OfflineAccount> Load(string root)
	{
		try
		{
			string path = GetPath(root);
			if (!File.Exists(path))
			{
				return new List<OfflineAccount>();
			}
			return JsonSerializer.Deserialize<List<OfflineAccount>>(File.ReadAllText(path)) ?? new List<OfflineAccount>();
		}
		catch
		{
			return new List<OfflineAccount>();
		}
	}

	public static void Save(string root, IEnumerable<OfflineAccount> accounts)
	{
		Directory.CreateDirectory(root);
		File.WriteAllText(GetPath(root), JsonSerializer.Serialize(accounts, JsonOptions));
	}

	public static OfflineAccount Create(string name)
	{
		string trimmed = (name ?? "").Trim();
		if (trimmed.Length is < 3 or > 16)
		{
			throw new InvalidOperationException("Player names must be 3-16 characters.");
		}
		if (trimmed.Any((char c) => !char.IsLetterOrDigit(c) && c != '_'))
		{
			throw new InvalidOperationException("Use letters, numbers, and underscores only.");
		}
		return new OfflineAccount(trimmed, CreateId(trimmed), DateTimeOffset.UtcNow);
	}

	// Minecraft's standard offline UUID: UUID.nameUUIDFromBytes("OfflinePlayer:" + name).
	public static string CreateId(string name)
	{
		byte[] hash;
		using (MD5 md5 = MD5.Create())
		{
			hash = md5.ComputeHash(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
		}
		hash[6] = (byte)((hash[6] & 0x0f) | 0x30);
		hash[8] = (byte)((hash[8] & 0x3f) | 0x80);
		string hex = Convert.ToHexString(hash).ToLowerInvariant();
		return hex.Substring(0, 8) + "-" + hex.Substring(8, 4) + "-" + hex.Substring(12, 4) + "-" + hex.Substring(16, 4) + "-" + hex.Substring(20, 12);
	}

	public static void SetActive(string root, OfflineAccount account)
	{
		AccountState.SetActiveOffline(root, account);
	}
}
