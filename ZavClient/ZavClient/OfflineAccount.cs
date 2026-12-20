using System;

namespace ZavClient;

internal sealed record OfflineAccount(string Name, string Id, DateTimeOffset CreatedAt);
