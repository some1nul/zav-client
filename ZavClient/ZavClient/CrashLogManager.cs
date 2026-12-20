using System;
using System.IO;
using System.Text;

namespace ZavClient;

internal static class CrashLogManager
{
	private static readonly string LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".zavclient", "launcher-logs");

	public static string WriteLauncherFailure(Exception exception, string source)
	{
		Directory.CreateDirectory(LogDirectory);
		string text = Path.Combine(LogDirectory, $"launcher-{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.log");
		File.WriteAllText(text, $"Zav Client error log{Environment.NewLine}Time: {DateTimeOffset.Now:O}{Environment.NewLine}Source: {source}{Environment.NewLine}{Environment.NewLine}{exception}", Encoding.UTF8);
		return text;
	}

	public static void TryWriteLauncherFailure(Exception exception, string source)
	{
		try
		{
			WriteLauncherFailure(exception, source);
		}
		catch
		{
		}
	}
}
