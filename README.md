# 闭嘴吧 · Android 记录版

专心工作时，你会不自觉地张着嘴吗？**闭嘴吧**用摄像头记录你安静时张嘴的时长。你可以先看一天的统计，也可以在嘴唇持续张开时收到提醒。

**完全在本机运行，不录制、不保存、不上传任何视频。** 模型随程序提供，断网也能用。摄像头画面只在内存里短暂处理，程序不保存照片或人脸关键点，也不用麦克风。

## 什么时候用

- **怀疑自己会无意识地用嘴呼吸。** 在办公、阅读或看视频时，先关掉提醒，照常做自己的事。结束后看「静默张嘴占比」和实际测了多久。
- **已经知道自己有口呼吸习惯，想慢慢改善。** 开启提醒，等提示出现时，留意自己正在用嘴还是用鼻子呼吸。记下哪些天开了提醒，再到「历史记录」里比较工作场景相近的几天。Android 版按日期统计，不自动按提醒开关分组。

摄像头可以观察唇缝，无法测量口鼻气流。**静默张嘴占比只能作为线索，无法直接判断你是否在用嘴呼吸。** 鼻塞或呼吸不舒服时，请勿勉强闭嘴。

## 多屏办公时，转头可能跟丢嘴唇

**检测需要摄像头看清嘴角和上下唇。** 手机放在主屏旁边时，你转头看副屏，前置镜头可能只拍到一侧嘴角。这时程序容易跟丢嘴唇，暂时无法判断嘴唇是否张开。

只有画面里恰好有一张脸、距离和角度合适且嘴唇清晰可见，程序才会计时。跟丢后会保留已有统计，重新识别后，连续张嘴的提醒计时从头开始。**漏掉的时间不算闭嘴，也不算张嘴。** 如果经常在几块屏幕之间转头，统计结果可能主要反映你看主屏时的习惯。比较不同日期的占比时，也要看当天实际测到了多久。

可以把手机竖放在常用屏幕之间，或靠近最常看的那块屏幕。打开预览，依次看向每块屏幕，确认唇部标记能否跟上。换位置后再校准一次。

## 选一个版本

直接下载下表中的文件即可。Windows 版请完整解压后运行，Android 版在手机上打开 APK 安装。[查看 v1.0.1 发布说明](https://github.com/thunderderder/shutupba/releases/tag/v1.0.1)

| 版本 | 适合的场景 | 下载 | 源码 |
| --- | --- | --- | --- |
| Windows 标准版 | 日常办公，想看统计或收到提醒 | [下载便携 ZIP](https://github.com/thunderderder/shutupba/releases/download/v1.0.1/Shutupba-Windows-x64.zip) | [C#](https://github.com/thunderderder/shutupba/tree/main/src) |
| Windows 记录版 | 在电脑上顺手记录嗳气 | [下载便携 ZIP](https://github.com/thunderderder/shutupba/releases/download/v1.0.1/Shutupba-Windows-Events-x64.zip) | [C#](https://github.com/thunderderder/shutupba/tree/windows-events/src) |
| Android 记录版 | 用手机后台检测，手动记录嗳气 | [下载 APK](https://github.com/thunderderder/shutupba/releases/download/v1.0.1/Shutupba-Android.apk) | [Java](https://github.com/thunderderder/shutupba/tree/android/app/src/main/java/top/thunderder/bizuiba) |

## Android 记录版怎么用

支持 Android 8.0 及以上的 arm64-v8a、armeabi-v7a 和 x86_64 设备，针对竖屏手机设计。[查看首页](首页.png)

安装包 SHA-256 为 `4a1ebde83100d36c7d08841e3553a7a0a87d5302ba8d7b38b4fdbef17e1d8346`。

1. 竖放手机，让前置镜头能看清眼睛和嘴唇。点「开始检测」后授权相机。允许通知后，在通知栏也能记录嗳气和停止检测。
2. 点「校准」，自然合唇约 4 秒。等提示后微微张嘴，点「采微张」再保持约 4 秒。切换到其他应用会取消正在进行的校准。校准失败会保留旧阈值。默认阈值为嘴宽的 2%，可在设置中手调。
3. 按需隐藏预览，或切换到其他应用。隐藏预览不会关闭相机。回到首页或在通知栏点「停止检测」可释放相机。系统省电策略和其他应用占用摄像头可能导致检测中断。不会开机自启。
4. 嗳气时点橙色按钮，未开启检测也能记录。在首页点按钮后，10 秒内可撤销刚记的最后一条。通过通知栏记的嗳气，点入记录即可删除。在「历史记录」里点日期可选其他日期。
5. 点击任一事件，查看此前 5、15 和 30 分钟各自的静默张嘴占比和实测静默时长。无静默数据时不显示百分比。例如一个 5 分钟窗口只测到 30 秒静默，分母就是这 30 秒。
6. 默认只统计。若在设置中开启振动提醒，连续张嘴 8 秒后尝试振动，相邻提醒至少间隔 120 秒。

## 怎么知道嘴唇张开了

Google 的 [MediaPipe Face Landmarker](https://developers.google.com/edge/mediapipe/solutions/vision/face_landmarker) 先用 BlazeFace 找出画面里的人脸，再用关键点模型估计脸上 478 个点的三维位置，包括嘴角和上下唇内沿。

闭嘴吧用这些点在画面中的位置来量唇缝。预览里标出的三个位置，每处都对应上下唇各一个点。

| 测量位置 | 上唇 / 下唇关键点 | 权重 |
| --- | --- | --- |
| 一侧 | 82 / 87 | 25% |
| 正中 | 13 / 14 | 50% |
| 另一侧 | 312 / 317 | 25% |

程序把两个嘴角（61、291）连成一条线，沿垂直于这条线的方向测量三处距离，减少歪头的影响。再把三个距离加权平均，除以嘴宽。这样，稍微靠近镜头，嘴唇在画面里变大了，唇缝比例也能保持相对稳定。

校准时，程序会根据你自然合唇和微张时的读数设定阈值。检测时先平滑读数，再判断是否持续张开。只要唇缝持续高于触发值，嘴张得大一点或小一点都不会中断计时。只有在短时间内反复接近合唇又明显张开时，程序才会标记为「疑似说话」，暂缓提醒。咀嚼可能被算成说话，说话时嘴唇很少合拢也可能被漏掉。

短暂张嘴也可能计入统计，即使还没达到提醒所需的持续时间。

**静默张嘴占比 = 静默时张嘴的时长 ÷ 有效静默时长。** 比如工作了 1 小时，扣掉离开镜头、校准和疑似说话等时间，剩下 40 分钟，其中张嘴 4 分钟，占比就是 10%。

## 本地数据与内存占用

正式 APK 不申请联网、麦克风或存储权限。设置和记录保存在应用自己的本地空间。数据库记录合唇、张嘴、疑似说话的时间段和嗳气时间。应用异常退出可能丢失最后约 15 秒尚未写入的检测数据。应用不提供云备份，卸载会删除记录。

隐藏预览后，嘴唇平稳时约每 900 毫秒分析一帧，有活动或开启预览时目标间隔为 150 毫秒。摄像头仍在采集，长时间使用会耗电。

**在 Android 15 模拟器中，待机时内存占用约 26.8 MiB，后台检测时约 74.6 MiB。** 用正式 APK 和模拟摄像头测试，画面中没有人脸。两个状态各采样 5 次，取进程按比例分摊共享内存后的占用量（PSS）中位数。真机持续识别人脸时的占用会有差异。

## 源码和许可

[查看 Java 源码](app/src/main/java/top/thunderder/bizuiba/) · [唇缝测量](app/src/main/java/top/thunderder/bizuiba/Lip.java) · [摄像头](app/src/main/java/top/thunderder/bizuiba/FrontCamera.java) · [统计和记录](app/src/main/java/top/thunderder/bizuiba/Diary.java)

闭嘴吧的自有源码采用 [MIT 许可证](LICENSE)。第三方库和模型沿用各自的许可。

[MediaPipe Tasks Vision](https://github.com/google-ai-edge/mediapipe) 0.10.32，随附 [Apache 2.0 许可](app/src/main/assets/MediaPipe-LICENSE.txt)。[Face Landmarker float16 v1](https://storage.googleapis.com/mediapipe-models/face_landmarker/face_landmarker/float16/1/face_landmarker.task) 的 SHA-256 为 `64184e229b263107bc2b804c6625db1341ff2bb731874b0bcc2fe6544e0bc9ff`。

## 构建和测试

用 Android Studio 打开本目录。使用 Gradle 9.3.1、Android Gradle Plugin 9.1.0、Android SDK 35、Build Tools 36.0.0 和 Android Studio 自带 JBR。JDK 需支持 Java 17。

```powershell
.\gradlew.bat assembleDebug testDebugUnitTest lintDebug
.\gradlew.bat assembleRelease
```

调试安装包在 app/build/outputs/apk/debug 下。Release 需另行签名，升级已安装的版本必须使用相同密钥。密钥不在工程中。

设备测试使用独立内存数据库，不写入用户历史。通过 Gradle 的 -PportraitDir 参数指定只含 portrait.jpg 的测试目录，可额外在测试 APK 中执行一次单人脸推理。该图片不进入正式包。测试请使用独立模拟器。

```powershell
.\gradlew.bat "-PportraitDir=C:/path/to/sample" installDebug installDebugAndroidTest
adb shell am instrument -w top.thunderder.bizuiba.test/top.thunderder.bizuiba.PortraitCheck
```

## 致谢

感谢 Google 的 [MediaPipe 团队](https://github.com/google-ai-edge/mediapipe) 提供 Face Landmarker 和配套模型。借助这些工具，闭嘴吧可以直接在你的设备上定位嘴唇，整个过程无需把摄像头画面发到云端。
