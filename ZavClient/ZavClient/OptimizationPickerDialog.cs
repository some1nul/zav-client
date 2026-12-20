using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ZavClient;

internal sealed class OptimizationPickerDialog : Form
{
	private readonly List<(string Slug, CheckBox Box)> options = new List<(string, CheckBox)>();

	private readonly CheckBox zavMenu = new CheckBox();

	public IReadOnlyList<string> SelectedSlugs => (from x in options
		where x.Box.Checked
		select x.Slug).ToArray();

	public bool UseHighFpsSettings { get; private set; }

	public bool EnableZavMenu
	{
		get
		{
			if (zavMenu.Enabled)
			{
				return zavMenu.Checked;
			}
			return false;
		}
	}

	public OptimizationPickerDialog(IEnumerable<(string Slug, string Description)> mods, bool allowZavMenu)
	{
		OptimizationPickerDialog optimizationPickerDialog = this;
		Text = "FPS options";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
		base.ShowInTaskbar = false;
		base.ClientSize = new Size(470, 420);
		BackColor = Color.FromArgb(22, 28, 41);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9f);
		Label value = new Label
		{
			Text = "Choose performance mods",
			Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(22, 18),
			ForeColor = Color.White
		};
		base.Controls.Add(value);
		Label value2 = new Label
		{
			Text = "Use Minecraft's own lighter video settings without mods, or optionally add compatible mods below.",
			AutoSize = false,
			Size = new Size(425, 42),
			Location = new Point(24, 53),
			ForeColor = Color.FromArgb(166, 177, 198)
		};
		base.Controls.Add(value2);
		CheckBox highFps = new CheckBox
		{
			Text = "Apply high-FPS video settings (no mods)",
			Checked = true,
			AutoSize = false,
			Size = new Size(420, 30),
			Location = new Point(27, 96),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Segoe UI", 9f, FontStyle.Bold)
		};
		highFps.CheckedChanged += delegate
		{
			optimizationPickerDialog.UseHighFpsSettings = highFps.Checked;
		};
		base.Controls.Add(highFps);
		UseHighFpsSettings = true;
		zavMenu.Text = (allowZavMenu ? "Zav Client title-screen menu (built in; uses Fabric)" : "Zav Client title-screen menu is unavailable for this profile/version");
		zavMenu.Checked = allowZavMenu;
		zavMenu.Enabled = allowZavMenu;
		zavMenu.AutoSize = false;
		zavMenu.Size = new Size(420, 29);
		zavMenu.Location = new Point(27, 122);
		zavMenu.ForeColor = (allowZavMenu ? Color.White : Color.FromArgb(120, 130, 148));
		zavMenu.FlatStyle = FlatStyle.Flat;
		base.Controls.Add(zavMenu);
		int num = 151;
		foreach (var mod in mods)
		{
			string item = mod.Slug;
			string item2 = mod.Description;
			CheckBox checkBox = new CheckBox
			{
				Text = item2,
				Checked = item is "sodium" or "lithium" or "ferrite-core" or "entityculling" or "immediatelyfast",
				AutoSize = false,
				Size = new Size(420, 31),
				Location = new Point(27, num),
				ForeColor = Color.FromArgb(225, 231, 242),
				FlatStyle = FlatStyle.Flat
			};
			base.Controls.Add(checkBox);
			options.Add((item, checkBox));
			num += 34;
		}
		Button button = new Button
		{
			Text = "Cancel",
			DialogResult = DialogResult.Cancel,
			Size = new Size(88, 34),
			Location = new Point(260, 371),
			BackColor = Color.FromArgb(35, 43, 59),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		Button button2 = new Button
		{
			Text = "Install selected",
			DialogResult = DialogResult.OK,
			Size = new Size(132, 34),
			Location = new Point(356, 371),
			BackColor = Color.FromArgb(126, 99, 255),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		base.Controls.Add(button);
		base.Controls.Add(button2);
		base.CancelButton = button;
		base.AcceptButton = button2;
	}
}
