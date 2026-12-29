using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

internal sealed class History : Surface
{
	private readonly Daily daily;

	private readonly ComboBox dates;

	private readonly Label[] cards = new Label[4];

	private readonly Label[,] values = new Label[2, 7];

	private readonly Label comparison;

	private readonly Label note;

	private readonly Label breakdown;

	private readonly Label extra;

	private readonly Timer tick = new Timer
	{
		Interval = 1000
	};

	private DateTime listed;

	public History(Daily log)
	{
		daily = log;
		Text = "闭嘴吧  ·  每日统计";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedSingle;
		base.MaximizeBox = false;
		base.ClientSize = new Size(D(746), D(530));
		base.Icon = Surface.Symbol();
		Caption(this, "每日统计", 22, 14, 230, 42, 22, Surface.Ink, true);
		dates = Put(this, new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			FlatStyle = FlatStyle.Flat,
			Font = Face(15),
			BackColor = Color.White
		}, 531, 21, 192, 33);
		Panel panel = Put(this, new Panel
		{
			BackColor = Surface.Mint
		}, 22, 70, 702, 96);
		Design.RoundControl(panel,D(18));
		string[] array = new string[4] { "静默张嘴占比", "原始张嘴占比", "有效检测时长", "实际提醒" };
		for (int i = 0; i < 4; i++)
		{
			Caption(panel, array[i], 16 + 174 * i, 11, 150, 26, 14, (i == 0) ? Surface.Green : Surface.Muted, i == 0);
			cards[i] = Caption(panel, "—", 15 + 174 * i, 38, 158, 44, (i == 0) ? 28 : 21, (i == 0) ? Surface.Green : Surface.Ink, true);
		}
		breakdown = Caption(this, "", 23, 174, 700, 25, 14, Surface.Ink);
		extra = Caption(this, "", 23, 202, 700, 25, 14, Surface.Muted);
		Caption(this, "提醒开关对比", 22, 241, 240, 33, 16, Surface.Ink, true);
		Panel panel2 = Put(this, new Panel
		{
			BackColor = Color.White
		}, 22, 281, 702, 121);
		Design.RoundControl(panel2,D(18));
		string[] array2 = new string[7] { "模式", "静默时长", "静默张嘴时长", "静默张嘴占比", "原始张嘴占比", "达标", "提醒" };
		int[] array3 = new int[8] { 12, 100, 211, 337, 457, 581, 645, 702 };
		for (int j = 0; j < 7; j++)
		{
			int w = array3[j + 1] - array3[j] - 3;
			Caption(panel2, array2[j], array3[j], 3, w, 32, 13, Surface.Muted);
			for (int k = 0; k < 2; k++)
			{
				values[k, j] = Caption(panel2, "", array3[j], 38 + k * 39, w, 34, 14, (j == 3) ? Surface.Green : Surface.Ink, j == 3);
			}
		}
		comparison = Caption(this, "", 23, 410, 700, 31, 14, Surface.Green, true);
		Caption(this, "静默张嘴占比 = 静默张嘴时长 ÷ 静默时长。两者都排除疑似说话时段，原始占比保留这些时段。", 23, 444, 700, 24, 13, Surface.Muted);
		Caption(this, "根据嘴形变化估计说话时段，不采集声音。无法定位嘴唇时不计时。", 23, 468, 700, 24, 13, Surface.Muted);
		note = Caption(this, "", 23, 492, 700, 25, 13, Surface.Muted);
		dates.SelectedIndexChanged += delegate
		{
			UpdateReport();
		};
		tick.Tick += delegate
		{
			UpdateReport();
		};
		UpdateReport();
		base.Shown += delegate
		{
			tick.Start();
		};
		base.FormClosed += delegate
		{
			tick.Dispose();
		};
	}

	public void UpdateReport()
	{
		DateTime today = DateTime.Today;
		if (listed != today)
		{
			listed = today;
			dates.Items.Clear();
			dates.Items.AddRange(new object[5] { "今天", "昨天", "近 7 天", "近 30 天", "全部记录" });
			foreach (DateTime item in daily.Dates.Where((DateTime x) => x < today.AddDays(-1.0)))
			{
				dates.Items.Add(item.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
			}
			dates.SelectedIndex = 0;
		}
		DateTime start = today;
		DateTime end = today;
		int selectedIndex = dates.SelectedIndex;
		if (selectedIndex < 0)
		{
			return;
		}
		if (selectedIndex == 1)
		{
			start = (end = today.AddDays(-1.0));
		}
		if (selectedIndex == 2)
		{
			start = today.AddDays(-6.0);
		}
		if (selectedIndex == 3)
		{
			start = today.AddDays(-29.0);
		}
		if (selectedIndex == 4)
		{
			start = DateTime.MinValue;
		}
		if (selectedIndex >= 5)
		{
			start = (end = DateTime.ParseExact((string)dates.SelectedItem, "yyyy-MM-dd", CultureInfo.InvariantCulture));
		}
		Totals totals = daily.Sum(start, end);
		Totals totals2 = daily.Sum(start, end, false);
		Totals totals3 = daily.Sum(start, end, true);
		cards[0].Text = totals.QuietPercent;
		cards[1].Text = totals.Percent;
		cards[2].Text = Totals.Duration(totals.Valid);
		cards[3].Text = totals.Alerts + " 次";
		breakdown.Text = "静默时长  " + ((totals.Measured > 0) ? Totals.Duration(totals.Quiet) : "—") + "      静默张嘴  " + ((totals.Measured > 0) ? Totals.Duration(totals.QuietOpen) : "—") + "      疑似说话  " + ((totals.Measured > 0) ? Totals.Duration(totals.Measured - totals.Quiet) : "—");
		extra.Text = "平均每次静默张嘴  " + totals.Average + "      每有效小时提醒  " + totals.Hourly + "      原始张嘴时长  " + Totals.Duration(totals.Open);
		for (int num = 0; num < 2; num++)
		{
			Totals totals4 = ((num == 0) ? totals2 : totals3);
			string[] array = new string[7]
			{
				(num == 0) ? "只统计" : "开提醒",
				(totals4.Measured > 0) ? Totals.Duration(totals4.Quiet) : "—",
				(totals4.Measured > 0) ? Totals.Duration(totals4.QuietOpen) : "—",
				totals4.QuietPercent,
				totals4.Percent,
				totals4.Hits.ToString(),
				totals4.Alerts.ToString()
			};
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				values[num, num2].Text = array[num2];
			}
		}
		double num3 = totals3.QuietRate - totals2.QuietRate;
		comparison.Text = (double.IsNaN(num3) ? "两种模式都有静默时长后，这里会比较静默张嘴占比。" : ((Math.Abs(num3) < 0.05) ? "两种模式下的静默张嘴占比接近。" : ("与只统计时相比，开启提醒期间的静默张嘴占比" + ((num3 < 0.0) ? "低 " : "高 ") + Math.Abs(num3).ToString("F1") + " 个百分点。")));
		note.Text = daily.Warning ?? ((totals.Valid > totals.Measured) ? "此范围含旧版数据。静默和疑似说话指标仅统计更新后的时段，原始占比包含旧记录。" : "建议比较期间保持触发值、持续时间和提醒间隔一致。");
		note.ForeColor = ((daily.Warning == null) ? Surface.Muted : Surface.Amber);
	}
}
