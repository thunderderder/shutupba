using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AForge.Video.DirectShow;

internal sealed class App : Surface
{
	private const string DefaultHint = "微张没反应就调低触发值，闭嘴误报就调高。";

	private readonly ComboBox devices;

	private readonly NumericUpDown threshold;

	private readonly NumericUpDown hold;

	private readonly NumericUpDown cool;

	private readonly Label status;

	private readonly Label detail;

	private readonly Label reading;

	private readonly Label hint;

	private readonly Panel fill;

	private readonly Panel marker;

	private readonly CheckBox sound;

	private readonly CheckBox reminders;

	private readonly Daily daily;
	private readonly EventDiary events;
	private readonly Button logEvent;
	private EventHistory eventHistory;
	private DateTime loggedUntil;

	private readonly Label today;

	private readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer
	{
		Interval = 1000
	};

	private readonly ToolStripMenuItem trayMode;

	private History history;

	private int ticks;

	private readonly Button toggle;

	private readonly Button calibrate;

	private readonly Button cancel;

	private readonly Button refresh;

	private readonly NotifyIcon tray;

	private readonly ToolStripMenuItem pause;

	private readonly Preview video;

	private readonly Button showVideo;

	private readonly Panel videoPanel;

	private bool expanded;

	private readonly string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QingXi", "preferences.txt");

	private Camera camera;

	private Reminder gate;

	private Calibration tune;

	private Notice notice;

	private int alerts;

	private readonly bool previewOnly;

	private bool stopping;

	private bool quitting;

	private bool changed;

	private bool slowStop;

	public App(bool preview = false, string testClosePath = null)
	{
		App app = this;
		previewOnly = preview;
		daily = new Daily(preview ? null : Path.Combine(Path.GetDirectoryName(settings), "daily.csv"));
		events = new EventDiary(preview ? null : Path.Combine(Path.GetDirectoryName(settings), "events.csv"));
		daily.Observed += events.Observe;
		Text = "闭嘴吧  ·  张嘴提醒";
		base.FormBorderStyle = FormBorderStyle.FixedSingle;
		base.MaximizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(D(444), D(546));
		base.Icon = Surface.Symbol();
		PictureBox icon = Put(this, new PictureBox
		{
			SizeMode = PictureBoxSizeMode.Zoom,
			Image = base.Icon.ToBitmap()
		}, 22, 20, 34, 34);
		Caption(this, "闭嘴吧", 64, 17, 95, 39, 24, Surface.Ink, true);
		Caption(this, "本机处理  ·  不留画面", 159, 22, 148, 30, 13, Surface.Muted).TextAlign = ContentAlignment.MiddleRight;
		showVideo = Btn(this, "隐藏预览", 322, 19, 100, 35, false, delegate
		{
			Expand(!expanded);
		});
		videoPanel = Put(this, new Panel(), 444, 0, 472, 546);
		Caption(videoPanel, "实时画面", 0, 16, 235, 42, 18, Surface.Ink, true);
		CheckBox mirror = Put(videoPanel, new CheckBox
		{
			Text = "镜像画面",
			Checked = true,
			ForeColor = Surface.Muted
		}, 380, 19, 92, 35);
		video = Put(videoPanel, new Preview(this), 0, 72, 472, 460);
		mirror.CheckedChanged += delegate
		{
			app.video.Mirror = mirror.Checked;
		};
		Design.RoundControl(video,D(18));
		Expand(true);
		Panel panel = Put(this, new Panel
		{
			BackColor = Design.Pine
		}, 22, 72, 400, 132);
		Design.RoundControl(panel,D(20));
		status = Caption(panel, "镜头未开启", 16, 12, 264, 37, 22, Design.Lime, true);
		reading = Caption(panel, "—", 276, 13, 106, 36, 22, Design.Lime, true);
		reading.TextAlign = ContentAlignment.MiddleRight;
		detail = Caption(panel, "坐在镜头前，点「开始检测」观察唇缝变化", 17, 49, 370, 26, 14, Color.White);
		Panel panel2 = Put(panel, new Panel
		{
			BackColor = Color.White
		}, 18, 86, 364, 8);
		fill = Put(panel2, new Panel
		{
			BackColor = Design.Lime
		}, 0, 0, 0, 8);
		marker = Put(panel, new Panel
		{
			BackColor = Design.Coral
		}, 80, 82, 2, 16);
		Caption(panel, "唇缝占嘴宽的比例     橙色竖线为触发值", 17, 100, 375, 24, 12, Surface.Mint);
		Caption(this, "摄像头", 23, 219, 76, 30, 14, Surface.Ink, true);
		devices = Put(this, new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			FlatStyle = FlatStyle.Flat,
			DisplayMember = "Name",
			BackColor = Color.White,
			Font = Face(15)
		}, 97, 219, 254, 31);
		refresh = Btn(this, "刷新", 358, 217, 64, 31, false, RefreshList);
		Panel panel3 = Put(this, new Panel
		{
			BackColor = Color.White
		}, 22, 263, 400, 154);
		Design.RoundControl(panel3,D(17));
		threshold = Number(panel3, "触发值 (%)", 16, 0.8m, 12m, 2.5m, 0.1m);
		hold = Number(panel3, "持续 (秒)", 151, 4m, 60m, 8m, 1m);
		cool = Number(panel3, "提醒间隔 (秒)", 278, 15m, 900m, 120m, 15m);
		calibrate = Btn(panel3, "校准微张", 15, 82, 105, 32, false, Calibrate);
		cancel = Btn(panel3, "取消", 127, 82, 60, 32, false, delegate
		{
			FinishTune("微张没反应就调低触发值，闭嘴误报就调高。");
		});
		cancel.Visible = false;
		reminders = Put(panel3, new CheckBox
		{
			Text = "开启提醒",
			ForeColor = Surface.Green,
			Font = Face(14, true)
		}, 130, 82, 93, 32);
		sound = Put(panel3, new CheckBox
		{
			Text = "提示音",
			Checked = true,
			ForeColor = Surface.Muted
		}, 223, 82, 79, 32);
		Btn(panel3, "试提醒", 304, 82, 81, 32, false, delegate
		{
			Pop(true);
		});
		hint = Caption(panel3, "微张没反应就调低触发值，闭嘴误报就调高。", 15, 119, 373, 26, 13, Surface.Muted);
		toggle = Btn(this, "开始检测", 22, 433, 140, 47, true, Toggle);
		logEvent = Btn(this, "＋  记录嗳气", 170, 433, 143, 47, true, RecordEvent);
		logEvent.BackColor = Design.Coral;
		logEvent.ForeColor = Surface.Ink;
		Btn(this, "收起到托盘", 321, 433, 101, 47, false, ToTray);
		today = Caption(this, "", 23, 487, 290, 54, 13, Surface.Ink);
		Btn(this, "统计对比", 314, 494, 108, 38, false, ShowHistory);
		Btn(this, "嗳气记录", 217, 494, 90, 38, false, ShowEvents);
		today.Width = D(192);
		ContextMenuStrip menu = new ContextMenuStrip();
		menu.Items.Add("记录嗳气", null, delegate { RecordEvent(); });
		menu.Items.Add("嗳气记录", null, delegate { ShowEvents(); });
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add("打开闭嘴吧", null, delegate
		{
			Restore();
		});
		menu.Items.Add("每日统计", null, delegate
		{
			ShowHistory();
		});
		trayMode = (ToolStripMenuItem)menu.Items.Add("开启提醒", null, delegate
		{
			reminders.Checked = !reminders.Checked;
		});
		pause = (ToolStripMenuItem)menu.Items.Add("停止检测", null, delegate
		{
			if (camera != null)
			{
				Stop();
			}
			else
			{
				Restore();
			}
		});
		menu.Items.Add(new ToolStripSeparator());
		ClosePreference closePreference = null;
		if (!preview || testClosePath != null)
		{
			string closePath = preview ? testClosePath : Path.Combine(Path.GetDirectoryName(settings), "close-action.txt");
			closePreference = new ClosePreference(closePath, menu);
		}
		menu.Items.Add("退出", null, delegate
		{
			// An explicit tray exit must always work, even if the X hides the window.
			quitting = true;
			Close();
		});
		tray = new NotifyIcon
		{
			Icon = base.Icon,
			ContextMenuStrip = menu,
			Text = "闭嘴吧 · 待机"
		};
		tray.MouseClick += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				Restore();
			}
		};
		if (!preview)
		{
			LoadPrefs();
		}
		trayMode.Checked = reminders.Checked;
		sound.Enabled = reminders.Checked;
		reminders.CheckedChanged += delegate
		{
			trayMode.Checked = reminders.Checked;
			sound.Enabled = reminders.Checked;
			if (notice != null)
			{
				notice.Close();
			}
			gate = new Reminder();
			daily.Break();
			daily.Save();
			changed = true;
			SavePrefs();
			RefreshToday();
			if (camera != null && tune == null)
			{
				detail.Text = (reminders.Checked ? "已开启提醒，重新开始计时" : "只统计，不弹窗、不响铃");
			}
		};
		tick.Tick += delegate
		{
			if (++ticks % 30 == 0)
			{
				daily.Save();
			}
			RefreshToday();
		};
		RefreshToday();
		DrawGauge(0.0);
		NumericUpDown[] array = new NumericUpDown[3] { threshold, hold, cool };
		foreach (NumericUpDown numericUpDown in array)
		{
			numericUpDown.ValueChanged += delegate
			{
				changed = true;
				DrawGauge(0.0);
				if (gate != null)
				{
					gate.Reset();
				}
				daily.Break();
				if (tune == null)
				{
					hint.Text = "微张没反应就调低触发值，闭嘴误报就调高。";
				}
			};
		}
		sound.CheckedChanged += delegate
		{
			changed = true;
		};
		UpdateControls();
		base.Shown += delegate
		{
			if (preview)
			{
				app.devices.Items.Add("USB Camera");
				app.devices.SelectedIndex = 0;
				app.UpdateControls();
			}
			else
			{
				app.tray.Visible = true;
				app.RefreshList();
				app.tick.Start();
			}
		};
		base.Resize += delegate
		{
			if (base.WindowState == FormWindowState.Minimized)
			{
				ToTray();
			}
		};
		base.VisibleChanged += delegate
		{
			SyncVideo();
		};
		base.FormClosing += delegate(object s, FormClosingEventArgs e)
		{
			if (e.CloseReason == CloseReason.UserClosing && !quitting && closePreference != null)
			{
				CloseAction choice = closePreference.Resolve(this, camera != null && !stopping);
				if (choice != CloseAction.Exit)
				{
					e.Cancel = true;
					if (choice == CloseAction.Tray) ToTray();
					return;
				}
			}
			if (camera != null)
			{
				e.Cancel = true;
				if (slowStop)
				{
					ConfirmExit();
				}
				else
				{
					quitting = true;
					Stop();
				}
			}
		};
		base.FormClosed += delegate
		{
			if(eventHistory!=null)eventHistory.Close();
			app.tick.Dispose();
			app.daily.Save();
			app.SavePrefs();
			if (app.history != null)
			{
				app.history.Close();
			}
			if (app.notice != null)
			{
				app.notice.Close();
			}
			app.tray.Visible = false;
			app.tray.Dispose();
			menu.Dispose();
			icon.Image.Dispose();
		};
	}

	private void RefreshToday()
	{
		DateTime dateTime = DateTime.Today;
		Totals totals = daily.Sum(dateTime, dateTime);
		today.ForeColor = ((daily.Warning == null) ? Surface.Ink : Surface.Amber);
		today.Text = daily.Warning ?? ("今日静默张嘴 " + totals.QuietPercent + Environment.NewLine + "嗳气 " + events.Today + " 次    有效 " + Totals.Duration(totals.Valid));
		if(DateTime.Now >= loggedUntil)logEvent.Text = "＋  记录嗳气";
	}

	private void RecordEvent()
	{
		try {
			DateTime now=DateTime.Now;
			events.Record(now);
			loggedUntil=now.AddSeconds(2);
			logEvent.Text="已记 "+now.ToString("HH:mm:ss");
			if(eventHistory!=null)eventHistory.Reload();
			RefreshToday();
		} catch(Exception) {
			MessageBox.Show("记录未保存，请检查本机记录文件和写入权限。","闭嘴吧");
		}
	}

	private void ShowEvents()
	{
		if(eventHistory==null){
			eventHistory=new EventHistory(events);
			eventHistory.FormClosed+=delegate {eventHistory=null;};
			eventHistory.Show();
		}
		eventHistory.WindowState=FormWindowState.Normal;
		eventHistory.Activate();
	}

	private void ShowHistory()
	{
		daily.Save();
		if (history == null)
		{
			history = new History(daily);
			history.FormClosed += delegate
			{
				history = null;
			};
			history.Show();
		}
		history.WindowState = FormWindowState.Normal;
		history.Activate();
	}

	private void Expand(bool show)
	{
		Rectangle workingArea = Screen.FromControl(this).WorkingArea;
		int num = Math.Min(D(472), Math.Max(D(336), workingArea.Width - D(480)));
		expanded = show;
		videoPanel.Visible = show;
		videoPanel.Width = num;
		videoPanel.Controls.OfType<CheckBox>().First().Left = num - D(92);
		video.Width = num;
		video.Height = (int)Math.Round((double)num * 460.0 / 472.0);
		showVideo.Text = (show ? "隐藏预览" : "显示预览");
		base.ClientSize = new Size(D(444) + (show ? (num + D(22)) : 0), D(546));
		if (base.Visible)
		{
			base.Left = Math.Max(workingArea.Left, Math.Min(base.Left, workingArea.Right - base.Width));
		}
		SyncVideo();
	}

	private void SyncVideo()
	{
		bool flag = expanded && base.Visible && !stopping && camera != null;
		if (camera != null)
		{
			camera.SetPreview(flag);
		}
		video.Clear(flag ? "等待摄像头画面…" : "开始检测后显示实时画面");
	}

	private void Receive(Camera session)
	{
		if (camera != session || stopping)
		{
			return;
		}
		Sample sample = session.Take();
		if (sample == null)
		{
			gate.Reset();
			daily.Break();
			return;
		}
		if (sample.Lip == null)
		{
			sample.Gap = double.NaN;
			if (sample.Issue == null)
			{
				sample.Issue = "未定位到嘴唇";
			}
		}
		bool flag = tune != null;
		OnSample(sample.Time, sample.Gap, sample.Width, sample.Issue);
		if (!flag)
		{
			sample.Gap = gate.Gap;
		}
		if (!expanded || !base.Visible || sample.Image == null)
		{
			sample.Dispose();
			return;
		}
		bool flag2 = tune == null && gate.Fast && !gate.Moving && sample.Lip != null;
		string label = status.Text;
		string line = detail.Text;
		if (sample.Lip == null)
		{
			label = sample.Issue;
		}
		else if (tune == null)
		{
			label = (gate.Moving ? "嘴形反复变化" : ((flag2 || sample.Gap >= (double)threshold.Value) ? "嘴唇张开" : "低于触发值"));
			if (flag2 && reminders.Checked)
			{
				line = ((gate.Seconds >= (double)hold.Value) ? "正在确认张嘴状态" : ("保持稳定，约 " + Math.Ceiling((double)hold.Value - gate.Seconds) + " 秒后提醒"));
			}
		}
		video.Display(sample, label, line, (flag2 && reminders.Checked) ? Math.Min(1.0, gate.Seconds / (double)hold.Value) : 0.0, flag2 || sample.Gap >= (double)threshold.Value);
	}

	private NumericUpDown Number(Control parent, string title, int x, decimal min, decimal max, decimal value, decimal step)
	{
		Caption(parent, title, x, 9, 112, 25, 14, Surface.Ink, true);
		return Put(parent, new NumericUpDown
		{
			Minimum = min,
			Maximum = max,
			Value = value,
			Increment = step,
			DecimalPlaces = ((step < 1m) ? 1 : 0),
			Font = Face(17),
			ForeColor = Surface.Green,
			BorderStyle = BorderStyle.FixedSingle
		}, x, 39, 104, 32);
	}

	private void LoadPrefs()
	{
		try
		{
			int[] array = File.ReadAllLines(settings).Select(int.Parse).ToArray();
			if (array.Length == 4 || array.Length == 5)
			{
				threshold.Value = (decimal)array[0] / 10m;
				hold.Value = array[1];
				cool.Value = array[2];
				sound.Checked = array[3] != 0;
				reminders.Checked = array.Length == 5 && array[4] != 0;
			}
		}
		catch (Exception)
		{
		}
	}

	private void SavePrefs()
	{
		if (previewOnly || !changed)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(settings));
			File.WriteAllLines(settings, new string[5]
			{
				((int)(threshold.Value * 10m)).ToString(),
				hold.Value.ToString(),
				cool.Value.ToString(),
				sound.Checked ? "1" : "0",
				reminders.Checked ? "1" : "0"
			});
			changed = false;
		}
		catch (Exception)
		{
			hint.Text = "设置仅本次有效，无法写入本地偏好。";
		}
	}

	private void ToTray()
	{
		if (tune != null)
		{
			FinishTune("已取消校准，仍使用原来的触发值。");
		}
		if (!previewOnly)
		{
			tray.Visible = true;
		}
		Hide();
	}

	private void Restore()
	{
		Show();
		base.WindowState = FormWindowState.Normal;
		Activate();
	}

	private void RefreshList()
	{
		devices.Items.Clear();
		try
		{
			foreach (FilterInfo item in new FilterInfoCollection(FilterCategory.VideoInputDevice))
			{
				devices.Items.Add(item);
			}
		}
		catch (Exception)
		{
		}
		if (devices.Items.Count > 0)
		{
			devices.SelectedIndex = 0;
		}
		status.Text = ((devices.Items.Count > 0) ? "镜头未开启" : "未找到摄像头");
		detail.Text = ((devices.Items.Count > 0) ? "坐在镜头前，点「开始检测」观察唇缝变化" : "请连接摄像头，检查系统相机权限后刷新");
		UpdateControls();
	}

	private void UpdateControls()
	{
		bool flag = camera != null;
		bool flag2 = tune != null;
		ComboBox comboBox = devices;
		bool enabled = (refresh.Enabled = !flag);
		comboBox.Enabled = enabled;
		toggle.Enabled = !stopping && (flag || devices.SelectedIndex >= 0);
		toggle.Text = (stopping ? "正在释放摄像头…" : (flag ? "停止检测" : "开始检测"));
		calibrate.Enabled = flag && !stopping && (!flag2 || tune.Phase == 2);
		calibrate.Text = ((!flag2) ? "校准微张" : ((tune.Phase == 2) ? "采集微张" : "采集中…"));
		cancel.Visible = flag2;
		reminders.Visible = !flag2;
		NumericUpDown numericUpDown = threshold;
		NumericUpDown numericUpDown2 = hold;
		bool flag4 = (cool.Enabled = !flag2);
		bool enabled2 = (numericUpDown2.Enabled = flag4);
		numericUpDown.Enabled = enabled2;
		pause.Text = (flag ? "停止检测" : "打开面板");
		pause.Enabled = !stopping;
	}

	private async void Toggle()
	{
		if (camera != null)
		{
			Stop();
			return;
		}
		FilterInfo active = devices.SelectedItem as FilterInfo;
		if (active == null)
		{
			return;
		}
		gate = new Reminder();
		alerts = 0;
		status.Text = "正在启动";
		detail.Text = "正在加载本地模型和摄像头…";
		hint.Text = "对比期间尽量保持相同坐姿和触发值。";
		Camera session = null;
		session = new Camera(active.MonikerString, delegate
		{
			BeginInvoke((Action)delegate
			{
				Receive(session);
			});
		});
		camera = session;
		UpdateControls();
		SyncVideo();
		tray.Text = "闭嘴吧 · 正在启动";
		string error = await Task.Run(() => session.Run());
		session.Dispose();
		camera = null;
		stopping = (slowStop = false);
		tune = null;
		daily.Break();
		daily.Save();
		RefreshToday();
		UpdateControls();
		SyncVideo();
		DrawGauge(0.0);
		reading.Text = "—";
		status.Text = ((error == null) ? "已停止" : "检测已中断");
		detail.Text = error ?? ("摄像头已释放，本次提醒 " + alerts + " 次");
		hint.Text = "微张没反应就调低触发值，闭嘴误报就调高。";
		tray.Text = "闭嘴吧 · 已停止";
		if (quitting)
		{
			Close();
		}
		else if (error != null && !base.Visible)
		{
			Restore();
		}
	}

	private void ConfirmExit()
	{
		quitting = false;
		if (MessageBox.Show("相机驱动迟迟没有响应。要立即退出闭嘴吧以释放相机吗？", "闭嘴吧", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.Yes && camera != null)
		{
			tray.Visible = false;
			Environment.Exit(0);
		}
	}

	private async void Stop()
	{
		if (camera == null || stopping)
		{
			return;
		}
		Camera ending = camera;
		stopping = true;
		camera.Stop();
		tune = null;
		UpdateControls();
		SyncVideo();
		daily.Break();
		daily.Save();
		RefreshToday();
		if (notice != null)
		{
			notice.Close();
		}
		SavePrefs();
		await Task.Delay(6500);
		if (camera == ending && !base.IsDisposed)
		{
			slowStop = true;
			status.Text = "相机响应超时";
			detail.Text = "可点击关闭窗口退出闭嘴吧";
			if (!base.Visible)
			{
				Restore();
			}
			if (quitting)
			{
				ConfirmExit();
			}
		}
	}

	private void Calibrate()
	{
		daily.Break();
		tray.Text = "闭嘴吧 · 正在校准";
		if (tune == null)
		{
			tune = new Calibration();
		}
		tune.Begin();
		gate.Reset();
		camera.SetRate(true);
		status.Text = "校准中";
		hint.Text = ((tune.Phase == 1) ? "先自然合上嘴唇，不用用力。" : "保持轻微张嘴，不要说话。");
		UpdateControls();
	}

	private void FinishTune(string message)
	{
		tune = null;
		gate = new Reminder();
		camera.SetRate(false);
		status.Text = "检测中";
		detail.Text = message;
		tray.Text = "闭嘴吧 · 检测中";
		hint.Text = message;
		UpdateControls();
		SavePrefs();
	}

	private void DrawGauge(double value)
	{
		fill.Width = D((int)Math.Min(364.0, value * 364.0 / 15.0));
		marker.Left = D(18 + (int)(threshold.Value * 364m / 15m));
	}

	private void OnSample(double t, double gap, double width, string issue)
	{
		bool flag = !double.IsNaN(gap);
		bool flag2 = false;
		if (tune == null)
		{
			flag2 = gate.Sample(t, gap, width, (double)threshold.Value, (int)hold.Value, (int)cool.Value);
			gap = gate.Gap;
		}
		DrawGauge(flag ? gap : 0.0);
		reading.Text = (flag ? (gap.ToString("F1") + "%") : "—");
		if (tune != null)
		{
			string message = tune.Sample(t, gap);
			status.Text = "校准中";
			detail.Text = message;
			if (tune.Phase == 0)
			{
				if (tune.Threshold > 0.0)
				{
					threshold.Value = (decimal)tune.Threshold;
				}
				FinishTune(message);
			}
			else if (tune.Phase == 2 && !calibrate.Enabled)
			{
				hint.Text = message;
				camera.SetRate(false);
				UpdateControls();
			}
			return;
		}
		bool flag3 = reminders.Checked;
		bool flag4 = flag && gap >= (double)threshold.Value;
		camera.SetRate(gate.Fast || flag4);
		if (flag2 && flag3)
		{
			alerts++;
			Pop(false);
		}
		daily.Record(DateTime.Now, t, flag, flag4, !gate.Moving, flag3, flag2);
		if (flag2)
		{
			RefreshToday();
		}
		if (!flag)
		{
			status.Text = issue;
			detail.Text = "未定位到嘴唇，不计入有效时长";
		}
		else if (!flag3)
		{
			status.Text = (gate.Moving ? "嘴形反复变化" : (flag4 ? "嘴唇张开" : "检测中"));
			detail.Text = "只统计模式，不弹窗、不响铃";
		}
		else if (gate.Remaining > 0)
		{
			status.Text = "提醒间隔中";
			detail.Text = gate.Remaining + " 秒后恢复提醒，本次已提醒 " + alerts + " 次";
		}
		else if (gate.Moving)
		{
			status.Text = "嘴形反复变化";
			detail.Text = "检测到反复开合或收拢，暂缓提醒";
		}
		else if (gate.Fast)
		{
			status.Text = "嘴唇张开";
			detail.Text = "已持续 " + gate.Seconds.ToString("F1") + " 秒，稳定满 " + hold.Value + " 秒后提醒";
		}
		else
		{
			status.Text = "检测中";
			detail.Text = "未达到提醒条件，本次已提醒 " + alerts + " 次";
		}
		if (tray.Text != "闭嘴吧 · " + status.Text)
		{
			tray.Text = "闭嘴吧 · " + status.Text;
		}
	}

	private void Pop(bool test)
	{
		if (notice != null)
		{
			notice.Close();
		}
		notice = new Notice(test);
		notice.FormClosed += delegate
		{
			notice = null;
		};
		notice.Show();
		if (sound.Checked)
		{
			SystemSounds.Asterisk.Play();
		}
	}

	[DllImport("user32.dll")]
	public static extern bool SetProcessDPIAware();

	[STAThread]
	private static void Main()
	{
		SetProcessDPIAware();
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		bool createdNew;
		using (new Mutex(true, "Local\\QingXi_Reminder_2026", out createdNew))
		{
			if (createdNew)
			{
				Application.Run(new App());
			}
			else
			{
				MessageBox.Show("闭嘴吧已打开。请点击任务栏右下角的托盘图标。", "闭嘴吧");
			}
		}
	}
}
