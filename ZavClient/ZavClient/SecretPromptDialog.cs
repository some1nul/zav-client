using System;
using System.Drawing;
using System.Windows.Forms;

namespace ZavClient;

internal sealed class SecretPromptDialog : Form
{
	private readonly TextBox value = new TextBox();

	public string Value => value.Text.Trim();

	public SecretPromptDialog(string title, string message)
	{
		Text = title;
		StartPosition = FormStartPosition.CenterParent;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = new Size(520, 195);
		BackColor = Color.FromArgb(22, 28, 41);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9.5f);
		Controls.Add(new Label
		{
			Text = message,
			Location = new Point(22, 18),
			Size = new Size(475, 54),
			ForeColor = Color.FromArgb(174, 185, 203)
		});
		value.Location = new Point(24, 82);
		value.Size = new Size(468, 28);
		value.UseSystemPasswordChar = true;
		Controls.Add(value);
		CheckBox show = new CheckBox
		{
			Text = "Show key",
			AutoSize = true,
			Location = new Point(24, 118),
			ForeColor = Color.FromArgb(174, 185, 203)
		};
		show.CheckedChanged += delegate { value.UseSystemPasswordChar = !show.Checked; };
		Controls.Add(show);
		Button cancelButton = new Button
		{
			Text = "Cancel",
			DialogResult = DialogResult.Cancel,
			Location = new Point(317, 148),
			Size = new Size(82, 30)
		};
		Button continueButton = new Button
		{
			Text = "Continue",
			Location = new Point(410, 148),
			Size = new Size(82, 30),
			BackColor = Color.FromArgb(126, 99, 255),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		continueButton.Click += delegate
		{
			if (!string.IsNullOrWhiteSpace(Value))
			{
				DialogResult = DialogResult.OK;
				Close();
			}
		};
		Controls.Add(cancelButton);
		Controls.Add(continueButton);
		AcceptButton = continueButton;
		CancelButton = cancelButton;
	}
}
