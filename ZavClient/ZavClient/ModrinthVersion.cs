using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ZavClient;

public sealed class ModrinthVersion
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("project_id")]
	public string ProjectId { get; set; } = "";

	[JsonPropertyName("version_type")]
	public string VersionType { get; set; } = "";

	[JsonPropertyName("dependencies")]
	public List<ModrinthDependency> Dependencies { get; set; } = new List<ModrinthDependency>();

	[JsonPropertyName("files")]
	public List<ModrinthFile> Files { get; set; } = new List<ModrinthFile>();
}
