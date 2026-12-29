internal sealed class Totals
{
	public long Valid;

	public long Open;

	public long Still;

	public long Hits;

	public long Alerts;

	public long Measured;

	public long Quiet;

	public long QuietOpen;

	public long Episodes;

	public double QuietRate
	{
		get
		{
			if (Quiet != 0)
			{
				return 100.0 * (double)QuietOpen / (double)Quiet;
			}
			return double.NaN;
		}
	}

	public string Average
	{
		get
		{
			if (Episodes != 0)
			{
				return ((double)QuietOpen / 1000.0 / (double)Episodes).ToString("F1") + "秒";
			}
			return "—";
		}
	}

	public string Hourly
	{
		get
		{
			if (Valid != 0)
			{
				return ((double)Alerts * 3600000.0 / (double)Valid).ToString("F1") + "次";
			}
			return "—";
		}
	}

	public double Rate
	{
		get
		{
			if (Valid != 0)
			{
				return 100.0 * (double)Open / (double)Valid;
			}
			return double.NaN;
		}
	}

	public string Percent
	{
		get
		{
			if (Valid != 0)
			{
				return Rate.ToString("F1") + "%";
			}
			return "—";
		}
	}

	public string QuietPercent
	{
		get
		{
			if (Quiet != 0)
			{
				return QuietRate.ToString("F1") + "%";
			}
			return "—";
		}
	}

	public static string Duration(long ms)
	{
		if (ms == 0)
		{
			return "0秒";
		}
		if (ms < 1000)
		{
			return "<1秒";
		}
		long num = ms / 1000;
		if (num < 3600)
		{
			if (num < 60)
			{
				return num + "秒";
			}
			return num / 60 + "分" + num % 60 + "秒";
		}
		return num / 3600 + "时" + num % 3600 / 60 + "分";
	}

	public void Add(Totals t)
	{
		Valid += t.Valid;
		Open += t.Open;
		Still += t.Still;
		Hits += t.Hits;
		Alerts += t.Alerts;
		Measured += t.Measured;
		Quiet += t.Quiet;
		QuietOpen += t.QuietOpen;
		Episodes += t.Episodes;
	}
}
