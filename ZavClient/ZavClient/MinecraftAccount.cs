using System;

namespace ZavClient;

internal sealed record MinecraftAccount(string Id, string Name, DateTimeOffset SignedInAt, bool IsOffline = false);
