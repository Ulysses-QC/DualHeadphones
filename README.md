# DualHeadphones

Play Windows audio on two headsets at once with WASAPI loopback. The primary device keeps its original playback path. The secondary device receives a stereo mix including centre and surround channels. The interface is in Simplified Chinese.

## 快速开始

1. 在 Windows 11 上连接两副耳机，确认副耳机使用立体声模式。
2. 将源码放入可写目录，运行 `build.cmd`。构建使用 Windows 自带的 .NET Framework C# 编译器，无需下载第三方依赖。
3. 运行 `AudioSwitch.exe`，在「设备设置」中选择主耳机、副耳机和可选的备用输出（如光纤音箱）。
4. 点击「双耳机」。让播放器跟随系统默认输出。下次可用 `AudioSwitch.exe /dual` 直接启动。
5. 最小化可继续转播。关闭窗口保留主耳机，也可选择「备用输出」切换并退出。

## 音量与延迟

- 首次启动时，副耳机音量上限设为 25%。以后取当前音量和上次记录中较低的一项。滑块调整的是副耳机的 Windows 设备音量，影响使用该设备的其他程序。
- 默认模式下，蓝牙副耳机可能稍晚。启动前勾选「同步优先」可改由副耳机直出，再给主耳机增加 0 到 300 毫秒的延迟。这种模式下主耳机接收立体声副本。
- 独占播放、受保护音频、固定到其他设备的应用可能无法转播。默认设备切换使用非公开的 Windows PolicyConfig 接口，兼容性可能随系统版本变化。

## 本地数据

程序会在同目录保存设备选择（`AudioSwitch.devices`）和音量（`AudioSwitch.volume`）。这两个文件只供本机使用，请勿公开。删除它们可重置配置。音频在内存中处理，不写入音频文件，也不上传。
