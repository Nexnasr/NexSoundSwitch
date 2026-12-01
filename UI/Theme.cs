using System.Drawing;
using System.Windows.Forms;

namespace NexSoundSwitch.UI;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(18, 14, 26);
    public static readonly Color Surface = Color.FromArgb(30, 23, 42);
    public static readonly Color Border = Color.FromArgb(66, 50, 88);
    public static readonly Color Accent = Color.FromArgb(192, 43, 255);
    public static readonly Color AccentSoft = Color.FromArgb(233, 184, 255);
    public static readonly Color Text = Color.FromArgb(238, 233, 247);
    public static readonly Color Muted = Color.FromArgb(166, 156, 184);
    public static readonly Color Error = Color.FromArgb(255, 107, 138);

    public static Font Semibold(float size) =>
        new("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point);

    public static Font Regular(float size) =>
        new("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point);

    public static Button CreateButton(string text, bool primary)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Surface,
            ForeColor = primary ? Color.White : Text,
            Height = 32,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };

        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = primary
            ? Color.FromArgb(210, 74, 255)
            : Color.FromArgb(45, 35, 62);

        return button;
    }

    public static Label CreateLabel(string text, float size, Color color, bool semibold = false)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = semibold ? Semibold(size) : Regular(size),
            ForeColor = color,
            BackColor = Color.Transparent,
        };
    }
}
