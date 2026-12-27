# DualHeadphones 3.0

Play Windows audio on two headsets at once. Choose separate outputs, keep one on its normal Windows audio path, and send a stereo mix to the other over WASAPI loopback. No virtual audio driver is required. The interface is in Simplified Chinese.

## 快速开始

1. 在 Windows 11 中连接两副耳机。蓝牙耳机请选择立体声播放设备，避开免提通话模式。
2. 从 **Code → Download ZIP** 下载项目，解压到可写目录。双击 `build.cmd`，用 Windows 自带的 .NET Framework C# 编译器生成图标和 `AudioSwitch.exe`。
3. 运行 `AudioSwitch.exe`，分别选择 **A** 和 **B**，点击「开启双耳机」。播放器应跟随系统默认输出。
4. 以后可以用 `AudioSwitch.exe /dual` 直接使用上次的组合。如果设备离线，程序会等你重新选择，不会改用其他音箱。
5. 最小化后继续转播；关闭窗口保留直出设备。要更换耳机，请点击「停止并更换设备」。

## 输出设置

默认由 A 直出，B 接收副本。例如，想用无线游戏耳机保留多声道输入，同时让蓝牙耳机听到电影对白，可以把游戏耳机的 Game 通道选为 A，把蓝牙立体声选为 B。

- **优先直出设备**：需要保留原播放路径的设备即使被选在 B，也会优先直出。它不在当前组合中时，仍由 A 直出。
- **备用输出**：可指定音箱等设备，方便一键切回。切换时仅修改系统默认播放角色，不主动更改通信设备。
- **副设备音量**：按设备分别记忆。新副设备首次启动上限为 25%，以后使用当前音量和已记录音量中较低的一项。滑块调节 Windows 设备音量，也会影响使用该设备的其他应用。

## 格式与码率

每个设备下方显示 Windows 共享模式设备格式和标称码率。以 48 kHz、16 位、双声道 PCM 为例，标称码率为 1,536 kb/s。软件转播速率按每秒实际提交的 Float32 帧数计算，包含静音帧。两者都不代表蓝牙或专用接收器在无线链路上的压缩码率。

主设备保留原始播放路径。副设备接收包含中置对白和环绕声的混音。v3 移除了延迟补偿，蓝牙耳机仍可能比另一副耳机慢。独占、受保护或指定了其他输出设备的应用可能无法转播。系统默认输出切换使用非公开的 Windows PolicyConfig 接口。

## 升级与本地数据

旧版用户请先退出程序，在原目录更新源码并重新构建。首次启动会尝试导入 `AudioSwitch.devices` 中的设备选择，以及 `AudioSwitch.volume` 中原副设备的音量。新版设置保存在 `AudioSwitch.settings`。这些文件包含本机配置，请勿上传。程序在内存中转播音频，不保存或上传音频。
