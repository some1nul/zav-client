using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ZavClient;

public sealed class ModrinthFile
{
	[JsonPropertyName("filename")]
	public string Filename { get; set; } = "";

	[JsonPropertyName("url")]
	public string Url { get; set; } = "";

	[JsonPropertyName("primary")]
	public bool Primary { get; set; }

	[JsonPropertyName("hashes")]
	public Dictionary<string, string> Hashes { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	[JsonIgnore]
	public string? Sha512
	{
		get
		{
			if (!Hashes.TryGetValue("sha512", out string value))
			{
				return null;
			}
			return value;
		}
	}

	[JsonIgnore]
	public string? Sha1
	{
		get
		{
			if (!Hashes.TryGetValue("sha1", out string value))
			{
				return null;
			}
			return value;
		}
	}
}
