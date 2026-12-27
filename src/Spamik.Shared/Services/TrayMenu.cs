using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.Utils.Svg;
using Spamik.Shared.Resources;

namespace Spamik.Shared.Services;

/// <summary>
/// Menu of the icon in the notification area. It draws itself, so it looks the same in both applications.
/// The sizes, colors and position are those of a menu in the Windows 11 theme of the DevExpress library for WPF.
/// </summary>
internal sealed class TrayMenu : ContextMenuStrip
{
    // Sizes in device-independent units.
    private const int BorderWidth = 1;
    private const int BorderRadius = 8;
    private const int BorderPadding = 5;
    private const int ItemHeight = 29;
    private const int ItemRadius = 4;
    private const int IconLeft = 5;
    private const int IconSize = 16;
    private const int TextLeft = 31;
    private const int TextRight = 61;
    private const int TextSize = 12;

    /// <summary>Distance from the pointer when the menu is above it or on its left.</summary>
    private const int PointerDistance = 5;

    private readonly Func<bool> isDark;
    private int arrangedDpi;
    private Point pointer;

    /// <param name="isDark">Returns whether the menu should have dark colors. Called every time the menu is opened.</param>
    /// <param name="open">Opens the main window.</param>
    /// <param name="exit">Ends the application.</param>
    public TrayMenu(Func<bool> isDark, Action open, Action exit)
    {
        this.isDark = isDark;
        AutoSize = false;
        ShowImageMargin = false;
        Add(Strings.Exit, "Power.svg", exit);
        Add(Strings.Open, "FolderOpen.svg", open);
        Arrange();
    }

    /// <summary>
    /// Space above and below the items. On the sides it is a part of the items, which always have the full width.
    /// </summary>
    protected override Padding DefaultPadding =>
        new(0, LogicalToDeviceUnits(BorderPadding), 0, LogicalToDeviceUnits(BorderPadding));

    /// <summary>
    /// Returns the position of a menu whose corner touches the pointer. The menu is on the right of the pointer and below
    /// it, or on the opposite side when there is not enough space.
    /// </summary>
    /// <param name="pointer">Position of the pointer.</param>
    /// <param name="size">Size of the menu.</param>
    /// <param name="distance">Distance from the pointer when the menu is above it or on its left.</param>
    /// <param name="area">Part of the screen that the menu may cover.</param>
    public static Point GetLocation(Point pointer, Size size, int distance, Rectangle area)
    {
        var left = pointer.X + size.Width + distance <= area.Right ? pointer.X : pointer.X - size.Width - distance;
        var top = pointer.Y + size.Height + distance <= area.Bottom ? pointer.Y : pointer.Y - size.Height - distance;
        return new Point(Math.Max(left, area.Left), Math.Max(top, area.Top));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.RoundCorners(Handle);
    }

    protected override void OnOpening(CancelEventArgs e)
    {
        base.OnOpening(e);
        Renderer = new MenuRenderer(isDark() ? MenuColors.Dark : MenuColors.Light);
        Arrange();

        // Moves the menu before it is visible.
        pointer = Cursor.Position;
        Location = pointer;
    }

    /// <summary>Replaces the position. By default the menu of an icon is on the left of the pointer.</summary>
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        // The icon is usually on the taskbar, which is outside the working area. Then the menu may cover the taskbar.
        var screen = Screen.FromPoint(pointer);
        var area = screen.WorkingArea.Contains(pointer) ? screen.WorkingArea : screen.Bounds;
        var location = GetLocation(pointer, new Size(width, height), LogicalToDeviceUnits(PointerDistance), area);
        base.SetBoundsCore(location.X, location.Y, width, height, specified);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (ToolStripItem item in Items)
            {
                item.Image?.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    private static Image DrawIcon(string icon, int size)
    {
        using var stream = typeof(TrayMenu).Assembly.GetManifestResourceStream(icon)!;
        return SvgBitmap.FromStream(stream).Render(new Size(size, size), null);
    }

    private void Add(string text, string icon, Action action)
    {
        var item = new ToolStripMenuItem(text) { AutoSize = false, Margin = Padding.Empty, Tag = icon };
        item.Click += (_, _) => action();
        Items.Add(item);
    }

    /// <summary>Calculates the sizes again when the scale of the monitor has changed.</summary>
    private void Arrange()
    {
        if (arrangedDpi == DeviceDpi)
        {
            return;
        }

        arrangedDpi = DeviceDpi;
        SuspendLayout();
        Font = new Font("Segoe UI", LogicalToDeviceUnits(TextSize), GraphicsUnit.Pixel);
        var textWidth = Items.Cast<ToolStripItem>().Max(item => MenuRenderer.MeasureText(item.Text, Font));
        var itemSize = new Size(
            textWidth + LogicalToDeviceUnits((2 * BorderPadding) + TextLeft + TextRight), LogicalToDeviceUnits(ItemHeight));
        Size = new Size(itemSize.Width, (itemSize.Height * Items.Count) + DefaultPadding.Vertical);
        foreach (ToolStripItem item in Items)
        {
            item.Size = itemSize;
            item.Image?.Dispose();
            item.Image = DrawIcon((string)item.Tag!, LogicalToDeviceUnits(IconSize));
        }

        ResumeLayout(performLayout: true);
    }

    private sealed record MenuColors(Color Background, Color Border, Color Text, Color Highlight)
    {
        public static MenuColors Dark { get; } =
            new(Gray(0x2C), Gray(0x16), Color.White, Color.FromArgb(0x0F, Color.White));

        public static MenuColors Light { get; } =
            new(Gray(0xF9), Gray(0xE7), Gray(0x1A), Color.FromArgb(0x0F, Color.Black));

        private static Color Gray(int level) => Color.FromArgb(level, level, level);
    }

    private sealed class MenuRenderer(MenuColors colors) : ToolStripRenderer
    {
        private const TextFormatFlags TextFormat =
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

        public static int MeasureText(string? text, Font font) => TextRenderer.MeasureText(text, font, Size.Empty, TextFormat).Width;

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            // Windows cuts off the corners.
            e.Graphics.Clear(colors.Border);
            var border = e.ToolStrip.LogicalToDeviceUnits(BorderWidth);
            var inside = Rectangle.Inflate(new Rectangle(Point.Empty, e.ToolStrip.Size), -border, -border);
            FillRounded(e.Graphics, colors.Background, inside, e.ToolStrip.LogicalToDeviceUnits(BorderRadius) - border);
        }

        /// <summary>Draws the whole item, because the places of the icon and the text do not depend on the library.</summary>
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var menu = e.ToolStrip!;
            var padding = menu.LogicalToDeviceUnits(BorderPadding);
            var bounds = new Rectangle(padding, 0, e.Item.Width - (2 * padding), e.Item.Height);
            if (e.Item.Selected)
            {
                // The border has the same transparent color as the inside, so it is twice as distinct.
                var radius = menu.LogicalToDeviceUnits(ItemRadius);
                var border = menu.LogicalToDeviceUnits(BorderWidth);
                FillRounded(e.Graphics, colors.Highlight, bounds, radius);
                FillRounded(e.Graphics, colors.Highlight, bounds, radius, border);
            }

            var icon = e.Item.Image!;
            var iconLeft = bounds.Left + menu.LogicalToDeviceUnits(IconLeft);
            e.Graphics.DrawImage(icon, new Rectangle(iconLeft, (bounds.Height - icon.Height) / 2, icon.Width, icon.Height));

            var text = Rectangle.FromLTRB(bounds.Left + menu.LogicalToDeviceUnits(TextLeft), 0, bounds.Right, bounds.Bottom);
            TextRenderer.DrawText(e.Graphics, e.Item.Text, e.Item.Font, text, colors.Text, TextFormat);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
        }

        /// <summary>Fills a rectangle with rounded corners, or only its border when the width of the border is given.</summary>
        private static void FillRounded(Graphics graphics, Color color, Rectangle bounds, int radius, int border = 0)
        {
            using var path = new GraphicsPath();
            path.AddRoundedRectangle(bounds, new Size(radius * 2, radius * 2));
            if (border > 0)
            {
                var diameter = (radius - border) * 2;
                path.AddRoundedRectangle(Rectangle.Inflate(bounds, -border, -border), new Size(diameter, diameter));
            }

            using var brush = new SolidBrush(color);
            var state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.FillPath(brush, path);
            graphics.Restore(state);
        }
    }
}
