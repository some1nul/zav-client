using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ZavClient;

internal static class NetworkCheck
{
	public static async Task<bool> IsOnlineAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
			using HttpResponseMessage response = await client.GetAsync(
				"https://piston-meta.mojang.com/mc/game/version_manifest_v2.json",
				HttpCompletionOption.ResponseHeadersRead,
				cancellationToken);
			return response.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}
}
