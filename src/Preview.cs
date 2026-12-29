using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal sealed class Preview : Control
{
	private readonly Font title;

	private readonly Font small;

	private readonly Timer stale = new Timer
	{
		Interval = 1400
	};

	private Sample sample;

	private string state;

	private string message;

	private string idle = "开始检测后显示实时画面";

	private double progress;

	private bool mirror = true;

	private bool opened;

	public bool Mirror
	{
		set
		{
			mirror = value;
			Invalidate();
		}
	}

	public bool HasImage
	{
		get
		{
			return sample != null;
		}
	}

	public Preview(Surface parent)
	{
		DoubleBuffered = true;
		base.ResizeRedraw = true;
		BackColor = Surface.Paper;
		title = parent.Face(16, true);
		small = parent.Face(13);
		Timer timer = stale;
		EventHandler value = delegate
		{
			Clear("等待新画面…");
		};
		timer.Tick += value;
	}

	public void Clear(string text)
	{
		stale.Stop();
		if (sample != null)
		{
			sample.Dispose();
		}
		sample = null;
		idle = text;
		Invalidate();
	}

	public void Display(Sample next, string label, string line, double fraction, bool open)
	{
		if (sample != null && sample.Lip != null && next.Lip != null)
		{
			next.Lip = Stabilize(sample.Lip, next.Lip, next.Time - sample.Time);
		}
		if (sample != null)
		{
			sample.Dispose();
		}
		sample = next;
		state = label;
		message = line;
		progress = fraction;
		opened = open;
		stale.Stop();
		stale.Start();
		Invalidate();
	}

	internal static PointF[] Stabilize(PointF[] prior, PointF[] current, double dt)
	{
		if (dt <= 0.0 || dt > 0.3 || current.Length != prior.Length)
		{
			return current;
		}
		float num = Math.Abs(current[10].X - current[0].X);
		if ((double)num < 0.015)
		{
			return current;
		}
		float num2 = current.Average((PointF p) => p.X) - prior.Average((PointF p) => p.X);
		float num3 = current.Average((PointF p) => p.Y) - prior.Average((PointF p) => p.Y);
		if ((double)(num2 * num2 + num3 * num3) > (double)(num * num) * 0.012)
		{
			return current;
		}
		float num4 = (float)(1.0 - Math.Exp((0.0 - dt) / 0.07));
		PointF[] array = new PointF[current.Length];
		for (int num5 = 0; num5 < current.Length; num5++)
		{
			float num6 = current[num5].X - prior[num5].X - num2;
			float num7 = current[num5].Y - prior[num5].Y - num3;
			float num8 = (float)Math.Sqrt(num6 * num6 + num7 * num7) / num;
			float val = (float)(1.0 - Math.Exp((0.0 - dt) / 0.23));
			val = Math.Max(val, Math.Min(1f, (num8 - 0.018f) * 16f));
			array[num5] = new PointF(prior[num5].X + num4 * num2 + val * num6, prior[num5].Y + num4 * num3 + val * num7);
		}
		return array;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			stale.Dispose();
			title.Dispose();
			small.Dispose();
			if (sample != null)
			{
				sample.Dispose();
			}
		}
		base.Dispose(disposing);
	}

	private static void TextAt(Graphics g, string text, Font font, Color color, RectangleF box, bool center = false)
	{
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = (center ? StringAlignment.Center : StringAlignment.Near);
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		stringFormat.FormatFlags = StringFormatFlags.NoWrap;
		using (StringFormat format = stringFormat)
		{
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.DrawString(text, font, brush, box, format);
			}
		}
	}

	private void DrawView(Graphics g, RectangleF dst, RectangleF src, Color color, bool zoom)
	{
		Bitmap image = sample.Image;
		GraphicsState gstate = g.Save();
		g.SetClip(dst);
		if (mirror)
		{
			g.TranslateTransform(dst.Left + dst.Right, 0f);
			g.ScaleTransform(-1f, 1f);
		}
		g.DrawImage(image, dst, src, GraphicsUnit.Pixel);
		if (sample.Lip != null)
		{
			PointF[] array = Array.ConvertAll(sample.Lip, (PointF pt) => new PointF(dst.Left + (pt.X * (float)image.Width - src.Left) * dst.Width / src.Width, dst.Top + (pt.Y * (float)image.Height - src.Top) * dst.Height / src.Height));
			float num = (float)base.Width / 472f;
			using (Pen pen = new Pen(Color.FromArgb(155, 0, 29, 30), num * (float)(zoom ? 4 : 3)))
			{
				using (Pen pen2 = new Pen(color, num * (zoom ? 2f : 1.5f)))
				{
					LineJoin lineJoin = (pen2.LineJoin = LineJoin.Round);
					pen.LineJoin = lineJoin;
					g.DrawPolygon(pen, array);
					g.DrawPolygon(pen2, array);
				}
			}
			if (zoom)
			{
				float num2 = num * 2.6f;
				int[] array2 = new int[6] { 4, 5, 6, 14, 15, 16 };
				foreach (int num4 in array2)
				{
					g.FillEllipse(Brushes.White, array[num4].X - num2, array[num4].Y - num2, 2f * num2, 2f * num2);
				}
			}
		}
		g.Restore(gstate);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
		float num = (float)base.Width / 472f;
		float num2 = base.Width;
		float num3 = 354f * num;
		using (SolidBrush brush = new SolidBrush(Design.Pine))
		{
			graphics.FillRectangle(brush, 0f, 0f, num2, num3);
		}
		graphics.FillRectangle(Brushes.White, 0f, 366f * num, num2, (float)base.Height - 366f * num);
		if (sample == null)
		{
			GraphicsState saved=graphics.Save();
            graphics.SetClip(new RectangleF(0,0,num2,num3));
            Design.DrawFace(graphics,num2/2,149*num,1.35f*num,true);
            graphics.Restore(saved);
            TextAt(graphics,idle,title,Surface.Mint,new RectangleF(0,276*num,num2,36*num),true);
			TextAt(graphics, "唇部放大", title, Surface.Ink, new RectangleF(16f * num, 378f * num, num2 - 32f * num, 28f * num));
			TextAt(graphics, "识别到单人正脸后，这里会显示唇缝细节。", small, Surface.Muted, new RectangleF(16f * num, 409f * num, num2 - 32f * num, 28f * num));
			return;
		}
		Bitmap image = sample.Image;
		float num4 = Math.Min(num2 / (float)image.Width, num3 / (float)image.Height);
		float num5 = (float)image.Width * num4;
		float num6 = (float)image.Height * num4;
		Color color = ((sample.Lip == null) ? Color.White : (opened ? Color.FromArgb(255, 198, 100) : Color.FromArgb(96, 255, 215)));
		DrawView(graphics, new RectangleF((num2 - num5) / 2f, (num3 - num6) / 2f, num5, num6), new RectangleF(0f, 0f, image.Width, image.Height), color, false);
		using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(205, 12, 34, 34)))
		{
			float num7 = Math.Min(num2 - 146f * num, graphics.MeasureString(state, title).Width + 40f * num);
			graphics.FillRectangle(brush2, 12f * num, 12f * num, num7, 32f * num);
			using (SolidBrush brush3 = new SolidBrush(color))
			{
				graphics.FillEllipse(brush3, 24f * num, 24f * num, 8f * num, 8f * num);
			}
			TextAt(graphics, state, title, Color.White, new RectangleF(39f * num, 12f * num, num7 - 30f * num, 32f * num));
			if (sample.Lip != null)
			{
				graphics.FillRectangle(brush2, num2 - 128f * num, 12f * num, 116f * num, 32f * num);
				TextAt(graphics, "唇缝 " + sample.Gap.ToString("F1") + "%", title, color, new RectangleF(num2 - 128f * num, 12f * num, 116f * num, 32f * num), true);
			}
			graphics.FillRectangle(brush2, 0f, num3 - 40f * num, num2, 40f * num);
			TextAt(graphics, message, small, Color.White, new RectangleF(14f * num, num3 - 40f * num, num2 - 28f * num, 37f * num));
			using (SolidBrush brush4 = new SolidBrush(color))
			{
				graphics.FillRectangle(brush4, 0f, num3 - 4f * num, num2 * (float)progress, 4f * num);
			}
		}
		if (sample.Lip != null)
		{
			PointF[] lip = sample.Lip;
			float num8 = (lip.Max((PointF p) => p.X) + lip.Min((PointF p) => p.X)) * (float)image.Width / 2f;
			float num9 = (lip.Max((PointF p) => p.Y) + lip.Min((PointF p) => p.Y)) * (float)image.Height / 2f;
			float val = Math.Max(1f, (lip.Max((PointF p) => p.X) - lip.Min((PointF p) => p.X)) * (float)image.Width * 1.85f);
			val = Math.Max(val, (lip.Max((PointF p) => p.Y) - lip.Min((PointF p) => p.Y)) * (float)image.Height * 2.7f);
			float num10 = val * 76f / 156f;
			DrawView(graphics, new RectangleF(10f * num, 375f * num, 156f * num, 76f * num), new RectangleF(num8 - val / 2f, num9 - num10 / 2f, val, num10), color, true);
			TextAt(graphics, "唇部放大", title, Surface.Ink, new RectangleF(182f * num, 380f * num, num2 - 186f * num, 28f * num));
			TextAt(graphics, "白点标出测量唇缝的三个位置", small, Surface.Muted, new RectangleF(182f * num, 411f * num, num2 - 186f * num, 26f * num));
		}
		else
		{
			TextAt(graphics, "等待唇部定位", title, Surface.Muted, new RectangleF(0f, 366f * num, num2, (float)base.Height - 366f * num), true);
		}
	}
}
