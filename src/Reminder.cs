using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class Reminder
{
	private struct SamplePoint
	{
		public double Time;

		public double Gap;

		public double Width;
	}

	private readonly Queue<SamplePoint> recent = new Queue<SamplePoint>();

	private double first = -1.0;

	private double previous = -1.0;

	private double quietAfter;

	private double nextAlert;

	private double below = -1.0;

	public double Gap { get; private set; }

	public bool Moving
	{
		get
		{
			if (previous >= 0.0)
			{
				return previous < quietAfter;
			}
			return false;
		}
	}

	public bool Fast
	{
		get
		{
			if (!(first >= 0.0))
			{
				return Moving;
			}
			return true;
		}
	}

	public double Seconds
	{
		get
		{
			if (!(first < 0.0))
			{
				return previous - first;
			}
			return 0.0;
		}
	}

	public int Remaining
	{
		get
		{
			if (!(previous < 0.0))
			{
				return (int)Math.Max(0.0, Math.Ceiling(nextAlert - previous));
			}
			return 0;
		}
	}

	public void Reset()
	{
		first = (previous = (below = -1.0));
		quietAfter = 0.0;
		recent.Clear();
		Gap = double.NaN;
	}

	private static bool Swings(double[] values, double amplitude, int required)
	{
		double[] array = values.OrderBy((double v) => v).ToArray();
		int num = Math.Max(1, values.Length / 8);
		if (array[array.Length - 1 - num] - array[num] < amplitude)
		{
			return false;
		}
		double num2 = values[0];
		double num3 = num2;
		int num4 = 0;
		int num5 = 0;
		foreach (double num7 in values)
		{
			num2 = Math.Max(num2, num7);
			num3 = Math.Min(num3, num7);
			if (num4 <= 0 && num7 - num3 >= amplitude)
			{
				num4 = 1;
				num2 = num7;
				num5++;
			}
			else if (num4 >= 0 && num2 - num7 >= amplitude)
			{
				num4 = -1;
				num3 = num7;
				num5++;
			}
		}
		return num5 >= required;
	}

	private bool RepeatedMotion(double time)
	{
		IGrouping<int, SamplePoint>[] array = (from x in recent
			group x by (int)((time - x.Time) / 0.135)).ToArray();
		if (array.Length < 5 || time - recent.Peek().Time < 0.58)
		{
			return false;
		}
		double[] array2 = array.Select((IGrouping<int, SamplePoint> b) => b.Average((SamplePoint p) => p.Gap)).ToArray();
		if (!Swings(array2, Math.Max(3.5, array2.Average() * 0.23), 3))
		{
			return Swings(array.Select((IGrouping<int, SamplePoint> b) => b.Average((SamplePoint p) => p.Width)).ToArray(), 7.0, 4);
		}
		return true;
	}

	public bool Sample(double time, double gap, double width, double threshold, int hold, int cooldown)
	{
		if (double.IsNaN(gap) || time < previous || time - previous > (Fast ? 0.65 : 1.8))
		{
			Reset();
		}
		if (double.IsNaN(gap))
		{
			return false;
		}
		previous = time;
		while (recent.Count > 0 && time - recent.Peek().Time > 1.5)
		{
			recent.Dequeue();
		}
		recent.Enqueue(new SamplePoint
		{
			Time = time,
			Gap = gap,
			Width = width
		});
		double[] array = (from x in recent
			where time - x.Time <= 0.42
			select x.Gap into x
			orderby x
			select x).ToArray();
		Gap = ((array.Length < 3) ? array.Average() : array.Skip(1).Take(array.Length - 2).Average());
		if (RepeatedMotion(time))
		{
			quietAfter = time + 0.65;
		}
		if (time < nextAlert)
		{
			first = (below = -1.0);
			return false;
		}
		if (Moving)
		{
			first = (below = -1.0);
			return false;
		}
		double num = ((first < 0.0) ? threshold : (threshold - Math.Min(0.2, threshold * 0.1)));
		if (Gap < num)
		{
			if (below < 0.0)
			{
				below = time;
			}
			if (time - below >= 0.28 || Gap < threshold * 0.45)
			{
				first = -1.0;
			}
			return false;
		}
		below = -1.0;
		if (first < 0.0)
		{
			first = time;
		}
		if (Seconds < (double)hold || recent.Count < 4 || gap < num)
		{
			return false;
		}
		nextAlert = time + (double)cooldown;
		first = -1.0;
		return true;
	}
}
