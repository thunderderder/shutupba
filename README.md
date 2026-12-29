# 闭嘴吧 · Android

[Windows 标准版](https://github.com/thunderderder/qingxi/tree/main) · [Windows 记录版](https://github.com/thunderderder/qingxi/tree/windows-events) · [Android 记录版](https://github.com/thunderderder/qingxi/tree/android)

**[下载签名 APK](https://github.com/thunderderder/qingxi/raw/refs/heads/android/downloads/Bizuiba-1.0.apk)**　[查看首页](首页.png)

安装包 SHA-256 为 `4a1ebde83100d36c7d08841e3553a7a0a87d5302ba8d7b38b4fdbef17e1d8346`。

用前置摄像头观察自然状态下的唇缝，手动记录嗳气。所有分析在手机上完成，正式 APK 不请求联网、麦克风或存储权限。支持 Android 8.0 及以上的 arm64-v8a、armeabi-v7a 和 x86_64 设备，针对竖屏手机设计。

## 第一次使用

1. 竖放手机，让前置镜头能看清眼睛和嘴唇。点「开始检测」后授权相机。允许通知后，在通知栏也能记录嗳气和停止检测。
2. 点「校准」，自然合唇约 4 秒。等提示后微微张嘴，点「采微张」再保持约 4 秒。校准失败会保留旧阈值。默认阈值为嘴宽的 2%，可在设置中手调。
3. 按需隐藏预览，或切换到其他应用。隐藏预览不会关闭相机。回到首页或在通知栏点「停止检测」可释放相机。系统省电策略和其他应用占用摄像头可能导致检测中断。不会开机自启。
4. 嗳气时点橙色按钮，未开启检测也能记录。十秒内可在首页撤销，之后点入记录也能删除。在「历史记录」里点日期可选其他日期。
5. 点击任一事件，查看此前 5、15 和 30 分钟各自的静默张嘴占比和实测静默时长。无静默数据时不显示百分比。例如一个 5 分钟窗口只测到 30 秒静默，分母就是这 30 秒。
6. 默认只统计。若在设置中开启振动提醒，连续张嘴 8 秒后尝试振动，相邻提醒至少间隔 120 秒。

## 测量与隐私

沿用原 Windows 包的 MediaPipe Face Landmarker 模型和唇缝算法。取 61 至 291 两个嘴角之间的向量，计算 82/87、13/14、312/317 三对内唇点在垂直于该向量方向上的间距，按 1∶2∶1 加权，除以嘴宽后换算成百分比。Android 摄像头、校准、滤波、说话估计、统计、界面和前台服务均重新实现。

画面只在内存中使用。仅有一人且关键点有效时才计时。识别中断、相邻采样超过 1.8 秒或校准时断开计时。静默张嘴占比为静默张嘴时长除以有效静默时长。根据嘴部反复开合估计说话，可能误判打哈欠、咀嚼、轻声说话。隐藏预览且嘴唇平稳时约每 900 毫秒分析一帧，有活动或预览时目标间隔 150 毫秒，实际速度取决于设备。相机仍在采集。

本地数据库保存合唇、张嘴、疑似说话的时间段及嗳气时间，不保存照片、视频或关键点。内存中尚未写入的最后一段最多约 15 秒，异常结束时可能丢失。应用不提供云备份，卸载会删除记录。唇缝大小不能测量气流、血氧或吞气量，时间关联也无法确定症状成因。鼻塞时请勿勉强闭嘴。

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

## 模型

[MediaPipe Tasks Vision](https://github.com/google-ai-edge/mediapipe) 0.10.32，随附 [Apache 2.0 许可](app/src/main/assets/MediaPipe-LICENSE.txt)。[Face Landmarker float16 v1](https://storage.googleapis.com/mediapipe-models/face_landmarker/face_landmarker/float16/1/face_landmarker.task) 来源为原始 Windows 压缩包，SHA-256 为 `64184e229b263107bc2b804c6625db1341ff2bb731874b0bcc2fe6544e0bc9ff`。
