using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZavClient;

internal class ZavCard : Panel
{
	private const int CornerRadius = 12;

	public ZavCard()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.FromArgb(18, 22, 34);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		UpdateRegion();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		UpdateRegion();
	}

	private void UpdateRegion()
	{
		if (Width <= 0 || Height <= 0)
		{
			return;
		}
		using GraphicsPath path = RoundedRectangle(ClientRectangle, CornerRadius);
		Region = new Region(path);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		Rectangle bounds = ClientRectangle;
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (GraphicsPath path = RoundedRectangle(bounds, CornerRadius))
		using (SolidBrush brush = new SolidBrush(Color.FromArgb(20, 25, 39)))
		{
			e.Graphics.FillPath(brush, path);
		}
		using (GraphicsPath path = RoundedRectangle(bounds, CornerRadius))
		using (Pen pen = new Pen(Color.FromArgb(62, 54, 96)))
		{
			e.Graphics.DrawPath(pen, path);
		}
		using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, 3, Math.Max(1, bounds.Height)), Color.FromArgb(140, 126, 99, 255), Color.Transparent, LinearGradientMode.Horizontal))
		{
			e.Graphics.FillRectangle(glow, new Rectangle(0, 1, 3, Math.Max(1, bounds.Height - 2)));
		}
	}

	private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
	{
		GraphicsPath path = new GraphicsPath();
		int r = Math.Max(1, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2));
		path.AddArc(bounds.X, bounds.Y, r, r, 180f, 90f);
		path.AddArc(bounds.Right - r, bounds.Y, r, r, 270f, 90f);
		path.AddArc(bounds.Right - r, bounds.Bottom - r, r, r, 0f, 90f);
		path.AddArc(bounds.X, bounds.Bottom - r, r, r, 90f, 90f);
		path.CloseFigure();
		return path;
	}
}

internal sealed class HeroPanel : Panel
{
	private const int CornerRadius = 14;
	private readonly Image image;

	public HeroPanel(Image image)
	{
		this.image = image;
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.FromArgb(10, 12, 20);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		UpdateRegion();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		UpdateRegion();
	}

	private void UpdateRegion()
	{
		if (Width <= 0 || Height <= 0)
		{
			return;
		}
		using GraphicsPath path = RoundedRectangle(ClientRectangle, CornerRadius);
		Region = new Region(path);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		Rectangle bounds = ClientRectangle;
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (image.Width > 0 && image.Height > 0)
		{
			double scale = Math.Max((double)bounds.Width / image.Width, (double)bounds.Height / image.Height);
			int width = (int)Math.Ceiling(image.Width * scale);
			int height = (int)Math.Ceiling(image.Height * scale);
			Rectangle draw = new Rectangle(bounds.X + (bounds.Width - width) / 2, bounds.Y + (bounds.Height - height) / 2, width, height);
			e.Graphics.DrawImage(image, draw);
		}
		using (LinearGradientBrush overlay = new LinearGradientBrush(bounds, Color.FromArgb(238, 8, 10, 18), Color.FromArgb(178, 20, 16, 42), LinearGradientMode.Horizontal))
		{
			e.Graphics.FillRectangle(overlay, bounds);
		}
		using (GraphicsPath path = RoundedRectangle(bounds, CornerRadius))
		using (Pen pen = new Pen(Color.FromArgb(72, 60, 112)))
		{
			e.Graphics.DrawPath(pen, path);
		}
		using (SolidBrush edge = new SolidBrush(Color.FromArgb(190, 126, 99, 255)))
		{
			e.Graphics.FillRectangle(edge, new Rectangle(0, 0, 4, bounds.Height));
		}
	}

	private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
	{
		GraphicsPath path = new GraphicsPath();
		int r = Math.Max(1, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2));
		path.AddArc(bounds.X, bounds.Y, r, r, 180f, 90f);
		path.AddArc(bounds.Right - r, bounds.Y, r, r, 270f, 90f);
		path.AddArc(bounds.Right - r, bounds.Bottom - r, r, r, 0f, 90f);
		path.AddArc(bounds.X, bounds.Bottom - r, r, r, 90f, 90f);
		path.CloseFigure();
		return path;
	}
}
