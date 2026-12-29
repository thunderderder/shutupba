using System.Drawing;
using System.Windows.Forms;

internal sealed class Notice : Surface
{
	private readonly Timer timer = new Timer
	{
		Interval = 6500
	};

	protected override bool ShowWithoutActivation
	{
		get
		{
			return true;
		}
	}

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217856;
			return createParams;
		}
	}

	public Notice(bool test)
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		base.StartPosition = FormStartPosition.Manual;
		base.ClientSize = new Size(D(340), D(108));
		Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
		base.Location = new Point(workingArea.Right - base.Width - D(18), workingArea.Bottom - base.Height - D(18));
		BackColor = Surface.Ink;
		Caption(this, test ? "闭嘴吧   /   提醒预览" : "闭嘴吧   /   持续张嘴", 20, 11, 290, 26, 13, Surface.Mint, true);
		Caption(this, "留意一下现在的呼吸", 20, 35, 310, 34, 21, Color.White, true);
		Caption(this, "放松下巴，鼻塞时不用勉强闭嘴。", 20, 70, 310, 25, 14, Surface.Mint);
		Cursor = Cursors.Hand;
		foreach (Control control in base.Controls)
		{
			control.Click += delegate
			{
				Close();
			};
		}
		base.Click += delegate
		{
			Close();
		};
		timer.Tick += delegate
		{
			Close();
		};
		base.FormClosed += delegate
		{
			timer.Dispose();
		};
		base.Shown += delegate
		{
			timer.Start();
		};
	}
}
