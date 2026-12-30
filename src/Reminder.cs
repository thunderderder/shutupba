using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class Reminder
{
	private struct SamplePoint
	{
		public double Time;

		public double Gap;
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

	// Only a return to near closure counts as closing. Fluctuations in
	// the open range or changes in mouth width alone are not speech.
	private void DetectRepeatedClosures(double threshold)
	{
		double closedLimit = Math.Min(2.5, threshold * 0.8);
		double openLimit = Math.Max(threshold + 1.0, closedLimit + 3.0);
		int side = 0, transitions = 0;
		double lastSwitch = -1.0;
		foreach (SamplePoint point in recent)
		{
			int next = point.Gap <= closedLimit ? -1 : (point.Gap >= openLimit ? 1 : 0);
			if (next == 0 || next == side) continue;
			if (side != 0)
			{
				transitions++;
				lastSwitch = point.Time;
			}
			side = next;
		}
		// Do not extend the pause just because old movements are still in the window.
		if (transitions >= 4) quietAfter = lastSwitch + 0.65;
	}

	public bool Sample(double time, double gap, double threshold, int hold, int cooldown)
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
			Gap = gap
		});
		double[] array = (from x in recent
			where time - x.Time <= 0.42
			select x.Gap into x
			orderby x
			select x).ToArray();
		Gap = ((array.Length < 3) ? array.Average() : array.Skip(1).Take(array.Length - 2).Average());
		DetectRepeatedClosures(threshold);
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
