using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Installer.Forge;
using CmlLib.Core.Installer.NeoForge;
using CmlLib.Core.Installer.NeoForge.Installers;
using CmlLib.Core.Installers;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;
using CmlLib.Core.ProcessBuilder;
using Microsoft.VisualBasic.Devices;

namespace ZavClient;

public sealed class MainForm : Form
{
	private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".zavclient");

	private readonly ComboBox versions = new ComboBox();

	private readonly Label status = new Label();

	private readonly Label account = new Label();

	private readonly FlowLayoutPanel profiles = new FlowLayoutPanel();

	private readonly Button launch = new Button();

	private readonly Button signIn = new Button();

	private readonly Button offline = new Button();

	private readonly NumericUpDown ramAllocation = new NumericUpDown();

	private readonly TextBox apiKeyBox = new TextBox();

	private readonly Panel overviewPage = new Panel();

	private readonly Panel settingsPage = new Panel();

	private readonly Label settingsConnection = new Label();

	private readonly Label settingsAccount = new Label();

	private readonly Button importPackButton = new Button();

	// Fixed app identity: everyone signs in with their own Microsoft account
	// using the official Minecraft Java launcher registration.
	private const string DefaultMicrosoftClientId = "00000000402B5328";

	private readonly List<Label> navigation = new List<Label>();

	private readonly Image brandLogo;

	private string selectedVersion = "1.21.4";

	private string? selectedProfilePath;

	private readonly Dictionary<Panel, bool> profileCards = new Dictionary<Panel, bool>();

	private readonly Panel titleBar = new Panel();

	private readonly Label connectionBadge = new Label();

	private readonly Button windowMinimize = new Button();

	private readonly Button windowMaximize = new Button();

	private readonly Button windowClose = new Button();

	private bool hasInternet = true;

	private const int WM_NCLBUTTONDOWN = 0x00A1;

	private const int HT_CAPTION = 0x0002;

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	public MainForm()
	{
		Text = "Zav Client";
		base.Name = "ZavClient";
		base.ShowIcon = true;
		base.ShowInTaskbar = true;
		base.StartPosition = FormStartPosition.CenterScreen;
		MinimumSize = new Size(940, 620);
		base.Size = new Size(1120, 740);
		BackColor = Color.FromArgb(11, 14, 21);
		base.FormBorderStyle = FormBorderStyle.Sizable;
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 10f);
		DoubleBuffered = true;
		using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("ZavClient.Assets.ZavClient.ico") ?? throw new InvalidOperationException("The Zav Client application icon is missing."))
		{
			base.Icon = new Icon(stream);
		}
		using (Stream stream2 = typeof(MainForm).Assembly.GetManifestResourceStream("ZavClient.Assets.ZavLogo.png") ?? throw new InvalidOperationException("The Zav Client logo resource is missing."))
		{
			using Image original = Image.FromStream(stream2);
			brandLogo = new Bitmap(original);
		}
		Directory.CreateDirectory(root);
		AccountState.ReadActiveOffline(root);
		BuildLayout();
		LoadProfiles();
		RefreshAccountDisplay();
		RefreshPlayButton();
		_ = LoadAvailableVersionsAsync();
		_ = RefreshConnectionStateAsync();
	}

	private void BuildLayout()
	{
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 2,
			RowCount = 1,
			Padding = new Padding(18)
		};
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 224f));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		base.Controls.Add(tableLayoutPanel);

		Panel panel = PanelCard();
		panel.Dock = DockStyle.Fill;
		panel.Padding = new Padding(18);
		tableLayoutPanel.Controls.Add(panel, 0, 0);

		panel.Controls.Add(new PictureBox
		{
			Image = brandLogo,
			SizeMode = PictureBoxSizeMode.Zoom,
			Size = new Size(42, 42),
			Location = new Point(13, 14),
			BackColor = Color.Transparent
		});
		panel.Controls.Add(new Label
		{
			Text = "ZAV",
			Font = new Font("Segoe UI Black", 25f, FontStyle.Bold),
			ForeColor = Color.FromArgb(224, 222, 255),
			AutoSize = true,
			Location = new Point(61, 13)
		});
		panel.Controls.Add(new Label
		{
			Text = "CLIENT  /  JAVA EDITION",
			ForeColor = Color.FromArgb(142, 153, 175),
			Font = new Font("Segoe UI", 8f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(64, 51)
		});

		FlowLayoutPanel navPanel = new FlowLayoutPanel
		{
			Location = new Point(14, 120),
			Width = 178,
			Height = 190,
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			BackColor = Color.Transparent
		};
		navigation.Add(NavItem("⌂   Overview", active: true));
		navigation.Add(NavItem("▦   Installations", active: false));
		navigation.Add(NavItem("⬡   Modpacks", active: false));
		navigation.Add(NavItem("⚙   Settings", active: false));
		navigation[0].Click += delegate
		{
			ActivateNav(0);
			SetStatus("Choose a Minecraft version or pick a profile to continue.");
			launch.Focus();
		};
		navigation[1].Click += delegate
		{
			ActivateNav(1);
			SetStatus("Choose a Minecraft version for a new profile, or select an existing profile below.");
			versions.Focus();
			versions.DroppedDown = true;
		};
		navigation[2].Click += async delegate
		{
			ActivateNav(2);
			await ImportPackAsync();
		};
		navigation[3].Click += async delegate
		{
			ActivateNav(3);
			await OpenSettingsAsync();
		};
		foreach (Label item in navigation)
		{
			navPanel.Controls.Add(item);
		}
		panel.Controls.Add(navPanel);

		account.Text = "◉  Microsoft account\n     Not signed in";
		account.ForeColor = Color.FromArgb(163, 173, 191);
		account.Font = new Font("Segoe UI", 9f);
		account.Dock = DockStyle.Bottom;
		account.Height = 54;
		account.TextAlign = ContentAlignment.MiddleLeft;
		account.Cursor = Cursors.Hand;
		account.Click += async delegate { await SignInOrOutAsync(); };
		panel.Controls.Add(account);

		TableLayoutPanel content = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 4,
			Padding = new Padding(24, 10, 4, 8),
			BackColor = Color.Transparent
		};
		content.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
		content.RowStyles.Add(new RowStyle(SizeType.Absolute, 204f));
		content.RowStyles.Add(new RowStyle(SizeType.Absolute, 78f));
		content.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.Controls.Add(content, 1, 0);

		Panel header = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Color.Transparent
		};
		header.Controls.Add(new Label
		{
			Text = "Your Minecraft, your way.",
			Font = new Font("Segoe UI Semibold", 19f, FontStyle.Bold),
			ForeColor = Color.White,
			AutoSize = true,
			Location = new Point(0, 7)
		});
		signIn.Text = "SIGN IN";
		signIn.Width = 120;
		signIn.Height = 40;
		signIn.Dock = DockStyle.Right;
		signIn.FlatStyle = FlatStyle.Flat;
		signIn.FlatAppearance.BorderColor = Color.FromArgb(62, 70, 88);
		signIn.BackColor = Color.FromArgb(29, 36, 51);
		signIn.ForeColor = Color.FromArgb(222, 229, 241);
		signIn.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
		signIn.Cursor = Cursors.Hand;
		signIn.Click += async delegate { await SignInOrOutAsync(); };
		header.Controls.Add(signIn);
		content.Controls.Add(header, 0, 0);

		Panel hero = PanelCard();
		hero.Dock = DockStyle.Fill;
		hero.Padding = new Padding(24);
		content.Controls.Add(hero, 0, 1);
		hero.Controls.Add(new Label
		{
			Text = "JAVA EDITION  •  PROFILE",
			ForeColor = Color.FromArgb(166, 152, 255),
			Font = new Font("Segoe UI", 9f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(23, 18)
		});
		hero.Controls.Add(new Label
		{
			Text = "Ready for your next world?",
			ForeColor = Color.White,
			Font = new Font("Segoe UI Semibold", 20f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(20, 45)
		});
		hero.Controls.Add(new Label
		{
			Text = "Choose a game version. Your mods stay with their profile.",
			ForeColor = Color.FromArgb(160, 172, 194),
			AutoSize = true,
			Location = new Point(23, 88)
		});
		versions.DropDownStyle = ComboBoxStyle.DropDown;
		versions.Location = new Point(23, 127);
		versions.Size = new Size(260, 34);
		versions.Font = new Font("Segoe UI", 10f);
		versions.Items.AddRange("1.21.11", "1.21.10", "1.21.8", "1.21.5", "1.21.4", "1.21.1", "1.20.6", "1.20.4", "1.20.1", "1.19.4", "1.18.2", "1.16.5", "Latest release");
		versions.Text = selectedVersion;
		versions.SelectedIndexChanged += delegate { selectedVersion = versions.Text; };
		versions.Leave += delegate { selectedVersion = versions.Text; };
		hero.Controls.Add(versions);

		launch.Text = "▶   PLAY";
		launch.Size = new Size(210, 48);
		launch.Location = new Point(302, 119);
		launch.FlatStyle = FlatStyle.Flat;
		launch.FlatAppearance.BorderSize = 0;
		launch.BackColor = Color.FromArgb(126, 99, 255);
		launch.ForeColor = Color.White;
		launch.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
		launch.Cursor = Cursors.Hand;
		launch.Click += async delegate { await PlayAsync(); };
		hero.Controls.Add(launch);

		FlowLayoutPanel actions = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			BackColor = Color.Transparent,
			Padding = new Padding(0, 12, 0, 0)
		};
		Button addFabric = ActionButton("＋  Add Fabric profile", 208);
		addFabric.Click += async delegate { await InstallFabricAsync(); };
		actions.Controls.Add(addFabric);
		Button importModpack = ActionButton("⇧  Import modpack", 190);
		importModpack.Click += async delegate { await ImportPackAsync(); };
		actions.Controls.Add(importModpack);
		Button openFolder = ActionButton("↗  Open game folder", 190);
		openFolder.Click += delegate { OpenFolder(); };
		actions.Controls.Add(openFolder);
		Button fpsOptions = ActionButton("⚡  FPS options", 150);
		fpsOptions.Click += async delegate { await OptimizeSelectedProfileAsync(); };
		actions.Controls.Add(fpsOptions);
		content.Controls.Add(actions, 0, 2);

		Panel profilesPanel = PanelCard();
		profilesPanel.Dock = DockStyle.Fill;
		profilesPanel.Padding = new Padding(20);
		content.Controls.Add(profilesPanel, 0, 3);
		profilesPanel.Controls.Add(new Label
		{
			Text = "YOUR PROFILES",
			ForeColor = Color.White,
			Font = new Font("Segoe UI", 11f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(18, 14)
		});
		status.Text = "Select a version or import a modpack to get started.";
		status.ForeColor = Color.FromArgb(164, 174, 193);
		status.AutoSize = true;
		status.Location = new Point(18, 41);
		profilesPanel.Controls.Add(status);
		profiles.Location = new Point(14, 72);
		profiles.Size = new Size(760, 250);
		profiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
		profiles.AutoScroll = true;
		profiles.FlowDirection = FlowDirection.TopDown;
		profiles.WrapContents = false;
		profiles.BackColor = Color.Transparent;
		profilesPanel.Controls.Add(profiles);
	}

	private Task OpenSettingsAsync()
	{
		string currentKey = ReadCurseForgeApiKey();
		DialogResult result = MessageBox.Show(
			this,
			(currentKey == null) ? "Set up a CurseForge API key? This is needed to install CurseForge packs." : "Change or remove your saved CurseForge API key?",
			"CurseForge API key",
			(currentKey == null) ? MessageBoxButtons.YesNo : MessageBoxButtons.YesNoCancel,
			MessageBoxIcon.Asterisk,
			MessageBoxDefaultButton.Button1);

		switch (result)
		{
			case DialogResult.Yes:
				using (SecretPromptDialog prompt = new SecretPromptDialog(
					"CurseForge API key",
					"Paste your API key from your CurseForge developer account. Zav encrypts it for this Windows account."))
				{
					if (prompt.ShowDialog(this) == DialogResult.OK)
					{
						SaveCurseForgeApiKey(prompt.Value);
						SetStatus("CurseForge API key saved for this Windows account.");
					}
				}
				break;
			case DialogResult.No:
				if (currentKey != null)
				{
					DeleteCurseForgeApiKey();
					SetStatus("CurseForge API key removed.");
				}
				break;
		}
		return Task.CompletedTask;
	}

	private static int GetTotalRamMb()
	{
		try
		{
			return (int)(new ComputerInfo().TotalPhysicalMemory / 1048576);
		}
		catch
		{
			return 8192;
		}
	}

	private int LoadRamSetting()
	{
		int total = GetTotalRamMb();
		int maximum = Math.Max(2048, Math.Min(32768, total - 512));
		int automatic = Math.Clamp(total / 2, 2048, Math.Min(8192, maximum));
		try
		{
			string path = Path.Combine(root, "settings.json");
			if (File.Exists(path))
			{
				using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
				if (document.RootElement.TryGetProperty("ramMb", out JsonElement value) && value.TryGetInt32(out int saved))
				{
					return Math.Clamp(saved, 1024, maximum);
				}
			}
		}
		catch
		{
		}
		return Math.Clamp(automatic, 1024, maximum);
	}

	private void SaveRamSetting(int megabytes)
	{
		try
		{
			Directory.CreateDirectory(root);
			File.WriteAllText(Path.Combine(root, "settings.json"), JsonSerializer.Serialize(new { ramMb = megabytes }, new JsonSerializerOptions { WriteIndented = true }));
		}
		catch
		{
		}
	}

	private static Panel PanelCard()
	{
		return new Panel
		{
			BackColor = Color.FromArgb(22, 28, 41),
			BorderStyle = BorderStyle.FixedSingle
		};
	}

	private static Label NavItem(string text, bool active)
	{
		return new Label
		{
			Text = text,
			AutoSize = false,
			Width = 172,
			Height = 43,
			TextAlign = ContentAlignment.MiddleLeft,
			Padding = new Padding(12, 0, 0, 0),
			ForeColor = (active ? Color.White : Color.FromArgb(157, 168, 189)),
			BackColor = (active ? Color.FromArgb(48, 45, 77) : Color.Transparent),
			Margin = new Padding(0, 0, 0, 7),
			Font = new Font("Segoe UI", 9f, active ? FontStyle.Bold : FontStyle.Regular),
			Cursor = Cursors.Hand
		};
	}

	private void ActivateNav(int selected)
	{
		for (int i = 0; i < navigation.Count; i++)
		{
			bool active = i == selected;
			navigation[i].BackColor = (active ? Color.FromArgb(48, 45, 77) : Color.Transparent);
			navigation[i].ForeColor = (active ? Color.White : Color.FromArgb(157, 168, 189));
			navigation[i].Font = new Font("Segoe UI", 9f, active ? FontStyle.Bold : FontStyle.Regular);
		}
	}

	private void DeleteCurseForgeApiKey()
	{
		try
		{
			string path = Path.Combine(root, "curseforge.key");
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}

	private static Button ActionButton(string text, int width)
	{
		Button button = new Button();
		button.Text = text;
		button.Width = width;
		button.Height = 42;
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderColor = Color.FromArgb(62, 70, 88);
		button.FlatAppearance.BorderSize = 1;
		button.BackColor = Color.FromArgb(29, 36, 51);
		button.ForeColor = Color.FromArgb(222, 229, 241);
		button.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
		button.Cursor = Cursors.Hand;
		button.Margin = new Padding(0, 0, 10, 0);
		return button;
	}

	private void LoadProfiles()
	{
		Directory.CreateDirectory(Path.Combine(root, "profiles"));
		string[] files = Directory.GetFiles(Path.Combine(root, "profiles"), "*.json");
		foreach (string text in files)
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(text));
				string name = jsonDocument.RootElement.GetProperty("name").GetString() ?? Path.GetFileNameWithoutExtension(text);
				JsonElement value;
				string text2 = (jsonDocument.RootElement.TryGetProperty("gameVersion", out value) ? value.GetString() : "Modpack");
				JsonElement value2;
				string text3 = (jsonDocument.RootElement.TryGetProperty("loader", out value2) ? value2.GetString() : "Vanilla");
				AddProfileCard(name, "Minecraft " + text2 + "  Â·  " + text3, text);
			}
			catch
			{
			}
		}
		RestoreLastStartedProfile();
	}

	private void RestoreLastStartedProfile()
	{
		try
		{
			string path = Path.Combine(root, "last-profile.json");
			if (!File.Exists(path))
			{
				return;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement value;
			string text = (rootElement.TryGetProperty("gameVersion", out value) ? value.GetString() : null);
			JsonElement value2;
			string slug = (rootElement.TryGetProperty("profile", out value2) ? value2.GetString() : null);
			if (!string.IsNullOrWhiteSpace(slug))
			{
				Panel panel = profileCards.Keys.FirstOrDefault((Panel card) => string.Equals(Path.GetFileNameWithoutExtension((card.Tag as string) ?? ""), slug, StringComparison.OrdinalIgnoreCase));
				if (panel != null)
				{
					string name = panel.Controls.OfType<Label>().FirstOrDefault()?.Text ?? slug;
					SelectProfileCard(panel, name, panel.Tag as string);
					SetStatus("Restored last used profile: " + name + ".");
					return;
				}
			}
			if (!string.IsNullOrWhiteSpace(text))
			{
				versions.Text = text;
			}
			if (!string.IsNullOrWhiteSpace(text))
			{
				SetStatus("Last launched Minecraft version: " + text + ".");
			}
		}
		catch
		{
		}
	}

	private void AddProfileCard(string name, string detail, string? profilePath = null)
	{
		if (profilePath != null)
		{
			Panel[] array = (from panel2 in profiles.Controls.OfType<Panel>()
				where string.Equals(panel2.Tag as string, profilePath, StringComparison.OrdinalIgnoreCase)
				select panel2).ToArray();
			foreach (Panel panel in array)
			{
				profileCards.Remove(panel);
				profiles.Controls.Remove(panel);
				panel.Dispose();
			}
		}
		Panel row = PanelCard();
		row.Tag = profilePath;
		row.Width = 710;
		row.Height = 62;
		row.Margin = new Padding(0, 0, 0, 8);
		Label label = new Label
		{
			Text = name,
			Location = new Point(14, 9),
			AutoSize = true,
			ForeColor = Color.White,
			Font = new Font("Segoe UI", 10f, FontStyle.Bold)
		};
		Label label2 = new Label
		{
			Text = detail,
			Location = new Point(14, 33),
			AutoSize = true,
			ForeColor = Color.FromArgb(160, 172, 194),
			Font = new Font("Segoe UI", 8f)
		};
		row.Cursor = Cursors.Hand;
		row.Controls.Add(label);
		row.Controls.Add(label2);
		profiles.Controls.Add(row);
		if (profilePath != null)
		{
			Button button = new Button();
			button.Text = "Crash logs";
			button.Size = new Size(94, 29);
			button.Location = new Point(row.Width - 108, 16);
			button.Anchor = AnchorStyles.Top | AnchorStyles.Right;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderColor = Color.FromArgb(62, 70, 88);
			button.FlatAppearance.BorderSize = 1;
			button.BackColor = Color.FromArgb(29, 36, 51);
			button.ForeColor = Color.FromArgb(222, 229, 241);
			button.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
			button.Cursor = Cursors.Hand;
			Button button2 = button;
			button2.Click += delegate
			{
				OpenProfileCrashLogs(profilePath);
			};
			row.Controls.Add(button2);
		}
		profileCards[row] = false;
		row.Click += delegate
		{
			Select();
		};
		label.Click += delegate
		{
			Select();
		};
		label2.Click += delegate
		{
			Select();
		};
		void Select()
		{
			SelectProfileCard(row, name, profilePath);
		}
	}

	private void SelectProfileCard(Panel row, string name, string? profilePath)
	{
		foreach (Panel key in profileCards.Keys)
		{
			profileCards[key] = key == row;
			key.BackColor = ((key == row) ? Color.FromArgb(52, 48, 82) : Color.FromArgb(22, 28, 41));
		}
		selectedProfilePath = profilePath;
		if (profilePath != null)
		{
			string gameVersion = selectedVersion;
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(profilePath));
				if (jsonDocument.RootElement.TryGetProperty("gameVersion", out var value))
				{
					gameVersion = value.GetString() ?? selectedVersion;
					versions.Text = gameVersion;
				}
			}
			catch
			{
			}
			SaveSelectedProfile(profilePath, name, gameVersion);
		}
		SetStatus("Selected " + name + ". Press PLAY when youâ€™re ready.");
	}

	private void OpenProfileCrashLogs(string profilePath)
	{
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(profilePath);
		string path = ReadInstanceFolder(profilePath, fileNameWithoutExtension);
		string path2 = Path.Combine(root, "instances", path);
		string text = Path.Combine(path2, "crash-reports");
		string text2 = Path.Combine(path2, "logs");
		Directory.CreateDirectory(text);
		Directory.CreateDirectory(text2);
		string fileName = ((Directory.GetFiles(text).Length != 0) ? text : text2);
		Process.Start(new ProcessStartInfo
		{
			FileName = fileName,
			UseShellExecute = true
		});
		SetStatus((Directory.GetFiles(text).Length != 0) ? ("Opened crash reports for " + Path.GetFileNameWithoutExtension(profilePath) + ". Game launch output is in that profile's logs folder.") : ("Opened logs for " + Path.GetFileNameWithoutExtension(profilePath) + ". Minecraft crash reports will appear in its crash-reports folder if a crash report is generated."));
	}

	private async Task PlayAsync()
	{
		string version = versions.Text.Trim();
		string launchLogPath = null;
		string loader = "vanilla";
		string loaderVersion = null;
		bool isPack = false;
		bool enableZavMenu = false;
		string profileName = "Vanilla " + version;
		if (selectedProfilePath != null)
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(selectedProfilePath));
				JsonElement rootElement = jsonDocument.RootElement;
				if (rootElement.TryGetProperty("source", out var _) && (!rootElement.TryGetProperty("isModpack", out var value2) || !value2.GetBoolean()))
				{
					MessageBox.Show(this, "This is an older manifest-only import. Import its archive again to download its files and install the pack.", "Reimport this modpack", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
					return;
				}
				version = (rootElement.TryGetProperty("gameVersion", out var value3) ? (value3.GetString() ?? version) : version);
				profileName = (rootElement.TryGetProperty("name", out var value4) ? (value4.GetString() ?? profileName) : profileName);
				loader = (rootElement.TryGetProperty("modLoader", out var value5) ? (value5.GetString() ?? "vanilla") : "vanilla");
				loaderVersion = (rootElement.TryGetProperty("loaderVersion", out var value6) ? value6.GetString() : null);
				isPack = rootElement.TryGetProperty("isModpack", out var value7) && value7.ValueKind == JsonValueKind.True;
				enableZavMenu = (rootElement.TryGetProperty("zavMenuEnabled", out var value8) ? (value8.ValueKind == JsonValueKind.True) : (string.Equals(loader, "fabric", StringComparison.OrdinalIgnoreCase) && SupportsZavMenu(version)));
				if (loaderVersion == null && rootElement.TryGetProperty("loader", out var value9))
				{
					loaderVersion = value9.GetString();
				}
			}
			catch
			{
				SetStatus("Could not read the selected profile.");
				return;
			}
		}
		if (string.IsNullOrWhiteSpace(version) || version.Equals("Latest release", StringComparison.OrdinalIgnoreCase))
		{
			SetStatus("Choose a specific Minecraft version first.");
			return;
		}
		hasInternet = await NetworkCheck.IsOnlineAsync();
		if (!hasInternet && EnableAutomaticOfflineAccount())
		{
			RefreshAccountDisplay();
			RefreshPlayButton();
			SetStatus("Offline mode started automatically. Your Microsoft sign-in stays saved.");
		}
		MinecraftAccount? savedAccount = ReadSavedAccount();
		bool offlineSession = savedAccount != null && savedAccount.IsOffline;
		if (savedAccount != null)
		{
			CancellationTokenSource cancellation = new CancellationTokenSource();
			try
			{
				DeviceCodeForm codeDialog = null;
				try
				{
					try
					{
						SetBusy(busy: true, offlineSession ? "Preparing offline game sessionâ€¦" : "Refreshing your Microsoft game session...");
						MinecraftLaunchSession session;
						if (offlineSession)
						{
							session = new MinecraftLaunchSession(savedAccount.Id, savedAccount.Name, "0");
						}
						else
						{
							session = await new AuthService(root, ReadClientId()).GetLaunchSessionAsync(delegate(ZavDeviceCode code)
							{
								if (!base.IsDisposed && base.IsHandleCreated)
								{
									BeginInvoke(delegate
									{
										codeDialog?.Close();
										codeDialog = new DeviceCodeForm(code, cancellation.Cancel);
										codeDialog.Show(this);
									});
								}
								return Task.CompletedTask;
							}, cancellation.Token);
						}
						codeDialog?.Close();
						string profileSlug = ((selectedProfilePath == null) ? Slug("Vanilla " + version) : Path.GetFileNameWithoutExtension(selectedProfilePath));
						string gameRoot = Path.Combine(root, "instances", profileSlug);
						Directory.CreateDirectory(gameRoot);
						string text = Path.Combine(gameRoot, "logs");
						Directory.CreateDirectory(text);
						launchLogPath = Path.Combine(text, $"zav-launch-{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.log");
						await File.WriteAllTextAsync(launchLogPath, $"Zav Client game launch{Environment.NewLine}Time: {DateTimeOffset.Now:O}{Environment.NewLine}Profile: {profileName}{Environment.NewLine}Minecraft: {version}{Environment.NewLine}Loader: {loader}{Environment.NewLine}{Environment.NewLine}");
						MinecraftPath minecraftPath = new MinecraftPath(gameRoot);
						MinecraftLauncher launcher = new MinecraftLauncher(minecraftPath);
						launcher.FileProgressChanged += delegate(object? _, InstallerProgressChangedEventArgs e)
						{
							if (!base.IsDisposed && base.IsHandleCreated)
							{
								BeginInvoke(delegate
								{
									SetStatus($"Preparing {version}: {e.ProgressedTasks}/{e.TotalTasks} files");
								});
							}
						};
						string versionName = await InstallSelectedLoaderAsync(loader ?? "vanilla", loaderVersion, version, minecraftPath, launcher, cancellation.Token);
						SetStatus("Downloading Minecraft " + version + " files. This can take a while the first timeâ€¦");
						MSession session2 = new MSession(session.Name, session.AccessToken, session.Id.Replace("-", ""))
						{
							UserType = offlineSession ? "mojang" : "msa"
						};
						Process process = await launcher.InstallAndBuildProcessAsync(versionName, new MLaunchOption
						{
							Session = session2,
							MaximumRamMb = GetConfiguredRamMb(),
							VersionType = "Zav Client",
							GameLauncherName = "Zav Client",
							GameLauncherVersion = "0.7.0",
							ExtraJvmArguments = new[]
							{
								MArgument.FromCommandLine("-XX:+UseG1GC -XX:+ParallelRefProcEnabled -XX:MaxGCPauseMillis=200 -XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC -XX:+AlwaysPreTouch -XX:G1HeapRegionSize=4m -XX:G1NewSizePercent=30 -XX:G1MaxNewSizePercent=40 -XX:G1HeapWastePercent=10 -XX:G1MixedGCCountTarget=4 -XX:InitiatingHeapOccupancyPercent=15 -XX:G1MixedGCLiveThresholdPercent=90 -XX:G1RSetUpdatingPauseTimePercent=5 -XX:SurvivorRatio=32 -XX:+PerfDisableSharedMem -XX:MaxTenuringThreshold=1")
							}
						}, cancellation.Token);
						if (!isPack && selectedProfilePath != null && string.Equals(loader, "fabric", StringComparison.OrdinalIgnoreCase))
						{
							string path = Path.Combine(root, "profiles", Slug(Path.GetFileNameWithoutExtension(selectedProfilePath)), "mods");
							if (Directory.Exists(path))
							{
								string text2 = Path.Combine(gameRoot, "mods");
								Directory.CreateDirectory(text2);
								string[] files = Directory.GetFiles(text2, "*.jar");
								for (int num = 0; num < files.Length; num++)
								{
									File.Delete(files[num]);
								}
								files = Directory.GetFiles(path, "*.jar");
								foreach (string text3 in files)
								{
									File.Copy(text3, Path.Combine(text2, Path.GetFileName(text3)), overwrite: true);
								}
							}
						}
						if (string.Equals(loader, "fabric", StringComparison.OrdinalIgnoreCase) && enableZavMenu && SupportsZavMenu(version))
						{
							InstallBundledZavMenu(gameRoot, version);
						}
						else
						{
							RemoveBundledZavMenu(gameRoot);
						}
						process.StartInfo.WorkingDirectory = gameRoot;
						process.StartInfo.UseShellExecute = false;
						process.StartInfo.RedirectStandardOutput = true;
						process.StartInfo.RedirectStandardError = true;
						process.StartInfo.CreateNoWindow = true;
						if (!process.Start())
						{
							throw new InvalidOperationException("Windows could not start the Minecraft process.");
						}
						SaveLastStartedProfile(selectedProfilePath, profileSlug, profileName, version);
						CaptureGameOutputAsync(process, launchLogPath);
						SetStatus(profileName + " started as " + session.Name + ". Game output is being saved to this profile's logs folder.");
					}
					catch (Exception ex)
					{
						string gameRoot = ((ex is AuthFlowException) ? ex.Message : ("Minecraft could not start: " + ex.Message));
						if (launchLogPath != null)
						{
							try
							{
								await File.AppendAllTextAsync(launchLogPath, $"{Environment.NewLine}Launcher error at {DateTimeOffset.Now:O}:{Environment.NewLine}{ex}{Environment.NewLine}");
							}
							catch
							{
							}
						}
						string text4 = "the Zav Client launcher-logs folder";
						try
						{
							text4 = CrashLogManager.WriteLauncherFailure(ex, $"Minecraft launch â€” {profileName} ({version})");
						}
						catch
						{
						}
						SetStatus(gameRoot);
						MessageBox.Show(this, gameRoot + "\n\nLauncher details were saved to:\n" + text4, "Zav Client", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
					}
					return;
				}
				finally
				{
					if (codeDialog != null && !codeDialog.IsDisposed)
					{
						codeDialog.Close();
					}
					SetBusy(busy: false);
				}
			}
			finally
			{
				if (cancellation != null)
				{
					((IDisposable)cancellation).Dispose();
				}
			}
		}
		await SignInOrOutAsync();
	}

	private void SaveLastStartedProfile(string? profilePath, string profileSlug, string profileName, string gameVersion)
	{
		try
		{
			var value = new
			{
				profile = ((profilePath == null) ? null : profileSlug),
				name = profileName,
				gameVersion = gameVersion,
				launchedAt = DateTimeOffset.UtcNow
			};
			File.WriteAllText(Path.Combine(root, "last-profile.json"), JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception exception)
		{
			CrashLogManager.TryWriteLauncherFailure(exception, "Saving the last launched profile");
		}
	}

	private void SaveSelectedProfile(string profilePath, string profileName, string gameVersion)
	{
		try
		{
			string path = Path.Combine(root, "last-profile.json");
			string? launchedAt = null;
			if (File.Exists(path))
			{
				using JsonDocument existing = JsonDocument.Parse(File.ReadAllText(path));
				if (existing.RootElement.TryGetProperty("launchedAt", out JsonElement value))
				{
					launchedAt = value.GetString();
				}
			}
			var value2 = new
			{
				profile = Path.GetFileNameWithoutExtension(profilePath),
				name = profileName,
				gameVersion = gameVersion,
				selectedAt = DateTimeOffset.UtcNow,
				launchedAt = launchedAt
			};
			File.WriteAllText(path, JsonSerializer.Serialize(value2, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception exception)
		{
			CrashLogManager.TryWriteLauncherFailure(exception, "Saving the last selected profile");
		}
	}

	private static async Task CaptureGameOutputAsync(Process process, string logPath)
	{
		SemaphoreSlim writeLock = new SemaphoreSlim(1, 1);
		StreamWriter writer;
		try
		{
			_ = 3;
			try
			{
				writer = new StreamWriter(new FileStream(logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite));
				try
				{
					Task[] tasks = new Task[3]
					{
						CopyStreamAsync(process.StandardOutput, "OUT"),
						CopyStreamAsync(process.StandardError, "ERR"),
						process.WaitForExitAsync()
					};
					await Task.WhenAll(tasks);
					await writeLock.WaitAsync();
					try
					{
						await writer.WriteLineAsync($"Minecraft process exited with code {process.ExitCode} at {DateTimeOffset.Now:O}.");
					}
					finally
					{
						writeLock.Release();
					}
				}
				finally
				{
					if (writer != null)
					{
						await writer.DisposeAsync();
					}
				}
			}
			catch (Exception exception)
			{
				CrashLogManager.TryWriteLauncherFailure(exception, "Capturing Minecraft output");
			}
			finally
			{
				process.Dispose();
			}
		}
		finally
		{
			if (writeLock != null)
			{
				((IDisposable)writeLock).Dispose();
			}
		}
		async Task CopyStreamAsync(StreamReader reader, string label)
		{
			while (true)
			{
				string line = await reader.ReadLineAsync();
				if (line == null)
				{
					break;
				}
				await writeLock.WaitAsync();
				try
				{
					await writer.WriteLineAsync($"[{DateTimeOffset.Now:O}] [{label}] {line}");
					await writer.FlushAsync();
				}
				finally
				{
					writeLock.Release();
				}
			}
		}
	}

	private async Task<string> InstallSelectedLoaderAsync(string loader, string? loaderVersion, string minecraftVersion, MinecraftPath gamePath, MinecraftLauncher launcher, CancellationToken ct)
	{
		if (loader.Equals("fabric", StringComparison.OrdinalIgnoreCase))
		{
			SetStatus("Installing Fabric " + (loaderVersion ?? "latest") + "â€¦");
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(40L)
			};
			FabricInstaller fabricInstaller = new FabricInstaller(http);
			return (!string.IsNullOrWhiteSpace(loaderVersion)) ? (await fabricInstaller.Install(minecraftVersion, loaderVersion, gamePath)) : (await fabricInstaller.Install(minecraftVersion, gamePath));
		}
		if (loader.Equals("quilt", StringComparison.OrdinalIgnoreCase))
		{
			SetStatus("Installing Quilt " + (loaderVersion ?? "latest") + "â€¦");
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(40L)
			};
			QuiltInstaller quiltInstaller = new QuiltInstaller(http);
			return (!string.IsNullOrWhiteSpace(loaderVersion)) ? (await quiltInstaller.Install(minecraftVersion, loaderVersion, gamePath)) : (await quiltInstaller.Install(minecraftVersion, gamePath));
		}
		if (loader.Equals("forge", StringComparison.OrdinalIgnoreCase))
		{
			SetStatus("Installing Forge " + (loaderVersion ?? "recommended") + "â€¦");
			ForgeInstaller forgeInstaller = new ForgeInstaller(launcher);
			return (!string.IsNullOrWhiteSpace(loaderVersion)) ? (await forgeInstaller.Install(minecraftVersion, loaderVersion, new ForgeInstallOptions
			{
				CancellationToken = ct,
				SkipIfAlreadyInstalled = true
			})) : (await forgeInstaller.Install(minecraftVersion, new ForgeInstallOptions
			{
				CancellationToken = ct,
				SkipIfAlreadyInstalled = true
			}));
		}
		if (loader.Equals("neoforge", StringComparison.OrdinalIgnoreCase))
		{
			SetStatus("Installing NeoForge " + (loaderVersion ?? "latest") + "â€¦");
			NeoForgeInstaller neoForgeInstaller = new NeoForgeInstaller(launcher);
			return (!string.IsNullOrWhiteSpace(loaderVersion)) ? (await neoForgeInstaller.Install(minecraftVersion, loaderVersion, new NeoForgeInstallOptions
			{
				CancellationToken = ct,
				SkipIfAlreadyInstalled = true
			})) : (await neoForgeInstaller.Install(minecraftVersion, new NeoForgeInstallOptions
			{
				CancellationToken = ct,
				SkipIfAlreadyInstalled = true
			}));
		}
		if (!loader.Equals("vanilla", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("This profile uses the unsupported mod loader '" + loader + "'.");
		}
		return minecraftVersion;
	}

	private MinecraftAccount? ReadSavedAccount()
	{
		return AccountState.ReadActive(root);
	}

	private async Task SignInOrOutAsync()
	{
		if (AccountState.IsOfflineActive(root))
		{
			MinecraftAccount? restored = AccountState.ReadMicrosoft(root);
			AccountState.ClearActiveOffline(root);
			RefreshAccountDisplay();
			RefreshPlayButton();
			if (restored != null)
			{
				SetStatus("Microsoft account restored as " + restored.Name + ". No sign-in was needed.");
				return;
			}
			SetStatus("Offline mode disabled. Sign in with your Microsoft account to continue.");
		}
		if (AccountState.ReadMicrosoft(root) != null)
		{
			try
			{
				SetSignInBusy(busy: true);
				await new AuthService(root, ReadClientId()).SignOutAsync();
				AccountState.DeleteMicrosoftFiles(root);
				RefreshAccountDisplay();
				RefreshPlayButton();
				SetStatus("Signed out of Zav Client on this Windows account.");
				return;
			}
			catch (Exception ex)
			{
				ShowAuthError(ex);
				return;
			}
			finally
			{
				SetSignInBusy(busy: false);
			}
		}
		string text = ReadClientId();
		CancellationTokenSource signInCancellation = new CancellationTokenSource();
		try
		{
			DeviceCodeForm codeDialog = null;
			try
			{
				SetSignInBusy(busy: true);
				SetStatus("Starting Microsoft sign-in...");
				MinecraftAccount minecraftAccount = await new AuthService(root, text).SignInAsync(delegate(ZavDeviceCode code)
				{
					if (!base.IsDisposed && base.IsHandleCreated)
					{
						BeginInvoke(delegate
						{
							codeDialog?.Close();
							codeDialog = new DeviceCodeForm(code, signInCancellation.Cancel);
							codeDialog.Show(this);
						});
					}
					return Task.CompletedTask;
				}, signInCancellation.Token);
				codeDialog?.Close();
				AccountState.SaveMicrosoft(root, minecraftAccount);
				RefreshAccountDisplay();
				RefreshPlayButton();
				SetStatus("Signed in as " + minecraftAccount.Name + "; Minecraft Java profile found.");
				MessageBox.Show(this, "Connected as " + minecraftAccount.Name + ". Zav Client found a Minecraft Java profile for this account.", "Microsoft sign-in complete", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
			catch (Exception ex2)
			{
				ShowAuthError(ex2);
			}
			finally
			{
				if (codeDialog != null && !codeDialog.IsDisposed)
				{
					codeDialog.Close();
				}
				SetSignInBusy(busy: false);
			}
		}
		finally
		{
			if (signInCancellation != null)
			{
				((IDisposable)signInCancellation).Dispose();
			}
		}
	}

	private static string ReadClientId()
	{
		return DefaultMicrosoftClientId;
	}

	private void RefreshAccountDisplay()
	{
		OfflineAccount? activeOffline = AccountState.ReadActiveOffline(root);
		MinecraftAccount? microsoft = AccountState.ReadMicrosoft(root);
		if (activeOffline != null)
		{
			account.Text = "●  Offline account\n     " + activeOffline.Name;
			settingsAccount.Text = "Offline session: " + activeOffline.Name + (microsoft != null ? "\nMicrosoft login saved" : "\nNo Microsoft login saved");
			signIn.Text = microsoft != null ? "MICROSOFT" : "SIGN IN";
			offline.Text = "OFFLINE  ✓";
		}
		else if (microsoft != null)
		{
			account.Text = "●  Microsoft account\n     " + microsoft.Name;
			settingsAccount.Text = "Microsoft: " + microsoft.Name;
			signIn.Text = "SIGN OUT";
			offline.Text = "OFFLINE";
		}
		else
		{
			account.Text = "●  Microsoft account\n     Not signed in";
			settingsAccount.Text = "Not signed in";
			signIn.Text = "SIGN IN";
			offline.Text = "OFFLINE";
		}
	}

	private void RefreshPlayButton()
	{
		MinecraftAccount minecraftAccount = ReadSavedAccount();
		bool offline = (minecraftAccount != null && minecraftAccount.IsOffline) || !hasInternet;
		launch.Text = offline ? "▶   PLAY (OFFLINE)" : "▶   PLAY";
	}

	private async Task RefreshConnectionStateAsync()
	{
		bool online = await NetworkCheck.IsOnlineAsync();
		hasInternet = online;
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		BeginInvoke(delegate
		{
			Color color = online ? Color.FromArgb(124, 220, 166) : Color.FromArgb(255, 188, 94);
			connectionBadge.Text = online ? "●  ONLINE" : "●  OFFLINE AUTO";
			connectionBadge.ForeColor = color;
			settingsConnection.Text = online ? "Online — Mojang reachable" : "Offline — automatic mode";
			settingsConnection.ForeColor = color;
			if (!online && EnableAutomaticOfflineAccount())
			{
				RefreshAccountDisplay();
			}
			RefreshPlayButton();
			if (!online)
			{
				SetStatus("No internet detected. Offline mode is active and your Microsoft sign-in is still saved.");
			}
		});
	}

	private bool EnableAutomaticOfflineAccount()
	{
		if (AccountState.IsOfflineActive(root))
		{
			return false;
		}
		List<OfflineAccount> accounts = OfflineAccounts.Load(root);
		MinecraftAccount? microsoft = AccountState.ReadMicrosoft(root);
		OfflineAccount? chosen = null;
		if (microsoft != null)
		{
			chosen = accounts.FirstOrDefault((OfflineAccount account) => account.Name.Equals(microsoft.Name, StringComparison.OrdinalIgnoreCase));
		}
		chosen ??= accounts.FirstOrDefault();
		if (chosen == null)
		{
			string name = microsoft?.Name ?? "Player";
			if (string.IsNullOrWhiteSpace(name) || name.Length is < 3 or > 16 || name.Any((char c) => !char.IsLetterOrDigit(c) && c != '_'))
			{
				name = "Player";
			}
			try
			{
				chosen = OfflineAccounts.Create(name);
			}
			catch
			{
				chosen = OfflineAccounts.Create("Player");
			}
			accounts.Add(chosen);
			OfflineAccounts.Save(root, accounts);
		}
		AccountState.SetActiveOffline(root, chosen);
		return true;
	}

	private void SetSignInBusy(bool busy)
	{
		signIn.Enabled = !busy;
		offline.Enabled = !busy;
		account.Enabled = !busy;
		base.UseWaitCursor = busy;
	}

	private void ShowAuthError(Exception ex)
	{
		string text = ((ex is AuthFlowException) ? ex.Message : "Microsoft sign-in could not finish. Check your connection and try again.");
		SetStatus(text);
		MessageBox.Show(this, text, "Microsoft sign-in", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
	}

	private async Task InstallFabricAsync()
	{
		string game = versions.Text.Trim();
		if (string.IsNullOrWhiteSpace(game))
		{
			SetStatus("Choose a Minecraft version first.");
			return;
		}
		try
		{
			SetBusy(busy: true, "Checking compatible Fabric buildsâ€¦");
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(20L)
			};
			List<JsonElement> list = await http.GetFromJsonAsync<List<JsonElement>>("https://meta.fabricmc.net/v2/versions/loader/" + Uri.EscapeDataString(game));
			if (list == null || list.Count == 0)
			{
				SetStatus("Fabric has no compatible loader build for Minecraft " + game + ".");
				return;
			}
			string loader = list[0].GetProperty("loader").GetProperty("version").GetString() ?? "latest";
			string name = "Fabric " + game;
			string profile = Path.Combine(root, "profiles", Slug(name) + ".json");
			await File.WriteAllTextAsync(profile, JsonSerializer.Serialize(new
			{
				name = name,
				gameVersion = game,
				loader = loader,
				modLoader = "fabric",
				createdAt = DateTimeOffset.UtcNow,
				mods = Array.Empty<string>()
			}, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			string text = Path.Combine(root, "profiles", Slug(Path.GetFileNameWithoutExtension(profile)), "mods");
			Directory.CreateDirectory(text);
			AddProfileCard(name, "Minecraft " + game + "  Â·  Fabric " + loader, profile);
			SetStatus("Fabric profile saved. Add compatible .jar mods to its mods folder: " + text);
		}
		catch (Exception ex)
		{
			SetStatus("Could not check Fabric right now: " + ex.Message);
		}
		finally
		{
			SetBusy(busy: false);
		}
	}

	private async Task OptimizeSelectedProfileAsync()
	{
		if (selectedProfilePath == null || !File.Exists(selectedProfilePath))
		{
			MessageBox.Show(this, "Select a profile first. FPS options are saved separately for each profile.", "FPS options", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		string profileSlug = Path.GetFileNameWithoutExtension(selectedProfilePath);
		string game;
		string loader;
		bool isPack;
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(selectedProfilePath));
			JsonElement rootElement = jsonDocument.RootElement;
			game = (rootElement.TryGetProperty("gameVersion", out var value) ? (value.GetString() ?? "") : "");
			loader = (rootElement.TryGetProperty("modLoader", out var value2) ? (value2.GetString() ?? "vanilla") : "vanilla");
			isPack = rootElement.TryGetProperty("isModpack", out var value3) && value3.ValueKind == JsonValueKind.True;
		}
		catch
		{
			SetStatus("Could not read the selected profile.");
			return;
		}
		string text = ((loader == "vanilla" && !isPack) ? "fabric" : loader);
		(string, string)[] array;
		switch (text)
		{
		case "fabric":
		case "quilt":
			array = new(string, string)[6]
			{
				("sodium", "Sodium â€” faster graphics rendering"),
				("lithium", "Lithium â€” game logic optimizations"),
				("ferrite-core", "FerriteCore â€” lower memory use"),
				("entityculling", "Entity Culling â€” skip hidden entities"),
				("immediatelyfast", "ImmediatelyFast â€” faster immediate rendering"),
				("modernfix", "ModernFix â€” game and loading optimizations")
			};
			break;
		case "forge":
		case "neoforge":
			array = new(string, string)[5]
			{
				("embeddium", "Embeddium â€” faster graphics rendering"),
				("ferrite-core", "FerriteCore â€” lower memory use"),
				("entityculling", "Entity Culling â€” skip hidden entities"),
				("immediatelyfast", "ImmediatelyFast â€” faster immediate rendering"),
				("modernfix", "ModernFix â€” game and loading optimizations")
			};
			break;
		default:
			array = Array.Empty<(string, string)>();
			break;
		}
		(string, string)[] mods = array;
		bool allowZavMenu = SupportsZavMenu(game) && (text == "fabric" || (loader == "vanilla" && !isPack));
		using OptimizationPickerDialog picker = new OptimizationPickerDialog(mods, allowZavMenu);
		if (picker.ShowDialog(this) != DialogResult.OK || (!picker.UseHighFpsSettings && picker.SelectedSlugs.Count == 0 && !picker.EnableZavMenu))
		{
			return;
		}
		if ((picker.SelectedSlugs.Count > 0 || picker.EnableZavMenu) && loader == "vanilla" && !isPack)
		{
			if (MessageBox.Show(this, "The Zav Client main-menu feature and selected performance mods use Fabric. Switch this profile to Fabric? The high-FPS video settings work without switching.", "Enable Zav Client features", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				return;
			}
			try
			{
				using HttpClient fabricHttp = new HttpClient
				{
					Timeout = TimeSpan.FromSeconds(20L)
				};
				List<JsonElement> list = await fabricHttp.GetFromJsonAsync<List<JsonElement>>("https://meta.fabricmc.net/v2/versions/loader/" + Uri.EscapeDataString(game));
				if (list == null || list.Count == 0)
				{
					SetStatus("Fabric has no compatible loader build for Minecraft " + game + ".");
					return;
				}
				if (!list[0].TryGetProperty("loader", out var value4) || !value4.TryGetProperty("version", out var value5))
				{
					throw new InvalidDataException("Fabric returned an invalid loader version.");
				}
				string fabricVersion = value5.GetString() ?? throw new InvalidDataException("Fabric did not return a loader version.");
				JsonObject profileJson = JsonNode.Parse(await File.ReadAllTextAsync(selectedProfilePath))?.AsObject() ?? throw new InvalidDataException("Invalid profile file.");
				profileJson["modLoader"] = "fabric";
				profileJson["loaderVersion"] = fabricVersion;
				profileJson["loader"] = fabricVersion;
				profileJson["zavMenuEnabled"] = picker.EnableZavMenu;
				await File.WriteAllTextAsync(selectedProfilePath, profileJson.ToJsonString(new JsonSerializerOptions
				{
					WriteIndented = true
				}));
				loader = "fabric";
				string name = profileJson["name"]?.GetValue<string>() ?? "Optimized profile";
				AddProfileCard(name, "Minecraft " + game + "  Â·  Fabric " + fabricVersion, selectedProfilePath);
			}
			catch (Exception ex)
			{
				SetStatus("Could not enable Fabric for this profile: " + ex.Message);
				return;
			}
		}
		string gameRoot = Path.Combine(root, "instances", isPack ? ReadInstanceFolder(selectedProfilePath, profileSlug) : profileSlug);
		if (selectedProfilePath != null && allowZavMenu)
		{
			try
			{
				JsonObject jsonObject = JsonNode.Parse(await File.ReadAllTextAsync(selectedProfilePath))?.AsObject() ?? throw new InvalidDataException("Invalid profile file.");
				jsonObject["zavMenuEnabled"] = picker.EnableZavMenu;
				await File.WriteAllTextAsync(selectedProfilePath, jsonObject.ToJsonString(new JsonSerializerOptions
				{
					WriteIndented = true
				}));
			}
			catch (Exception ex2)
			{
				SetStatus("Could not save the Zav menu setting: " + ex2.Message);
				return;
			}
		}
		if (picker.UseHighFpsSettings)
		{
			try
			{
				ApplyHighFpsVideoSettings(gameRoot);
				SetStatus("Applied Zav Client high-FPS video settings to " + game + ". No mods were added by this option.");
			}
			catch (Exception ex3)
			{
				SetStatus("Could not apply high-FPS settings: " + ex3.Message);
				return;
			}
		}
		if (picker.SelectedSlugs.Count == 0)
		{
			SetStatus(picker.EnableZavMenu ? "Zav Client's in-game menu is enabled for this profile." : "High-FPS video settings saved for this profile.");
			return;
		}
		string profileMods = (isPack ? Path.Combine(gameRoot, "mods") : Path.Combine(root, "profiles", profileSlug, "mods"));
		try
		{
			SetBusy(busy: true, "Finding compatible FPS mods for Minecraft " + game + "â€¦");
			using HttpClient fabricHttp = new HttpClient
			{
				Timeout = TimeSpan.FromMinutes(2L)
			};
			fabricHttp.DefaultRequestHeaders.UserAgent.ParseAdd("ZavClient/0.6.0 (performance mod installer)");
			Dictionary<string, ModrinthVersion> toInstall = new Dictionary<string, ModrinthVersion>(StringComparer.OrdinalIgnoreCase);
			foreach (string fabricVersion in picker.SelectedSlugs)
			{
				List<ModrinthVersion> source = await GetModrinthVersionsAsync(fabricHttp, fabricVersion, game, loader);
				ModrinthVersion modrinthVersion = source.FirstOrDefault((ModrinthVersion v) => v.VersionType == "release") ?? source.FirstOrDefault();
				if (modrinthVersion == null)
				{
					SetStatus($"No compatible {fabricVersion} release was found for Minecraft {game} ({loader}).");
					continue;
				}
				toInstall[fabricVersion] = modrinthVersion;
				foreach (ModrinthDependency dep in modrinthVersion.Dependencies.Where((ModrinthDependency d) => d.DependencyType == "required" && !string.IsNullOrWhiteSpace(d.ProjectId)))
				{
					if (toInstall.Values.Any((ModrinthVersion v) => v.ProjectId.Equals(dep.ProjectId, StringComparison.OrdinalIgnoreCase)))
					{
						continue;
					}
					List<ModrinthVersion> source2 = await GetModrinthVersionsAsync(fabricHttp, dep.ProjectId, game, loader);
					ModrinthVersion modrinthVersion2 = ((!string.IsNullOrWhiteSpace(dep.VersionId)) ? source2.FirstOrDefault((ModrinthVersion v) => v.Id == dep.VersionId) : null);
					if (modrinthVersion2 == null)
					{
						modrinthVersion2 = source2.FirstOrDefault((ModrinthVersion v) => v.VersionType == "release") ?? source2.FirstOrDefault();
					}
					if (modrinthVersion2 != null)
					{
						toInstall[dep.ProjectId] = modrinthVersion2;
					}
				}
			}
			if (toInstall.Count == 0)
			{
				SetStatus("No compatible FPS mods were found for this profile.");
				return;
			}
			Directory.CreateDirectory(profileMods);
			HashSet<string> existing = Directory.GetFiles(profileMods, "*.jar").Select(Path.GetFileName).ToHashSet<string>(StringComparer.OrdinalIgnoreCase);
			int installed = 0;
			foreach (KeyValuePair<string, ModrinthVersion> item in toInstall)
			{
				ModrinthFile file = item.Value.Files.FirstOrDefault((ModrinthFile f) => f.Primary) ?? item.Value.Files.FirstOrDefault((ModrinthFile f) => f.Filename.EndsWith(".jar", StringComparison.OrdinalIgnoreCase));
				if (file == null || !file.Filename.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (!string.Equals(Path.GetFileName(file.Filename), file.Filename, StringComparison.Ordinal))
				{
					throw new InvalidDataException("Modrinth returned an invalid file name: " + file.Filename);
				}
				if (!existing.Contains(file.Filename))
				{
					SetStatus("Downloading " + file.Filename + "â€¦");
					byte[] array2 = await fabricHttp.GetByteArrayAsync(file.Url);
					if (!string.IsNullOrWhiteSpace(file.Sha512) && !Convert.ToHexString(SHA512.HashData(array2)).Equals(file.Sha512, StringComparison.OrdinalIgnoreCase))
					{
						throw new InvalidDataException("A downloaded mod failed its SHA-512 check: " + file.Filename);
					}
					if (string.IsNullOrWhiteSpace(file.Sha512) && !string.IsNullOrWhiteSpace(file.Sha1) && !Convert.ToHexString(SHA1.HashData(array2)).Equals(file.Sha1, StringComparison.OrdinalIgnoreCase))
					{
						throw new InvalidDataException("A downloaded mod failed its SHA-1 check: " + file.Filename);
					}
					await File.WriteAllBytesAsync(Path.Combine(profileMods, file.Filename), array2);
					existing.Add(file.Filename);
					installed++;
				}
			}
			SetStatus((installed == 0) ? "The selected FPS mods are already installed." : $"Installed {installed} compatible FPS mod(s) for {game}. Theyâ€™ll be enabled the next time this profile launches.");
		}
		catch (Exception ex4)
		{
			SetStatus("Could not install FPS options: " + ex4.Message);
			MessageBox.Show(this, "Could not install FPS options.\n\n" + ex4.Message, "FPS options", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
		finally
		{
			SetBusy(busy: false);
		}
	}

	private static async Task<List<ModrinthVersion>> GetModrinthVersionsAsync(HttpClient http, string project, string game, string loader)
	{
		string value = Uri.EscapeDataString(JsonSerializer.Serialize(new string[1] { game }));
		string value2 = Uri.EscapeDataString(JsonSerializer.Serialize(new string[1] { loader }));
		using HttpResponseMessage response = await http.GetAsync($"https://api.modrinth.com/v2/project/{Uri.EscapeDataString(project)}/version?game_versions={value}&loaders={value2}&include_changelog=false");
		if (!response.IsSuccessStatusCode)
		{
			return new List<ModrinthVersion>();
		}
		return (await response.Content.ReadFromJsonAsync<List<ModrinthVersion>>()) ?? new List<ModrinthVersion>();
	}

	private string ReadInstanceFolder(string profilePath, string fallback)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(profilePath));
			if (jsonDocument.RootElement.TryGetProperty("instanceFolder", out var value))
			{
				return Slug(value.GetString() ?? fallback);
			}
		}
		catch
		{
		}
		return fallback;
	}

	private static void ApplyHighFpsVideoSettings(string gameRoot)
	{
		Directory.CreateDirectory(gameRoot);
		string path = Path.Combine(gameRoot, "options.txt");
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["graphicsMode"] = "0",
			["graphics"] = "fast",
			["renderDistance"] = "6",
			["simulationDistance"] = "5",
			["maxFps"] = "260",
			["enableVsync"] = "false",
			["clouds"] = "fast",
			["particles"] = "1",
			["entityShadows"] = "false",
			["mipmapLevels"] = "0",
			["biomeBlendRadius"] = "0",
			["entityDistanceScaling"] = "0.5"
		};
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		List<string> list = (File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>());
		for (int i = 0; i < list.Count; i++)
		{
			int num = list[i].IndexOf(':');
			if (num > 0)
			{
				string text = list[i].Substring(0, num);
				if (dictionary.TryGetValue(text, out var value))
				{
					list[i] = text + ":" + value;
					hashSet.Add(text);
				}
			}
		}
		foreach (KeyValuePair<string, string> item in dictionary)
		{
			if (hashSet.Add(item.Key))
			{
				list.Add(item.Key + ":" + item.Value);
			}
		}
		File.WriteAllLines(path, list, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}

	private async Task LoadAvailableVersionsAsync()
	{
		try
		{
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(15)
			};
			string json = await http.GetStringAsync("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
			using JsonDocument document = JsonDocument.Parse(json);
			List<string> releases = new List<string>();
			foreach (JsonElement element in document.RootElement.GetProperty("versions").EnumerateArray())
			{
				string type = element.GetProperty("type").GetString() ?? "";
				string id = element.GetProperty("id").GetString() ?? "";
				if (type == "release" && !string.IsNullOrWhiteSpace(id))
				{
					releases.Add(id);
				}
			}
			if (releases.Count == 0)
			{
				return;
			}
			void Apply()
			{
				string keepVersion = versions.Text.Trim();
				versions.BeginUpdate();
				versions.Items.Clear();
				foreach (string release in releases)
				{
					versions.Items.Add(release);
				}
				versions.Items.Add("Latest release");
				versions.SelectedIndex = 0;
				if (!string.IsNullOrWhiteSpace(keepVersion))
				{
					versions.Text = keepVersion;
					selectedVersion = keepVersion;
				}
				else
				{
					selectedVersion = releases[0];
				}
				versions.EndUpdate();
				if (selectedProfilePath == null)
				{
					SetStatus("All Minecraft Java releases are available in the version selector.");
				}
			}
			if (InvokeRequired)
			{
				BeginInvoke((Action)Apply);
			}
			else
			{
				Apply();
			}
		}
		catch
		{
			// Keep the built-in version list when Mojang's manifest is unavailable.
		}
	}

	private static bool SupportsZavMenu(string minecraftVersion)
	{
		if (!Version.TryParse(minecraftVersion, out Version result))
		{
			return false;
		}
		if (result.Major == 1 && result.Minor == 21 && result.Build >= 4)
		{
			return result.Build <= 11;
		}
		return false;
	}

	private static void InstallBundledZavMenu(string gameRoot, string minecraftVersion)
	{
		string text = Path.Combine(gameRoot, "mods");
		Directory.CreateDirectory(text);
		string path = Path.Combine(text, "zav-menu.jar");
		string text2 = ((minecraftVersion == "1.21.11") ? "1.21.11" : "1.21.4");
		using Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("ZavClient.Assets.ZavMenu-" + text2 + ".jar") ?? throw new InvalidOperationException("The built-in Zav menu component is missing.");
		using FileStream destination = File.Create(path);
		stream.CopyTo(destination);
	}

	private static void RemoveBundledZavMenu(string gameRoot)
	{
		string path = Path.Combine(gameRoot, "mods", "zav-menu.jar");
		if (File.Exists(path))
		{
			File.Delete(path);
		}
	}

	private int GetConfiguredRamMb()
	{
		try
		{
			return (int)ramAllocation.Value;
		}
		catch
		{
			return LoadRamSetting();
		}
	}

	private async Task ImportPackAsync()
	{
		using OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Choose a modpack archive",
			Filter = "Modrinth pack, CurseForge pack, or ZIP (*.mrpack;*.zip)|*.mrpack;*.zip|All files (*.*)|*.*",
			CheckFileExists = true
		};
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		string installTemp = null;
		try
		{
			using ZipArchive archive = ZipFile.OpenRead(dialog.FileName);
			bool num = archive.GetEntry("manifest.json") != null && archive.GetEntry("modrinth.index.json") == null;
			string text = num ? apiKeyBox.Text.Trim() : null;
			if (num && string.IsNullOrWhiteSpace(text))
			{
				SetStatus("This CurseForge pack needs an API key. Enter it in the launcher header and try again.");
				apiKeyBox.Focus();
				return;
			}
			if (num && text != (ReadCurseForgeApiKey() ?? ""))
			{
				SaveCurseForgeApiKey(text);
			}
			Slug(Path.GetFileNameWithoutExtension(dialog.FileName));
			installTemp = Path.Combine(root, "instances", "install-" + Guid.NewGuid().ToString("N"));
			SetBusy(busy: true, "Installing modpackâ€¦");
			Progress<string> progress = new Progress<string>(SetStatus);
			InstalledPack result = await new ModpackInstaller().InstallAsync(dialog.FileName, installTemp, text, progress, CancellationToken.None);
			string path = Slug(result.Name);
			string text2 = Path.Combine(root, "instances", path);
			if (Directory.Exists(text2))
			{
				MergeInstanceFiles(installTemp, text2);
			}
			else
			{
				Directory.Move(installTemp, text2);
			}
			string profilePath = Path.Combine(root, "profiles", Slug(result.Name) + ".json");
			Directory.CreateDirectory(Path.GetDirectoryName(profilePath));
			var profileData = new
			{
				name = result.Name,
				gameVersion = result.MinecraftVersion,
				loader = ((result.LoaderVersion == null) ? result.Loader : (result.Loader + " " + result.LoaderVersion)),
				modLoader = result.Loader,
				loaderVersion = result.LoaderVersion,
				isModpack = true,
				format = result.Format,
				instanceFolder = Slug(result.Name),
				importedAt = DateTimeOffset.UtcNow,
				installedFileCount = result.InstalledFiles,
				skippedFileCount = result.SkippedFiles
			};
			await File.WriteAllTextAsync(profilePath, JsonSerializer.Serialize(profileData, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			string text3 = Path.Combine(root, "instances", Slug(result.Name));
			Directory.CreateDirectory(text3);
			string destFileName = Path.Combine(text3, "zav-source-pack" + Path.GetExtension(dialog.FileName));
			File.Copy(dialog.FileName, destFileName, overwrite: true);
			AddProfileCard(result.Name, $"Minecraft {result.MinecraftVersion}  Â·  {profileData.loader}  Â·  {result.InstalledFiles} files installed", profilePath);
			SetStatus($"Installed {result.Name}: {result.InstalledFiles} files copied; {result.SkippedFiles} unavailable or server-only files skipped.");
		}
		catch (Exception ex)
		{
			SetStatus("Could not import that pack: " + ex.Message);
		}
		finally
		{
			if (installTemp != null && Directory.Exists(installTemp))
			{
				try
				{
					Directory.Delete(installTemp, recursive: true);
				}
				catch
				{
				}
			}
			SetBusy(busy: false);
		}
	}

	private string? ReadCurseForgeApiKey()
	{
		string path = Path.Combine(root, "curseforge.key");
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser));
		}
		catch
		{
			return null;
		}
	}

	private void SaveCurseForgeApiKey(string key)
	{
		Directory.CreateDirectory(root);
		File.WriteAllBytes(Path.Combine(root, "curseforge.key"), ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
	}

	private static void MergeInstanceFiles(string source, string destination)
	{
		string[] directories = Directory.GetDirectories(source, "*", SearchOption.AllDirectories);
		foreach (string path in directories)
		{
			Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, path)));
		}
		directories = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
		foreach (string text in directories)
		{
			string text2 = Path.Combine(destination, Path.GetRelativePath(source, text));
			Directory.CreateDirectory(Path.GetDirectoryName(text2));
			File.Copy(text, text2, overwrite: true);
		}
		Directory.Delete(source, recursive: true);
	}

	private void OpenFolder()
	{
		Directory.CreateDirectory(root);
		Process.Start(new ProcessStartInfo
		{
			FileName = root,
			UseShellExecute = true
		});
	}

	private void SetStatus(string text)
	{
		status.Text = text;
	}

	private void SetBusy(bool busy, string? message = null)
	{
		launch.Enabled = !busy;
		base.UseWaitCursor = busy;
		if (message != null)
		{
			SetStatus(message);
		}
	}

	private static string Slug(string text)
	{
		HashSet<char> invalid = Path.GetInvalidFileNameChars().Concat(" <>:\"/\\|?*".ToCharArray()).ToHashSet();
		string text2 = new string((from c in text.ToLowerInvariant()
			select (!invalid.Contains(c)) ? c : '-').ToArray()).Trim('-', ' ', '.');
		text2 = string.Join("-", text2.Split(' ', StringSplitOptions.RemoveEmptyEntries));
		if (!string.IsNullOrWhiteSpace(text2))
		{
			return text2;
		}
		return "minecraft-profile";
	}
}
