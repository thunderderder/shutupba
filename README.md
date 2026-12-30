# 闭嘴吧 · Windows 标准版

专心工作时，你会不自觉地张着嘴吗？**闭嘴吧**用摄像头记录你安静时张嘴的时长。你可以先看一天的统计，也可以在嘴唇持续张开时收到提醒。

**完全在本机运行，不录制、不保存、不上传任何视频。** 模型随程序提供，断网也能用。摄像头画面只在内存里短暂处理，程序不保存照片或人脸关键点，也不用麦克风。

## 什么时候用

- **怀疑自己会无意识地用嘴呼吸。** 在办公、阅读或看视频时，先关掉提醒，照常做自己的事。结束后点「统计对比」，查看静默张嘴占比和静默时长。首页的「有效」时长还包括疑似说话的时间。
- **已经知道自己有口呼吸习惯，想慢慢改善。** 开启提醒，等提示出现时，留意自己正在用嘴还是用鼻子呼吸。点「统计对比」，比较「只统计」和「开提醒」两种模式下的静默张嘴占比。

摄像头可以观察唇缝，无法测量口鼻气流。**静默张嘴占比只能作为线索，无法直接判断你是否在用嘴呼吸。** 鼻塞或呼吸不舒服时，请勿勉强闭嘴。

## 多屏办公时，转头可能跟丢嘴唇

**检测需要摄像头看清嘴角和上下唇。** 摄像头装在主屏上方时，你转头看副屏，镜头可能只看得到一侧嘴角。这时程序容易跟丢嘴唇，暂时无法判断嘴唇是否张开。

只有画面里恰好有一张脸、距离和角度合适且嘴唇清晰可见，程序才会计时。跟丢后会保留已有统计，重新识别后，连续张嘴的提醒计时从头开始。**漏掉的时间不算闭嘴，也不算张嘴。** 如果经常在几块屏幕之间转头，统计结果可能主要反映你看主屏时的习惯。比较不同日期的占比时，也要看当天实际测到了多久。

可以把摄像头放在常用屏幕之间，或靠近最常看的那块屏幕。打开预览，依次看向每块屏幕，确认唇部标记能否跟上。换位置后再校准一次。

## 选一个版本

直接下载下表中的文件即可。Windows 版请完整解压后运行，Android 版在手机上打开 APK 安装。[查看 v1.0.0 发布说明](https://github.com/thunderderder/shutupba/releases/tag/v1.0.0)

| 版本 | 适合的场景 | 下载 | 源码 |
| --- | --- | --- | --- |
| Windows 标准版 | 日常办公，想看统计或收到提醒 | [下载便携 ZIP](https://github.com/thunderderder/shutupba/releases/download/v1.0.0/Shutupba-Windows-x64.zip) | [C#](https://github.com/thunderderder/shutupba/tree/main/src) |
| Windows 记录版 | 在电脑上顺手记录嗳气 | [下载便携 ZIP](https://github.com/thunderderder/shutupba/releases/download/v1.0.0/Shutupba-Windows-Events-x64.zip) | [C#](https://github.com/thunderderder/shutupba/tree/windows-events/src) |
| Android 记录版 | 用手机后台检测，手动记录嗳气 | [下载 APK](https://github.com/thunderderder/shutupba/releases/download/v1.0.0/Shutupba-Android.apk) | [Java](https://github.com/thunderderder/shutupba/tree/android/app/src/main/java/top/thunderder/bizuiba) |

## Windows 标准版怎么用

Windows 10 / 11 x64，需 .NET Framework 4.8。解压整个 ZIP，打开「闭嘴吧」文件夹，双击「闭嘴吧.exe」。请保留同目录的模型和 DLL。[查看详细说明](闭嘴吧/使用说明.txt)

![闭嘴吧主界面](首页.png)

1. 选择摄像头，点「开始检测」。只有这时程序才会打开摄像头。
2. 保持平时的坐姿，点「校准微张」。自然合唇约 4 秒，等提示后微微张嘴，点「采集微张」再保持约 4 秒。校准完成前收起到托盘会取消本次校准。
3. 默认只统计。勾选「开启提醒」后，默认持续张嘴 8 秒才会弹窗，两次至少间隔 120 秒。可以单独关闭提示音。
4. 隐藏预览或收起到托盘后，摄像头仍在工作。点「停止检测」或退出程序才会关闭摄像头。
5. 点主窗口右上角 **×**，选择「最小化到托盘」或「退出程序」。勾选「下次不再询问」并点「确定」即可记住选择。右键托盘图标，在「关闭主窗口时」里选择「每次询问」可以恢复提示。托盘菜单的「退出」会直接退出。

## 怎么知道嘴唇张开了

Google 的 [MediaPipe Face Landmarker](https://developers.google.com/edge/mediapipe/solutions/vision/face_landmarker) 先用 BlazeFace 找出画面里的人脸，再用关键点模型估计脸上 478 个点的三维位置，包括嘴角和上下唇内沿。

闭嘴吧用这些点在画面中的位置来量唇缝。预览里标出的三个位置，每处都对应上下唇各一个点。

| 测量位置 | 上唇 / 下唇关键点 | 权重 |
| --- | --- | --- |
| 一侧 | 82 / 87 | 25% |
| 正中 | 13 / 14 | 50% |
| 另一侧 | 312 / 317 | 25% |

程序把两个嘴角（61、291）连成一条线，沿垂直于这条线的方向测量三处距离，减少歪头的影响。再把三个距离加权平均，除以嘴宽。这样，稍微靠近镜头，嘴唇在画面里变大了，唇缝比例也能保持相对稳定。

校准时，程序会根据你自然合唇和微张时的读数设定阈值。检测时先平滑读数，再判断是否持续张开。程序根据嘴唇是否反复开合来估计说话时间。咀嚼可能被算成说话，轻声说话又可能被漏掉。

短暂张嘴也可能计入统计，即使还没达到提醒所需的持续时间。

**静默张嘴占比 = 静默时张嘴的时长 ÷ 有效静默时长。** 比如工作了 1 小时，扣掉离开镜头、校准和疑似说话等时间，剩下 40 分钟，其中张嘴 4 分钟，占比就是 10%。

## 内存占用与本地数据

Windows 版在本机 CPU 上分析画面。隐藏预览后，嘴唇平稳时约每秒分析一帧，有明显活动时会提高分析频率。程序会复用图像缓冲区，处理完就释放画面，不在内存里累积整段录像。

**本次测试中，待机时占用约 41.2 MiB，连续分析时约 94.5 MiB。** [测试程序](tests/MemoryCheck.cs)在 Windows x64 上加载应用界面，对同一张 820 × 1024 的单人人像连续分析 300 次。这里统计的是进程工作集，连续分析取中位数。测试未开启真实摄像头或实时预览，实际占用会随设备和分辨率变化。

设置与每日汇总保存在本机 `%LOCALAPPDATA%\QingXi` 目录，兼容旧版记录。两个 Windows 版本不能同时运行。

## 源码和许可

[查看 C# 源码](src/) · [唇缝测量](src/Detector.cs) · [提醒判断](src/Reminder.cs) · [每日统计](src/Daily.cs)

Windows 版用 ILSpy 从原程序还原 C# 代码，再重新设计界面。原有变量名、注释和项目配置未必能完整恢复。在项目根目录运行 `.\build.ps1`，或用安装了 .NET Framework 4.8 开发包的 Visual Studio 打开 [闭嘴吧.csproj](src/闭嘴吧.csproj)。

闭嘴吧的自有源码采用 [MIT 许可证](LICENSE)。第三方库和模型沿用各自的许可，包括 [MediaPipe Tasks 0.10.32](闭嘴吧/MediaPipe-LICENSE.txt)、[AForge.NET 2.2.5](闭嘴吧/AForge-LGPL.txt) 和 [Face Landmarker 模型](https://storage.googleapis.com/mediapipe-models/face_landmarker/face_landmarker/float16/1/face_landmarker.task)。

## 致谢

感谢 Google 的 [MediaPipe 团队](https://github.com/google-ai-edge/mediapipe) 提供 Face Landmarker 和配套模型。借助这些工具，闭嘴吧可以直接在你的设备上定位嘴唇，整个过程无需把摄像头画面发到云端。
