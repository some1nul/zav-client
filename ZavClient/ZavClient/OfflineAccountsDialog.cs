using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ZavClient;

internal sealed class OfflineAccountsDialog : Form
{
	private readonly string root;

	private readonly TextBox nameBox = new TextBox();

	private readonly ListBox accountList = new ListBox();

	private List<OfflineAccount> accounts;

	public OfflineAccountsDialog(string root)
	{
		this.root = root;
		accounts = OfflineAccounts.Load(root);
		Text = "Zav Client - Offline accounts";
		StartPosition = FormStartPosition.CenterParent;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = new Size(480, 400);
		BackColor = Color.FromArgb(22, 28, 41);
		ForeColor = Color.FromArgb(235, 239, 248);
		Font = new Font("Segoe UI", 9.5f);

		Controls.Add(new Label
		{
			Text = "Play without Microsoft sign-in",
			Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(22, 16)
		});
		Controls.Add(new Label
		{
			Text = "Offline sessions work for single-player and modded profiles. They cannot join servers that require a Microsoft-authenticated account.",
			Location = new Point(22, 48),
			Size = new Size(436, 44),
			ForeColor = Color.FromArgb(174, 185, 203)
		});
		Controls.Add(new Label
		{
			Text = "Player name",
			AutoSize = true,
			Location = new Point(22, 104),
			ForeColor = Color.White
		});
		nameBox.Location = new Point(22, 126);
		nameBox.Size = new Size(280, 26);
		Controls.Add(nameBox);

		Controls.Add(MakeButton("Add account", 312, 124, 146, AddAccount));

		accountList.Location = new Point(22, 168);
		accountList.Size = new Size(436, 160);
		accountList.BackColor = Color.FromArgb(16, 20, 31);
		accountList.ForeColor = Color.FromArgb(235, 239, 248);
		accountList.BorderStyle = BorderStyle.FixedSingle;
		accountList.DoubleClick += delegate
		{
			UseSelected();
		};
		Controls.Add(accountList);

		Controls.Add(MakeButton("Use selected", 22, 344, 128, UseSelected));
		Controls.Add(MakeButton("Delete", 158, 344, 100, DeleteSelected));
		Button close = MakeButton("Close", 362, 344, 96, delegate
		{
			DialogResult = DialogResult.Cancel;
			Close();
		});
		close.DialogResult = DialogResult.Cancel;
		Controls.Add(close);
		AcceptButton = close;
		CancelButton = close;

		RefreshList();
	}

	private Button MakeButton(string text, int x, int y, int width, Action onClick)
	{
		Button button = new Button
		{
			Text = text,
			Location = new Point(x, y),
			Size = new Size(width, 32),
			FlatStyle = FlatStyle.Flat,
			BackColor = Color.FromArgb(126, 99, 255),
			ForeColor = Color.White,
			Cursor = Cursors.Hand
		};
		button.FlatAppearance.BorderSize = 0;
		button.Click += delegate
		{
			onClick();
		};
		return button;
	}

	private void RefreshList()
	{
		accountList.Items.Clear();
		foreach (OfflineAccount account in accounts)
		{
			accountList.Items.Add(account.Name + "   (" + account.Id + ")");
		}
	}

	private void AddAccount()
	{
		try
		{
			OfflineAccount account = OfflineAccounts.Create(nameBox.Text);
			if (accounts.Any((OfflineAccount a) => a.Name.Equals(account.Name, StringComparison.OrdinalIgnoreCase)))
			{
				MessageBox.Show(this, "An offline account with that name already exists.", "Offline accounts", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return;
			}
			accounts.Add(account);
			OfflineAccounts.Save(root, accounts);
			nameBox.Text = "";
			RefreshList();
			accountList.SelectedIndex = accounts.Count - 1;
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, ex.Message, "Offline accounts", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
	}

	private void UseSelected()
	{
		int index = accountList.SelectedIndex;
		if (index < 0 || index >= accounts.Count)
		{
			MessageBox.Show(this, "Select an offline account first, or add one above.", "Offline accounts", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		OfflineAccounts.SetActive(root, accounts[index]);
		DialogResult = DialogResult.OK;
		Close();
	}

	private void DeleteSelected()
	{
		int index = accountList.SelectedIndex;
		if (index < 0 || index >= accounts.Count)
		{
			return;
		}
		OfflineAccount account = accounts[index];
		accounts.RemoveAt(index);
		OfflineAccounts.Save(root, accounts);
		RefreshList();

		try
		{
			OfflineAccount? active = AccountState.ReadActiveOffline(root);
			if (active != null && active.Name.Equals(account.Name, StringComparison.OrdinalIgnoreCase))
			{
				AccountState.ClearActiveOffline(root);
			}
		}
		catch
		{
		}
	}
}
