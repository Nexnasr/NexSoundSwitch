using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using NexSoundSwitch.Core;
using NexSoundSwitch.Localization;

namespace NexSoundSwitch.UI;

internal sealed class AboutForm : Form
{
    public AboutForm(Strings strings)
    {
        Text = string.Format(strings.AboutTitleFormat, AppInfo.Name);
        ClientSize = new Size(420, 322);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = AppIcons.WindowIcon;

        RightToLeft = strings.IsRtl ? System.Windows.Forms.RightToLeft.Yes : System.Windows.Forms.RightToLeft.No;
        RightToLeftLayout = strings.IsRtl;

        CreateControls(strings);
    }

    private void CreateControls(Strings strings)
    {
        var logo = new PictureBox
        {
            Location = new Point(24, 22),
            Size = new Size(64, 64),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Image = AppIcons.LoadLogo(),
        };
        FormClosed += (_, _) => logo.Image?.Dispose();
        Controls.Add(logo);

        var title = Theme.CreateLabel(AppInfo.Name, 16f, Theme.AccentSoft, semibold: true);
        title.Location = new Point(102, 26);
        Controls.Add(title);

        var version = Theme.CreateLabel(string.Format(strings.VersionLineFormat, AppInfo.Version), 9f, Theme.Muted);
        version.Location = new Point(104, 58);
        Controls.Add(version);

        var description = Theme.CreateLabel(strings.AboutDescription, 9.5f, Theme.Text);
        description.AutoSize = false;
        description.Location = new Point(24, 108);
        description.Size = new Size(372, 56);
        Controls.Add(description);

        var separator = new Panel
        {
            Location = new Point(24, 176),
            Size = new Size(372, 1),
            BackColor = Theme.Border,
        };
        Controls.Add(separator);

        var developerCaption = Theme.CreateLabel(strings.Developer, 9f, Theme.Muted);
        developerCaption.Location = new Point(24, 194);
        Controls.Add(developerCaption);

        var developer = Theme.CreateLabel(AppInfo.Developer, 9.5f, Theme.Text, semibold: true);
        developer.Location = new Point(112, 193);
        Controls.Add(developer);

        var projectCaption = Theme.CreateLabel(strings.Project, 9f, Theme.Muted);
        projectCaption.Location = new Point(24, 220);
        Controls.Add(projectCaption);

        var link = new LinkLabel
        {
            Text = AppInfo.RepositoryUrl.Replace("https://", string.Empty),
            AutoSize = true,
            Location = new Point(112, 219),
            Font = Theme.Regular(9.5f),
            LinkColor = Theme.Accent,
            ActiveLinkColor = Theme.AccentSoft,
            VisitedLinkColor = Theme.Accent,
            LinkBehavior = LinkBehavior.HoverUnderline,
            BackColor = Color.Transparent,
            RightToLeft = System.Windows.Forms.RightToLeft.No,
        };
        link.LinkClicked += (_, _) => OpenRepository(strings);
        Controls.Add(link);

        var footer = Theme.CreateLabel(strings.TechLine, 8.5f, Theme.Muted);
        footer.Location = new Point(24, 254);
        Controls.Add(footer);

        var close = Theme.CreateButton(strings.Close, primary: true);
        close.Location = new Point(292, 274);
        close.Size = new Size(104, 32);
        close.Click += (_, _) => Close();
        Controls.Add(close);

        AcceptButton = close;
        CancelButton = close;
    }

    private static void OpenRepository(Strings strings)
    {
        try
        {
            Process.Start(new ProcessStartInfo(AppInfo.RepositoryUrl) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(
                string.Format(strings.CouldNotOpenProjectFormat, AppInfo.RepositoryUrl),
                AppInfo.Name,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
