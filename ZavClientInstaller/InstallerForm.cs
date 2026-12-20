using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ZavClientInstaller;

internal sealed class InstallerForm : Form
{
	private readonly TextBox pathBox = new TextBox();
	private readonly CheckBox launchBox = new CheckBox();
	private readonly Button installButton = new Button();
	private readonly Label status = new Label();

	public InstallerForm(string target, bool launchAfter)
	{
		Text = "Zav Client Setup";
		StartPosition = FormStartPosition.CenterScreen;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		ClientSize = new Size(560, 320);
		BackColor = Color.FromArgb(11, 14, 21);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9.5f);

		PictureBox logo = new PictureBox
		{
			SizeMode = PictureBoxSizeMode.Zoom,
			Size = new Size(48, 48),
			Location = new Point(24, 20),
			BackColor = Color.Transparent
		};
		using (Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZavClientInstaller.ZavLogo.png"))
		{
			if (stream != null)
			{
				using Image loaded = Image.FromStream(stream);
				logo.Image = new Bitmap(loaded);
			}
		}
		Controls.Add(logo);

		Controls.Add(new Label
		{
			Text = "ZAV CLIENT",
			Font = new Font("Segoe UI Black", 22f, FontStyle.Bold),
			ForeColor = Color.FromArgb(224, 222, 255),
			AutoSize = true,
			Location = new Point(84, 20)
		});
		Controls.Add(new Label
		{
			Text = "Installs for this Windows user with Start Menu and desktop shortcuts. No administrator rights needed.",
			ForeColor = Color.FromArgb(160, 172, 194),
			AutoSize = true,
			Location = new Point(86, 50)
		});

		Controls.Add(new Label
		{
			Text = "Install folder",
			ForeColor = Color.FromArgb(166, 152, 255),
			Font = new Font("Segoe UI", 8f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(28, 94)
		});
		pathBox.Text = target;
		pathBox.Location = new Point(28, 116);
		pathBox.Size = new Size(504, 28);
		pathBox.BackColor = Color.FromArgb(22, 26, 42);
		pathBox.ForeColor = Color.White;
		Controls.Add(pathBox);

		launchBox.Text = "Launch Zav Client when installation finishes";
		launchBox.Checked = launchAfter;
		launchBox.Location = new Point(28, 158);
		launchBox.Size = new Size(380, 24);
		Controls.Add(launchBox);

		installButton.Text = "INSTALL";
		installButton.Location = new Point(28, 202);
		installButton.Size = new Size(160, 42);
		installButton.FlatStyle = FlatStyle.Flat;
		installButton.FlatAppearance.BorderSize = 0;
		installButton.BackColor = Color.FromArgb(126, 99, 255);
		installButton.ForeColor = Color.White;
		installButton.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
		installButton.Cursor = Cursors.Hand;
		installButton.Click += delegate
		{
			try
			{
				string folder = pathBox.Text.Trim();
				if (string.IsNullOrWhiteSpace(folder))
				{
					status.Text = "Choose an install folder.";
					return;
				}
				installButton.Enabled = false;
				pathBox.ReadOnly = true;
				Installer.Install(folder, SetStatus);
				if (launchBox.Checked)
				{
					Installer.Launch(folder);
				}
				status.Text = "Installed with Start Menu and desktop shortcuts. Your saved sign-in and profiles were left untouched.";
			}
			catch (Exception ex)
			{
				status.Text = "Install failed: " + ex.Message;
				installButton.Enabled = true;
				pathBox.ReadOnly = false;
			}
		};
		Controls.Add(installButton);

		status.Text = "Ready to install in " + target;
		status.Location = new Point(28, 264);
		status.Size = new Size(504, 36);
		status.ForeColor = Color.FromArgb(164, 174, 193);
		Controls.Add(status);
	}

	private void SetStatus(string message)
	{
		if (!IsDisposed && IsHandleCreated)
		{
			BeginInvoke(delegate
			{
				status.Text = message;
			});
		}
	}
}

internal static class Installer
{
	public const string ExeName = "ZavClient.exe";

	public static void Install(string targetDirectory, Action<string>? progress)
	{
		string folder = Path.GetFullPath(targetDirectory);
		Directory.CreateDirectory(folder);
		progress?.Invoke("Copying Zav Client…");
		ExtractResource("ZavClientInstaller.ZavClient.exe", Path.Combine(folder, ExeName));
		ExtractResource("ZavClientInstaller.README-ZavClient.txt", Path.Combine(folder, "README-ZavClient.txt"));
		CreateShortcut(folder);
		progress?.Invoke("Zav Client is ready.");
	}

	public static void Launch(string targetDirectory)
	{
		string executable = Path.Combine(Path.GetFullPath(targetDirectory), ExeName);
		Process.Start(new ProcessStartInfo
		{
			FileName = executable,
			WorkingDirectory = Path.GetDirectoryName(executable),
			UseShellExecute = true
		});
	}

	public static void Uninstall(string targetDirectory)
	{
		string folder = Path.GetFullPath(targetDirectory);
		foreach (string shortcut in ShortcutPaths())
		{
			if (File.Exists(shortcut))
			{
				File.Delete(shortcut);
			}
		}
		foreach (string name in new[] { ExeName, "README-ZavClient.txt" })
		{
			string path = Path.Combine(folder, name);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0)
		{
			Directory.Delete(folder);
		}
	}

	private static void ExtractResource(string name, string destination)
	{
		using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
		if (stream == null)
		{
			throw new InvalidOperationException("The installer is missing the embedded " + name + " resource.");
		}
		using FileStream output = File.Create(destination);
		stream.CopyTo(output);
	}

	private static void CreateShortcut(string targetDirectory)
	{
		List<string> paths = ShortcutPaths().ToList();
		foreach (string path in paths)
		{
			string? parent = Path.GetDirectoryName(path);
			if (!string.IsNullOrWhiteSpace(parent))
			{
				Directory.CreateDirectory(parent);
			}
		}
		Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
		if (shellType == null)
		{
			return;
		}
		object shell = Activator.CreateInstance(shellType)!;
		foreach (string path in paths)
		{
			object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path })!;
			Type shortcutType = shortcut.GetType();
			shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { Path.Combine(targetDirectory, ExeName) });
			shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { targetDirectory });
			shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { Path.Combine(targetDirectory, ExeName) + ",0" });
			shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Zav Client" });
			shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, Array.Empty<object>());
		}
	}

	private static IEnumerable<string> ShortcutPaths()
	{
		string startMenu = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
		if (!string.IsNullOrWhiteSpace(startMenu))
		{
			yield return Path.Combine(startMenu, "Programs", "Zav Client.lnk");
		}
		string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
		if (!string.IsNullOrWhiteSpace(desktop))
		{
			yield return Path.Combine(desktop, "Zav Client.lnk");
		}
	}
}
