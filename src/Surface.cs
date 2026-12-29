using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal class Surface : Form
{
	public static readonly Color Ink = Color.FromArgb(20, 47, 43);

	public static readonly Color Muted = Color.FromArgb(85, 111, 109);

	public static readonly Color Green = Color.FromArgb(25, 99, 76);

	public static readonly Color Mint = Color.FromArgb(231, 241, 223);

	public static readonly Color Paper = Color.FromArgb(246, 246, 239);

	public static readonly Color Amber = Color.FromArgb(160, 78, 27);

	private readonly float scale;

	public Surface()
	{
		base.AutoScaleMode = AutoScaleMode.None;
		using (Graphics graphics = CreateGraphics())
		{
			scale = graphics.DpiX / 96f;
		}
		Font = Face(14);
		ForeColor = Ink;
		BackColor = Paper;
		DoubleBuffered = true;
	}

	public int D(int px)
	{
		return (int)Math.Round((float)px * scale);
	}

	public Font Face(int size, bool bold = false)
	{
		return new Font("Microsoft YaHei UI", (float)size * scale, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
	}

	protected T Put<T>(Control parent, T item, int x, int y, int w, int h) where T : Control
	{
		item.SetBounds(D(x), D(y), D(w), D(h));
		parent.Controls.Add(item);
		return item;
	}

	protected Label Caption(Control parent, string text, int x, int y, int w, int h, int size, Color color, bool bold = false)
	{
		return Put(parent, new Label
		{
			Text = text,
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleLeft,
			Font = Face(size, bold),
			ForeColor = color,
			BackColor = Color.Transparent
		}, x, y, w, h);
	}

	protected Button Btn(Control parent, string text, int x, int y, int w, int h, bool primary, Action click)
	{
		Button button = Put(parent, new Button
		{
			Text = text,
			FlatStyle = FlatStyle.Flat,
			BackColor = (primary ? Design.Pine : Mint),
			ForeColor = (primary ? Design.Lime : Green),
			Cursor = Cursors.Hand,
			Font = Face(14, true)
		}, x, y, w, h);
		button.FlatAppearance.BorderSize = 0;
		Design.RoundControl(button,D(primary?14:10));
		if(primary)button.Font=Face(17,true);
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	[DllImport("user32.dll")]
	private static extern bool DestroyIcon(IntPtr icon);

	public static Icon Symbol()
	{
		using (Bitmap bitmap = new Bitmap(64, 64))
		{
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				Design.DrawFace(graphics,32,32,.49f,false);
                IntPtr handle = bitmap.GetHicon();
                try {
                    using (Icon icon=Icon.FromHandle(handle)) return (Icon)icon.Clone();
                } finally { DestroyIcon(handle); }
            }
        }
    }
}