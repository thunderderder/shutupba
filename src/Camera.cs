using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using AForge.Video;
using AForge.Video.DirectShow;

internal sealed class Camera : IDisposable
{
	private readonly string id;

	private readonly Action receive;

	private readonly Stopwatch clock = Stopwatch.StartNew();

	private readonly ManualResetEvent done = new ManualResetEvent(false);

	private readonly object guard = new object();

	private volatile string failure;

	private volatile bool stopped;

	private long lastFrame;

	private double due;

	private int interval = 950;

	private bool preview;

	private Sample pending;

	public Camera(string id, Action receive)
	{
		this.id = id;
		this.receive = receive;
	}

	public void Stop()
	{
		lock (guard)
		{
			stopped = true;
			SetPreview(false);
			done.Set();
		}
	}

	public void Dispose()
	{
		SetPreview(false);
		done.Dispose();
	}

	public void SetPreview(bool show)
	{
		lock (guard)
		{
			preview = show && !stopped;
			if (preview)
			{
				due = 0.0;
			}
			else if (pending != null)
			{
				pending.Dispose();
			}
		}
	}

	public Sample Take()
	{
		lock (guard)
		{
			Sample sample = pending;
			pending = null;
			if (sample != null && clock.Elapsed.TotalSeconds - sample.Time > 0.65)
			{
				sample.Dispose();
				return null;
			}
			return sample;
		}
	}

	internal void Publish(Sample sample, Bitmap source)
	{
		bool flag;
		lock (guard)
		{
			if (stopped)
			{
				return;
			}
			if (preview)
			{
				if (source.Width > 960 || source.Height > 960)
				{
					double num = 960.0 / (double)Math.Max(source.Width, source.Height);
					sample.Image = new Bitmap(source, (int)((double)source.Width * num), (int)((double)source.Height * num));
				}
				else
				{
					sample.Image = (Bitmap)source.Clone();
				}
			}
			flag = pending == null;
			if (!flag)
			{
				pending.Dispose();
			}
			pending = sample;
		}
		if (flag)
		{
			receive();
		}
	}

	public void SetRate(bool fast)
	{
		lock (guard)
		{
			interval = (fast ? 135 : 950);
			if (fast)
			{
				due = Math.Min(due, clock.Elapsed.TotalSeconds + 0.135);
			}
		}
	}

	private void Fail(string message)
	{
		failure = message;
		done.Set();
	}

	public string Run()
	{
		try
		{
			Detector detector = new Detector();
			try
			{
				if (stopped)
				{
					return null;
				}
				VideoCaptureDevice videoCaptureDevice = new VideoCaptureDevice(id);
				VideoCapabilities videoCapabilities = videoCaptureDevice.VideoCapabilities.OrderBy((VideoCapabilities v) => (double)(Math.Abs(v.FrameSize.Width - 640) + Math.Abs(v.FrameSize.Height - 480)) + (double)Math.Abs(v.AverageFrameRate - 15) * 0.1).FirstOrDefault();
				if (videoCapabilities != null)
				{
					videoCaptureDevice.VideoResolution = videoCapabilities;
				}
				videoCaptureDevice.VideoSourceError += delegate
				{
					Fail("无法读取画面，请检查相机权限和占用情况");
				};
				videoCaptureDevice.PlayingFinished += delegate
				{
					if (!stopped && failure == null)
					{
						Fail("摄像头已断开，请重新连接");
					}
				};
				videoCaptureDevice.NewFrame += delegate(object s, NewFrameEventArgs e)
				{
					if (stopped || failure != null)
					{
						return;
					}
					long elapsedMilliseconds = clock.ElapsedMilliseconds;
					Interlocked.Exchange(ref lastFrame, elapsedMilliseconds);
					double num = (double)elapsedMilliseconds / 1000.0;
					lock (guard)
					{
						if (num < due || stopped)
						{
							return;
						}
						due = num + (preview ? 0.055 : ((double)interval / 1000.0));
					}
					try
					{
						string issue;
						double gap = detector.Measure(e.Frame, out issue);
						Publish(new Sample
						{
							Time = num,
							Gap = gap,
							Width = detector.MouthWidth,
							Issue = issue,
							Lip = detector.Lip
						}, e.Frame);
					}
					catch (Exception)
					{
						Fail("分析画面失败，请重新开始或切换相机");
					}
				};
				if (stopped)
				{
					return null;
				}
				Interlocked.Exchange(ref lastFrame, clock.ElapsedMilliseconds);
				videoCaptureDevice.Start();
				try
				{
					while (!done.WaitOne(500))
					{
						if (clock.ElapsedMilliseconds - Interlocked.Read(ref lastFrame) > 10000)
						{
							Fail("相机没有画面，请检查权限或关闭占用相机的应用");
						}
					}
				}
				finally
				{
					videoCaptureDevice.SignalToStop();
					videoCaptureDevice.WaitForStop();
				}
			}
			finally
			{
				if (detector != null)
				{
					((IDisposable)detector).Dispose();
				}
			}
			return failure;
		}
		catch (DllNotFoundException)
		{
			return "缺少本地识别库，请完整解压文件夹";
		}
		catch (FileNotFoundException)
		{
			return "缺少模型或组件，请完整解压文件夹";
		}
		catch (Exception ex3)
		{
			return "启动失败，请检查相机和模型 (" + ex3.GetType().Name + ")";
		}
		finally
		{
			lock (guard)
			{
				stopped = true;
			}
		}
	}
}
