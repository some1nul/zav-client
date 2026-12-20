using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ZavClient;

internal sealed class DeviceCodeForm : Form
{
	private readonly Action cancelSignIn;

	public DeviceCodeForm(ZavDeviceCode code, Action cancelSignIn)
	{
		DeviceCodeForm deviceCodeForm = this;
		this.cancelSignIn = cancelSignIn;
		Text = "Sign in to Microsoft";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.ShowInTaskbar = false;
		base.ClientSize = new Size(455, 235);
		BackColor = Color.FromArgb(22, 28, 41);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9.5f);
		base.Controls.Add(new Label
		{
			Text = "Finish signing in in your browser",
			Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(22, 18)
		});
		base.Controls.Add(new Label
		{
			Text = "Go to " + code.VerificationUrl + " and enter this one-time code:",
			AutoSize = true,
			Location = new Point(24, 62),
			ForeColor = Color.FromArgb(174, 185, 203)
		});
		TextBox value = new TextBox
		{
			Text = code.UserCode,
			ReadOnly = true,
			Font = new Font("Consolas", 23f, FontStyle.Bold),
			TextAlign = HorizontalAlignment.Center,
			Location = new Point(24, 96),
			Size = new Size(405, 45),
			BackColor = Color.FromArgb(13, 17, 26),
			ForeColor = Color.White,
			BorderStyle = BorderStyle.FixedSingle
		};
		base.Controls.Add(value);
		base.Controls.Add(new Label
		{
			Text = "Enter the code on Microsoft’s site. Zav Client waits for sign-in to finish.",
			AutoSize = false,
			Location = new Point(24, 153),
			Size = new Size(405, 36),
			ForeColor = Color.FromArgb(174, 185, 203)
		});
		Button button = new Button
		{
			Text = "Open Microsoft sign-in",
			Location = new Point(24, 194),
			Size = new Size(200, 30),
			BackColor = Color.FromArgb(126, 99, 255),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		button.Click += delegate
		{
			Process.Start(new ProcessStartInfo(code.VerificationUrl)
			{
				UseShellExecute = true
			});
		};
		Button button2 = new Button
		{
			Text = "Copy code",
			Location = new Point(240, 194),
			Size = new Size(92, 30)
		};
		button2.Click += delegate
		{
			Clipboard.SetText(code.UserCode);
		};
		Button button3 = new Button
		{
			Text = "Cancel",
			DialogResult = DialogResult.Cancel,
			Location = new Point(340, 194),
			Size = new Size(89, 30)
		};
		button3.Click += delegate
		{
			deviceCodeForm.cancelSignIn();
		};
		base.Controls.Add(button);
		base.Controls.Add(button2);
		base.Controls.Add(button3);
		base.CancelButton = button3;
	}
}
