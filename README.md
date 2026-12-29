# 闭嘴吧 · Windows 记录版

[Windows 标准版](https://github.com/thunderderder/qingxi/tree/main) · [Windows 记录版](https://github.com/thunderderder/qingxi/tree/windows-events) · [Android 记录版](https://github.com/thunderderder/qingxi/tree/android)

用普通电脑摄像头观察嘴唇是否持续张开，支持个人校准、托盘运行、可选提醒和每日统计。画面由本机处理，无需账号或网络。本分支还可以随时手动记录嗳气并查看之前的静默张嘴占比。

[下载本版 ZIP](https://github.com/thunderderder/qingxi/archive/refs/heads/windows-events.zip) · [详细说明](闭嘴吧/使用说明.txt)

解压整个 ZIP，在「闭嘴吧」目录中双击「闭嘴吧.exe」。请保留旁边的 DLL 和模型。适用于 Windows 10 / 11 x64，使用系统 .NET Framework 4.8。

![闭嘴吧主界面](首页.png)

## 使用

选择摄像头，点「开始检测」。在日常坐姿下点「校准微张」，按提示自然合唇和微张各约 4 秒。首次使用默认仅统计，勾选「开启提醒」才会弹窗。隐藏预览和收起到托盘后仍会采集，停止或退出会释放相机。

## 记录嗳气

点橙色「记录嗳气」或右键托盘选择同名菜单。即使没有打开摄像头，也能留下时间。点击「嗳气记录」查看时间和之前 5、15、30 分钟各自的静默张嘴占比与实测静默时长，选中误点的记录可以删除。

只在内存中保留本次运行近 30 分钟的静默时间段。每次点击时，将时间和三个区间的累计时长写入本机 %LOCALAPPDATA%\QingXi\events.csv。重启后历史事件仍保留，新事件的统计只覆盖本次运行。没有静默数据的时段不显示百分比。

## 检测范围

MediaPipe Face Landmarker 提供嘴角和内唇关键点。程序沿垂直于嘴角连线的方向测量三对内唇点（82/87、13/14、312/317）的间距，按 1∶2∶1 加权并除以嘴宽。静默张嘴占比根据有效时间计算，扣除嘴形反复变化的疑似说话时段。摄像头不能直接测量气流、血氧或吞气量。鼻塞时请勿勉强闭嘴。

设置与每日统计沿用 %LOCALAPPDATA%\QingXi 目录，以便读取旧版记录。两个 Windows 版本互斥运行。个人记录、摄像头画面和本机设置不随代码分发。

## 构建

源代码在 src 目录。基于原 Windows 可执行文件用 ILSpy 还原的 C# 代码，重做了界面，保留了原模型、检测和统计逻辑。变量名、注释和项目配置无法完整还原。运行 `.\build.ps1` 可用系统 .NET Framework 的 C# 编译器重新生成 x64 程序。也可以用安装了 .NET Framework 4.8 开发包的 Visual Studio 打开 src/闭嘴吧.csproj。

[MediaPipe Tasks](https://github.com/google-ai-edge/mediapipe) 0.10.32 和 [AForge.NET](https://github.com/andrewkirillov/AForge.NET) 2.2.5 的随附许可及模型来源见程序目录。
