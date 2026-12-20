using System;
using System.IO;
using System.Windows.Forms;

namespace ZavClientInstaller;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		ApplicationConfiguration.Initialize();
		bool silent = false;
		bool launch = false;
		bool uninstall = false;
		string? directory = null;
		foreach (string arg in args)
		{
			string value = arg.Trim().Trim('"');
			if (value.Equals("/silent", StringComparison.OrdinalIgnoreCase) || value.Equals("--silent", StringComparison.OrdinalIgnoreCase))
			{
				silent = true;
			}
			else if (value.Equals("/launch", StringComparison.OrdinalIgnoreCase) || value.Equals("--launch", StringComparison.OrdinalIgnoreCase))
			{
				launch = true;
			}
			else if (value.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) || value.Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
			{
				uninstall = true;
			}
			else if (value.StartsWith("/dir=", StringComparison.OrdinalIgnoreCase))
			{
				directory = value.Substring(5).Trim();
			}
			else if (value.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase))
			{
				directory = value.Substring(6).Trim();
			}
		}

		string target = string.IsNullOrWhiteSpace(directory)
			? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Zav Client")
			: Path.GetFullPath(directory);

		try
		{
			if (uninstall)
			{
				Installer.Uninstall(target);
				return;
			}
			if (silent)
			{
				Installer.Install(target, null);
				if (launch)
				{
					Installer.Launch(target);
				}
				return;
			}
			Application.Run(new InstallerForm(target, launch));
		}
		catch (Exception ex)
		{
			if (silent)
			{
				throw;
			}
			MessageBox.Show(ex.Message, "Zav Client installer", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
	}
}
