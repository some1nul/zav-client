namespace ZavClient;

internal sealed record InstalledPack(string Name, string MinecraftVersion, string Loader, string? LoaderVersion, string Format, int InstalledFiles, int SkippedFiles);
