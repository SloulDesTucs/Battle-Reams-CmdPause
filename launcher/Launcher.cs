using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal class Launcher : Form
{
	private TextBox folder = new TextBox();

	private Label status = new Label();

	private Button install = new Button();

	private Button play = new Button();

	private Button restore = new Button();

	private ComboBox resolution = new ComboBox();
 private Label resolutionLabel = new Label();
 private ComboBox edition = new ComboBox();

	private CheckBox skipIntros = new CheckBox();
	private CheckBox keepBranches = new CheckBox();
	private CheckBox summonHorses = new CheckBox();

	private string kind = "";

	public Launcher()
	{
		Text = "Battle Realms - CmdPause";
		base.ClientSize = new Size(610, 528);
		MinimumSize = new Size(626, 567);
		MaximumSize = MinimumSize;
		base.StartPosition = FormStartPosition.CenterScreen;
		Font = new Font("Segoe UI", 10f);
		BackColor = Color.FromArgb(24, 32, 30);
		ForeColor = Color.FromArgb(239, 236, 222);
		Label value = new Label
		{
			Text = "BATTLE REALMS",
			Font = new Font("Segoe UI", 23f, FontStyle.Bold),
			Location = new Point(28, 22),
			Size = new Size(285, 45)
		};
		base.Controls.Add(value);
		Button button = new Button
		{
			Text = "About",
			Anchor = (AnchorStyles.Top | AnchorStyles.Right)
		};
		button.SetBounds(482, 27, 98, 32);
		Style(button);
		base.Controls.Add(button);
		EventHandler value2 = delegate
		{
			ShowAbout();
		};
		button.Click += value2;
		BalanceEmblem value3 = new BalanceEmblem
		{
			Location = new Point(326, 44),
			Size = new Size(104, 76),
			BackColor = BackColor
		};
		base.Controls.Add(value3);
		base.Controls.Add(new Label
		{
			Text = "CmdPause",
			Font = new Font("Segoe UI", 14f),
			ForeColor = Color.FromArgb(218, 186, 112),
			Location = new Point(30, 70),
			Size = new Size(285, 30)
		});
		base.Controls.Add(new Label
		{
			Text = "Game folder",
			Location = new Point(30, 120),
			Size = new Size(500, 24)
		});
		folder.SetBounds(30, 148, 326, 29);
		folder.Text = Program.FindGameFolder();
		folder.ReadOnly = false;
        folder.Leave += delegate { CommitFolderPath(); };
        folder.KeyDown += delegate(object sender, KeyEventArgs e) {
            if(e.KeyCode == Keys.Enter) { CommitFolderPath(); e.Handled=true; e.SuppressKeyPress=true; }
        };
		base.Controls.Add(folder);
        Button autoDetect = new Button { Text = "Auto-detect" };
        autoDetect.SetBounds(364, 146, 110, 32);
        Style(autoDetect);
        Controls.Add(autoDetect);
        autoDetect.Click += delegate {
            try {
                bool zen = edition.SelectedIndex == 1;
                string detected = zen ? ZenEdition.FindFolder() : Program.FindGameFolder();
                bool found = zen ? ZenEdition.IsInstalled(detected) : Program.IsSupportedFolder(detected);
                if (!found) {
                    status.Text = "No supported " + (zen ? "Zen Edition" : "Legacy") + " installation found. Paste its path or use Browse.";
                    return;
                }
                folder.Text = detected;
                CommitFolderPath();
            } catch (IOException) {
                status.Text = "Could not detect or remember the game folder. Paste its path or use Browse.";
            } catch (UnauthorizedAccessException) {
                status.Text = "Could not access the game folder settings. Paste its path or use Browse.";
            } catch (System.Security.SecurityException) {
                status.Text = "Could not access installation information. Paste its path or use Browse.";
            }
        };

		Button button2 = new Button
		{
			Text = "Browse…"
		};
		button2.SetBounds(482, 146, 98, 32);
		Style(button2);
		base.Controls.Add(button2);
		button2.Click += delegate
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog
			{
				Description = "Select the folder containing Battle_Realms_F.exe",
				SelectedPath = (Directory.Exists(folder.Text) ? folder.Text : Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles))
			})
			{
				if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
				{
					folder.Text = folderBrowserDialog.SelectedPath;
					if(edition.SelectedIndex==0) Program.RememberGameFolder(folder.Text);else ZenEdition.Remember(folder.Text);
					RefreshStatus();
				}
			}
		};
        resolutionLabel.Text = "Resolution";
        resolutionLabel.Location = new Point(30, 195);
        resolutionLabel.Size = new Size(150, 25);
        Controls.Add(resolutionLabel);
		resolution.DropDownStyle = ComboBoxStyle.DropDownList;
		resolution.SetBounds(180, 191, 180, 30);
		resolution.Items.AddRange(Program.DisplayModes());
		string text = "1024 x 768";
		try
		{
			string input = File.ReadAllText(Path.Combine(folder.Text, "Battle_Realms.ini"));
			Match match = Regex.Match(input, "(?im)^\\s*Width\\s*=\\s*(\\d+)");
			Match match2 = Regex.Match(input, "(?im)^\\s*Height\\s*=\\s*(\\d+)");
			if (match.Success && match2.Success)
			{
				text = match.Groups[1].Value + " x " + match2.Groups[1].Value;
			}
		}
		catch
		{
		}
		resolution.SelectedItem = Program.ReadResolutionChoice();
		if (resolution.SelectedIndex < 0)
		{
			resolution.SelectedIndex = 0;
		}
		resolution.SelectedIndexChanged += delegate {
			try { Program.RememberResolutionChoice(resolution.SelectedItem as string); }
			catch (IOException) { status.Text = "Could not save the resolution preference. Your choice applies to this session."; }
			catch (UnauthorizedAccessException) { status.Text = "Could not save the resolution preference. Your choice applies to this session."; }
		};
		base.Controls.Add(resolution);
		skipIntros.Text = "Skip startup logos";
		skipIntros.Checked = true;
		skipIntros.AutoSize = true;
		skipIntros.Enabled = true;
		skipIntros.Location = new Point(30, 230);
		base.Controls.Add(skipIntros);
		keepBranches.Text = "Allow playing both Arah & Garrin missions (Dragon Campaign)";
		keepBranches.UseMnemonic = false;
		keepBranches.AutoSize = true;
		keepBranches.Location = new Point(30, 258);
		keepBranches.Checked = Program.ReadCampaignChoice();
		keepBranches.CheckedChanged += delegate {
			try { Program.RememberCampaignChoice(keepBranches.Checked); }
			catch (IOException) { status.Text = "Could not save the campaign preference. Your choice applies to this session."; }
			catch (UnauthorizedAccessException) { status.Text = "Could not save the campaign preference. Your choice applies to this session."; }
		};
		base.Controls.Add(keepBranches);
		new ToolTip().SetToolTip(keepBranches, "After winning either recruitment mission, choose the other branch or continue normally. Both recruited heroes carry into later Dragon missions. Your choice is remembered.");
		summonHorses.Text = "Allow Garrin to summon a horse when none is available";
		summonHorses.AutoSize = true;
		summonHorses.Location = new Point(30, 286);
		summonHorses.Checked = Program.ReadHorseChoice();
		summonHorses.CheckedChanged += delegate {
			try { Program.RememberHorseChoice(summonHorses.Checked); }
			catch (IOException) { status.Text = "Could not save the horse preference. Your choice applies to this session."; }
			catch (UnauthorizedAccessException) { status.Text = "Could not save the horse preference. Your choice applies to this session."; }
		};
		base.Controls.Add(summonHorses);
		new ToolTip().SetToolTip(summonHorses, "If no wild horse can answer, a horse appears near the closest reachable map edge and runs to Garrin. Single-player only; disabled automatically in multiplayer. Normal stamina cost applies. Your choice is remembered; takes effect when launching the game.");
		status.SetBounds(30, 318, 550, 48);
		base.Controls.Add(status);
		play.Text = "Play Battle Realms";
		play.SetBounds(30, 375, 550, 48);
		Style(play);
		play.BackColor = Color.FromArgb(192, 157, 85);
		play.ForeColor = Color.FromArgb(24, 32, 30);
		play.Font = new Font(Font, FontStyle.Bold);
		base.Controls.Add(play);
		install.SetBounds(30, 436, 268, 38);
		restore.Text = "Restore original game";
		restore.SetBounds(312, 436, 268, 38);
		Style(install);
		Style(restore);
		base.Controls.Add(install);
		base.Controls.Add(restore);
		install.Click += delegate
		{
			Apply(true);
		};
		restore.Click += delegate
		{
			Apply(false);
		};
		play.Click += delegate
		{
			try
			{
				if (Program.Running())
				{
					MessageBox.Show("Battle Realms is already running. Switch to the game to continue.", Text);
					return;
				}
                if(edition.SelectedIndex==1){
                    using(Process helper=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--zen-launch \""+folder.Text+"\" "+(skipIntros.Checked?"skip":"show")+" "+(keepBranches.Checked?"campaign":"standard")+" "+(summonHorses.Checked?"horses":"normal")){UseShellExecute=true,Verb="runas"})){helper.WaitForExit();}
                    return;
                }
				string text2 = resolution.SelectedItem as string;
				HutSpawn.Validate(folder.Text);
				if (keepBranches.Checked) Campaign.Validate(folder.Text);
				if (summonHorses.Checked) HorseSummon.Validate(folder.Text);
				if (text2 != "In-game resolution" && Array.IndexOf(Program.DisplayModes(), text2) >= 0)
				{
					using (Process process = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--resolution \"" + folder.Text + "\" \"" + text2 + "\"")
					{
						UseShellExecute = true,
						Verb = "runas"
					}))
					{
						process.WaitForExit();
						if (process.ExitCode != 0)
						{
							return;
						}
					}
				}
				Process process2 = LegacyGraphics.Start(folder.Text);
				if (skipIntros.Checked && process2 != null)
				{
					Program.SkipOpeningCinematics(process2);
				}
				if (process2 != null)
				{
					Foundations.Enable(process2, folder.Text);
					HutSpawn.Enable(process2);
                    DismountGuard.Enable(process2);
                    LegacyStats.Enable(process2);
                    HutDefaults.Enable(process2);
                    GroupGear.Enable(process2);
                    HorseMarker.Enable(process2);
					if (keepBranches.Checked) Campaign.Enable(process2);
					if (summonHorses.Checked) HorseSummon.Enable(process2);
				}
			}
			catch (System.ComponentModel.Win32Exception ex)
			{
				if (ex.NativeErrorCode != 1223)
				{
					MessageBox.Show(ex.Message, Text);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, Text);
			}
			RefreshStatus();
		};
        foreach (Control control in Controls) if(control.Top >= 120) control.Top += 40;
        MaximumSize=Size.Empty;MinimumSize=new Size(626,607);ClientSize=new Size(610,568);MaximumSize=MinimumSize;
        Controls.Add(new Label {Text="Game edition", Location=new Point(30,122), Size=new Size(140,25)});
        edition.DropDownStyle=ComboBoxStyle.DropDownList;
        edition.SetBounds(180,118,180,30);edition.Items.AddRange(new object[]{"Legacy","Zen Edition"});
        Controls.Add(edition);
        edition.SelectedIndexChanged += delegate {
            bool zen=edition.SelectedIndex==1;
            try{ZenEdition.RememberChoice(edition.SelectedIndex);}catch(IOException){}catch(UnauthorizedAccessException){}
            folder.Text=zen?ZenEdition.FindFolder():Program.FindGameFolder();
            resolution.Enabled=!zen;keepBranches.Enabled=true;summonHorses.Enabled=true;
            RefreshStatus();
        };
        edition.SelectedIndex=ZenEdition.ReadChoice();
		base.Activated += delegate
		{
			RefreshStatus();
		};
		RefreshStatus();
	}

    private void CommitFolderPath()
    {
        string path = folder.Text.Trim().Trim('"');
        try {
            if(string.Equals(Path.GetFileName(path), "Battle_Realms_F.exe", StringComparison.OrdinalIgnoreCase))
                path = Path.GetDirectoryName(path);
            folder.Text = path;
            if(Directory.Exists(path) && File.Exists(Path.Combine(path, "Battle_Realms_F.exe"))) {
                if(edition.SelectedIndex==1) ZenEdition.Remember(path);
                else Program.RememberGameFolder(path);
            }
        } catch(ArgumentException) { }
          catch(IOException) { }
          catch(UnauthorizedAccessException) { }
        RefreshStatus();
    }

	private void ShowAbout()
	{
		Form form = new Form();
		form.Text = "About Battle Realms - CmdPause";
		form.ClientSize = new Size(570, 405);
		form.FormBorderStyle = FormBorderStyle.FixedDialog;
		form.MaximizeBox = false;
		form.MinimizeBox = false;
		form.ShowInTaskbar = false;
		form.StartPosition = FormStartPosition.CenterParent;
		form.Font = new Font("Segoe UI", 10f);
		form.BackColor = BackColor;
		form.ForeColor = ForeColor;
		using (Form form2 = form)
		{
			Label label = new Label();
			label.Text = "Created by Sloul Des Tucs";
			label.Location = new Point(22, 20);
			label.Size = new Size(520, 26);
			label.ForeColor = ForeColor;
			Label value = label;
			form2.Controls.Add(value);
			Label label2 = new Label();
			label2.Text = "Disclaimer";
			label2.Font = new Font(form2.Font, FontStyle.Bold);
			label2.Location = new Point(22, 67);
			label2.Size = new Size(520, 24);
			Label value2 = label2;
			form2.Controls.Add(value2);
			Label label3 = new Label();
			label3.Text = "Battle Realms and its original game content remain the property of their respective rights holders. CmdPause is an unofficial community mod and is not affiliated with or endorsed by them.\n\nThis software is provided as-is without warranty. Use it at your own risk.";
			label3.Location = new Point(22, 93);
			label3.Size = new Size(525, 115);
			label3.ForeColor = ForeColor;
			Label value3 = label3;
			form2.Controls.Add(value3);
			Label label4 = new Label();
			label4.Text = "Credits";
			label4.Font = new Font(form2.Font, FontStyle.Bold);
			label4.Location = new Point(22, 220);
			label4.Size = new Size(520, 24);
			Label value4 = label4;
			form2.Controls.Add(value4);
			Label label5 = new Label();
			label5.Text = "Developed by Sloul Des Tucs with assistance from OpenAI Codex.";
			label5.Location = new Point(22, 246);
			label5.Size = new Size(525, 52);
			label5.ForeColor = ForeColor;
			Label value5 = label5;
			form2.Controls.Add(value5);
			Label label6 = new Label();
			label6.Text = "Join us!";
			label6.Font = new Font(form2.Font, FontStyle.Bold);
			label6.Location = new Point(22, 308);
			label6.Size = new Size(520, 24);
			Label value6 = label6;
			form2.Controls.Add(value6);
			Label label7 = new Label();
			label7.Text = "Join us at Pause Tacticality for more games and RTS featuring tactical pause:";
			label7.Location = new Point(22, 337);
			label7.Size = new Size(525, 24);
			label7.ForeColor = ForeColor;
			Label value7 = label7;
			form2.Controls.Add(value7);
			LinkLabel linkLabel = new LinkLabel();
			linkLabel.Text = "https://steamcommunity.com/groups/pausetacticality";
			linkLabel.Location = new Point(22, 367);
			linkLabel.Size = new Size(525, 24);
			linkLabel.LinkColor = Color.FromArgb(93, 190, 190);
			linkLabel.ActiveLinkColor = Color.FromArgb(218, 186, 112);
			linkLabel.VisitedLinkColor = Color.FromArgb(130, 170, 170);
			LinkLabel linkLabel2 = linkLabel;
			linkLabel2.Links.Add(0, linkLabel2.Text.Length, "https://steamcommunity.com/groups/pausetacticality");
			linkLabel2.LinkClicked += delegate(object s, LinkLabelLinkClickedEventArgs e)
			{
				Process.Start(e.Link.LinkData.ToString());
			};
			form2.Controls.Add(linkLabel2);
			form2.ShowDialog(this);
		}
	}

	private void Style(Button b)
	{
		b.FlatStyle = FlatStyle.Flat;
		b.FlatAppearance.BorderColor = Color.FromArgb(93, 111, 98);
		b.BackColor = Color.FromArgb(43, 57, 48);
		b.ForeColor = ForeColor;
		b.Cursor = Cursors.Hand;
	}

	private void RefreshStatus()
	{
        bool legacy = edition.SelectedIndex != 1;
        install.Visible = restore.Visible = resolution.Visible = resolutionLabel.Visible = legacy;
        resolution.Enabled = legacy;
        if(edition.SelectedIndex==1){
            resolution.Enabled=false;install.Enabled=false;restore.Enabled=false;play.Enabled=ZenEdition.IsInstalled(folder.Text);
            status.Text=ZenEdition.IsInstalled(folder.Text)?"":"Zen Edition not found. Choose its Steam folder with Browse.";
            return;
        }
		kind = "unknown";
		try
		{
			string text = Program.Hash(File.ReadAllBytes(Program.Exe(folder.Text)));
			kind = ((text == Program.Data.original_sha256) ? "original" : ((text == Program.Data.patched_sha256) ? "modded" : ((text == "c74f845a179c8c460a4095991ef580bd06ce940b1797a1cfaad5c80057ade7b7" || text == "4f7cff1177af2131538126f96576722cf5121dc310705c3bb9934390c5d3eb53") ? "legacy" : "unknown")));
		}
		catch
		{
			kind = "missing";
		}
		bool flag = Program.Running();
        status.Text = kind == "missing" ? "Game not found. Choose its folder with Browse." :
            kind == "unknown" ? "This game version is not supported. Game files will stay untouched." : "";

		play.Enabled = kind == "original" || kind == "modded" || kind == "legacy";
		install.Text = ((kind == "legacy") ? "Update CmdPause" : "Install CmdPause");
		install.Enabled = !flag && (kind == "original" || kind == "legacy");
		restore.Enabled = !flag && (kind == "modded" || kind == "legacy");
	}

	private void Apply(bool installing)
	{
		try
		{
			if (Program.Running())
			{
				throw new Exception("Close Battle Realms first, then try again.");
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--apply " + (installing ? "install" : "restore") + " \"" + folder.Text + "\"");
			processStartInfo.UseShellExecute = true;
			processStartInfo.Verb = "runas";
			ProcessStartInfo startInfo = processStartInfo;
			using (Process process = Process.Start(startInfo))
			{
				process.WaitForExit();
				if (process.ExitCode != 0)
				{
					throw new Exception("The requested change did not complete. See the message shown by the administrator window.");
				}
			}
		}
		catch (Win32Exception ex)
		{
			if (ex.NativeErrorCode != 1223)
			{
				MessageBox.Show(ex.Message, Text);
			}
		}
		catch (Exception ex2)
		{
			MessageBox.Show(ex2.Message, Text);
		}
		RefreshStatus();
	}
}
