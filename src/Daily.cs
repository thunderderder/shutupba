using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

internal sealed class Daily
{
	private const string Legacy = "date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts";

	private const string Header = "date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts,measured_ms,quiet_ms,quiet_open_ms,quiet_episodes";

	private Totals activeEpisode;

	private readonly string path;

	private readonly SortedDictionary<DateTime, Totals[]> days = new SortedDictionary<DateTime, Totals[]>();

	private bool dirty;

	private bool unsafeFile;

	private long last = -1L;

	private bool wasOpen;

	private bool wasStill;

	private bool wasOn;

	private DateTime lastWall;
	internal event Action<DateTime,long,bool,bool> Observed;

	public IEnumerable<DateTime> Dates
	{
		get
		{
			return days.Keys.Reverse();
		}
	}

	public string Warning { get; private set; }

	public Daily(string file)
	{
		path = file;
		if (file == null)
		{
			return;
		}
		try
		{
			string[] array = File.ReadAllLines(file);
			if (array.Length == 0 || (array[0] != "date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts,measured_ms,quiet_ms,quiet_open_ms,quiet_episodes" && array[0] != "date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts"))
			{
				throw new FormatException();
			}
			bool flag = array[0] == "date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts";
			foreach (string item in array.Skip(1))
			{
				string[] array2 = item.Split(',');
				DateTime date = DateTime.ParseExact(array2[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
				long[] array3 = (from s in array2.Skip(1)
					select long.Parse(s, CultureInfo.InvariantCulture)).ToArray();
				if (array3.Length != (flag ? 6 : 10) || array3.Any((long v) => v < 0) || array3[0] > 1 || array3[3] > array3[2] || array3[2] > array3[1] || array3[5] != ((array3[0] == 1) ? array3[4] : 0))
				{
					throw new FormatException();
				}
				Totals totals = new Totals
				{
					Valid = array3[1],
					Open = array3[2],
					Still = array3[3],
					Hits = array3[4],
					Alerts = array3[5]
				};
				if (!flag)
				{
					if (array3[6] > array3[1] || array3[7] > array3[6] || array3[8] > array3[7] || array3[8] > array3[3] || array3[9] > array3[8])
					{
						throw new FormatException();
					}
					totals.Measured = array3[6];
					totals.Quiet = array3[7];
					totals.QuietOpen = array3[8];
					totals.Episodes = array3[9];
				}
				Bucket(date, array3[0] == 1).Add(totals);
			}
		}
		catch (FileNotFoundException)
		{
		}
		catch (DirectoryNotFoundException)
		{
		}
		catch (Exception)
		{
			days.Clear();
			unsafeFile = true;
			Warning = "历史读取失败，本次暂未保存，将重试";
		}
	}

	private Totals Bucket(DateTime date, bool on)
	{
		Totals[] value;
		if (!days.TryGetValue(date.Date, out value))
		{
			value = (days[date.Date] = new Totals[2]
			{
				new Totals(),
				new Totals()
			});
		}
		return value[on ? 1 : 0];
	}

	public Totals Sum(DateTime start, DateTime end, bool? on = null)
	{
		Totals totals = new Totals();
		foreach (KeyValuePair<DateTime, Totals[]> day in days)
		{
			if (day.Key >= start.Date && day.Key <= end.Date)
			{
				if (on != true)
				{
					totals.Add(day.Value[0]);
				}
				if (on != false)
				{
					totals.Add(day.Value[1]);
				}
			}
		}
		return totals;
	}

	public void Break()
	{
		last = -1L;
		activeEpisode = null;
	}

	private void AddSpan(DateTime start, long ms, bool on, bool open, bool still)
	{
		if(Observed!=null)Observed(start,ms,open,still);
		while (ms > 0)
		{
			long num = Math.Min(ms, (long)Math.Ceiling((start.Date.AddDays(1.0) - start).TotalMilliseconds));
			Totals totals = Bucket(start, on);
			totals.Valid += num;
			totals.Measured += num;
			if (still)
			{
				totals.Quiet += num;
			}
			if (open)
			{
				totals.Open += num;
			}
			if (open && still)
			{
				totals.Still += num;
				totals.QuietOpen += num;
				if (activeEpisode != totals)
				{
					totals.Episodes++;
				}
				activeEpisode = totals;
			}
			else
			{
				activeEpisode = null;
			}
			dirty = true;
			ms -= num;
			start = start.Date.AddDays(1.0);
		}
	}

	public void Record(DateTime now, double time, bool valid, bool open, bool still, bool on, bool hit)
	{
		if (!valid)
		{
			Break();
			return;
		}
		long num = (long)Math.Round(time * 1000.0);
		long num2 = num - last;
		if (last >= 0 && wasOn == on && num2 > 0 && num2 <= 1800 && Math.Abs((now - lastWall).TotalMilliseconds - (double)num2) < 1250.0)
		{
			DateTime start = now.AddMilliseconds(-num2);
			AddSpan(start, num2 / 2, on, wasOpen, wasStill);
			AddSpan(start.AddMilliseconds(num2 / 2), num2 - num2 / 2, on, open, still);
		}
		else
		{
			activeEpisode = null;
		}
		last = num;
		lastWall = now;
		wasOpen = open;
		wasStill = still;
		wasOn = on;
		if (hit)
		{
			Totals totals = Bucket(now, on);
			totals.Hits++;
			if (on)
			{
				totals.Alerts++;
			}
			dirty = true;
			Save();
		}
	}

	public void Save()
	{
		if (path == null)
		{
			return;
		}
		if (unsafeFile)
		{
			Daily daily = new Daily(path);
			if (daily.unsafeFile)
			{
				return;
			}
			foreach (KeyValuePair<DateTime, Totals[]> day in daily.days)
			{
				Bucket(day.Key, false).Add(day.Value[0]);
				Bucket(day.Key, true).Add(day.Value[1]);
			}
			unsafeFile = false;
			Warning = null;
		}
		if (!dirty)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			List<string> list = new List<string>();
			list.Add("date,reminders_enabled,valid_ms,open_ms,steady_open_ms,eligible,alerts,measured_ms,quiet_ms,quiet_open_ms,quiet_episodes");
			List<string> list2 = list;
			foreach (KeyValuePair<DateTime, Totals[]> day2 in days)
			{
				for (int i = 0; i < 2; i++)
				{
					Totals totals = day2.Value[i];
					if (totals.Valid != 0 || totals.Hits != 0)
					{
						list2.Add(string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}", day2.Key, i, totals.Valid, totals.Open, totals.Still, totals.Hits, totals.Alerts, totals.Measured, totals.Quiet, totals.QuietOpen, totals.Episodes));
					}
				}
			}
			string sourceFileName = path + ".tmp";
			File.WriteAllLines(sourceFileName, list2);
			if (File.Exists(path))
			{
				File.Replace(sourceFileName, path, null);
			}
			else
			{
				File.Move(sourceFileName, path);
			}
			dirty = false;
			Warning = null;
		}
		catch (Exception)
		{
			Warning = "统计保存失败，将自动重试";
		}
	}
}
