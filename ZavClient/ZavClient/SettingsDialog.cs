using System;
using System.Drawing;
using System.Windows.Forms;

namespace ZavClient;

internal sealed class SettingsDialog : Form
{
	private readonly NumericUpDown ramAllocation = new NumericUpDown();
	private readonly TextBox apiKey = new TextBox();

	public int RamMb => (int)ramAllocation.Value;

	public string ApiKey => apiKey.Text.Trim();

	public SettingsDialog(int totalRamMb, int currentRamMb, string currentApiKey)
	{
		Text = "Settings";
		StartPosition = FormStartPosition.CenterParent;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = new Size(540, 330);
		BackColor = Color.FromArgb(22, 28, 41);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9.5f);

		Controls.Add(new Label
		{
			Text = "LAUNCHER SETTINGS",
			Location = new Point(24, 18),
			AutoSize = true,
			ForeColor = Color.FromArgb(166, 152, 255),
			Font = new Font("Segoe UI", 8f, FontStyle.Bold)
		});
		Controls.Add(new Label
		{
			Text = "Zav Client preferences",
			Location = new Point(24, 38),
			AutoSize = true,
			ForeColor = Color.White,
			Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold)
		});

		int maximum = Math.Max(2048, Math.Min(32768, totalRamMb - 512));
		int recommended = Math.Clamp(totalRamMb / 2, 2048, Math.Min(8192, maximum));

		Panel ramCard = Card(24, 82, 492, 104);
		ramCard.Controls.Add(new Label
		{
			Text = "RAM ALLOCATION",
			Location = new Point(18, 14),
			AutoSize = true,
			ForeColor = Color.FromArgb(166, 152, 255),
			Font = new Font("Segoe UI", 8f, FontStyle.Bold)
		});
		ramCard.Controls.Add(new Label
		{
			Text = "Memory given to Minecraft. This applies the next time a game starts.",
			Location = new Point(18, 36),
			AutoSize = true,
			ForeColor = Color.FromArgb(160, 172, 194)
		});
		ramAllocation.Minimum = 1024;
		ramAllocation.Maximum = maximum;
		ramAllocation.Increment = 512;
		ramAllocation.Value = Math.Clamp(currentRamMb, (int)ramAllocation.Minimum, maximum);
		ramAllocation.Location = new Point(18, 66);
		ramAllocation.Size = new Size(120, 28);
		ramAllocation.BackColor = Color.FromArgb(29, 36, 51);
		ramAllocation.ForeColor = Color.White;
		ramAllocation.Font = new Font("Segoe UI", 10f);
		ramCard.Controls.Add(ramAllocation);
		ramCard.Controls.Add(new Label
		{
			Text = "MB",
			Location = new Point(146, 70),
			AutoSize = true,
			ForeColor = Color.FromArgb(174, 185, 203),
			Font = new Font("Segoe UI", 9f, FontStyle.Bold)
		});
		ramCard.Controls.Add(new Label
		{
			Text = $"System: {totalRamMb / 1024} GB   •   Recommended: {recommended} MB",
			Location = new Point(236, 70),
			AutoSize = true,
			ForeColor = Color.FromArgb(128, 139, 160)
		});
		Controls.Add(ramCard);

		Panel keyCard = Card(24, 198, 492, 78);
		keyCard.Controls.Add(new Label
		{
			Text = "CURSEFORGE API KEY  (OPTIONAL)",
			Location = new Point(18, 12),
			AutoSize = true,
			ForeColor = Color.FromArgb(166, 152, 255),
			Font = new Font("Segoe UI", 8f, FontStyle.Bold)
		});
		apiKey.Text = currentApiKey;
		apiKey.UseSystemPasswordChar = true;
		apiKey.Location = new Point(18, 36);
		apiKey.Size = new Size(330, 28);
		apiKey.BackColor = Color.FromArgb(29, 36, 51);
		apiKey.ForeColor = Color.White;
		keyCard.Controls.Add(apiKey);
		CheckBox showKey = new CheckBox
		{
			Text = "Show key",
			Location = new Point(360, 38),
			AutoSize = true,
			ForeColor = Color.FromArgb(174, 185, 203)
		};
		showKey.CheckedChanged += delegate { apiKey.UseSystemPasswordChar = !showKey.Checked; };
		keyCard.Controls.Add(showKey);
		keyCard.Controls.Add(new Label
		{
			Text = "Encrypted for this Windows account.",
			Location = new Point(360, 57),
			AutoSize = true,
			ForeColor = Color.FromArgb(128, 139, 160)
		});
		Controls.Add(keyCard);

		Button cancel = new Button
		{
			Text = "Cancel",
			DialogResult = DialogResult.Cancel,
			Location = new Point(356, 288),
			Size = new Size(82, 30)
		};
		Button save = new Button
		{
			Text = "Save",
			Location = new Point(448, 288),
			Size = new Size(68, 30),
			BackColor = Color.FromArgb(126, 99, 255),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		save.Click += delegate
		{
			DialogResult = DialogResult.OK;
			Close();
		};
		Controls.Add(cancel);
		Controls.Add(save);
		AcceptButton = save;
		CancelButton = cancel;
	}

	private static Panel Card(int x, int y, int width, int height)
	{
		return new Panel
		{
			Location = new Point(x, y),
			Size = new Size(width, height),
			BackColor = Color.FromArgb(29, 36, 51),
			BorderStyle = BorderStyle.FixedSingle
		};
	}
}
