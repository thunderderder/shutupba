using System;
using System.Collections.Generic;

internal sealed class Calibration
{
	private readonly List<double> data = new List<double>();

	private double closedTop;

	private double start = -1.0;

	private double previous = -1.0;

	public int Phase { get; private set; }

	public double Threshold { get; private set; }

	public void Begin()
	{
		Phase = ((Phase != 2) ? 1 : 3);
		Clear();
	}

	public void Clear()
	{
		start = -1.0;
		data.Clear();
	}

	public string Sample(double time, double gap)
	{
		if (Phase == 2)
		{
			return "请微微张嘴，再点「采集微张」";
		}
		if (time - previous > 0.65 || double.IsNaN(gap))
		{
			Clear();
		}
		previous = time;
		if (double.IsNaN(gap))
		{
			return "请正对镜头，等待重新采集";
		}
		if (start < 0.0)
		{
			start = time;
		}
		double num = time - start;
		if (num >= 1.0)
		{
			data.Add(gap);
		}
		if (num < 4.0 || data.Count < 10)
		{
			return ((Phase == 1) ? "自然合唇，保持放松" : "保持你想被提醒的微张程度") + "   " + Math.Max(1, (int)Math.Ceiling(4.0 - num)) + " 秒";
		}
		data.Sort();
		double num2 = data[data.Count / 10];
		double num3 = data[data.Count * 9 / 10];
		if (num3 - num2 > 3.0 || (Phase == 1 && num3 > 7.0))
		{
			Phase = 0;
			return "唇缝变化较大，请保持不动再校准";
		}
		if (Phase == 1)
		{
			closedTop = num3;
			Phase = 2;
			return "请微微张嘴，再点「采集微张」";
		}
		Phase = 0;
		if (num2 - closedTop < 0.8)
		{
			return "两种状态太接近，请靠近镜头后重试";
		}
		Threshold = Math.Round(Math.Max(0.8, Math.Min(12.0, (closedTop + num2) / 2.0)), 1);
		return "校准完成，触发值已调为 " + Threshold.ToString("F1") + "%";
	}
}
