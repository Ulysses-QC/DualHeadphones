# DualHeadphones

**English** · [简体中文](./README.zh-CN.md)

Play Windows audio on two headsets at once without installing a virtual audio driver. One headset keeps its normal Windows playback path. DualHeadphones uses WASAPI loopback to send the other headset a stereo mix that includes center-channel dialogue and surround sound.

The app uses Simplified Chinese. This guide includes the labels you’ll see on screen.

## Quick start

1. Connect both headsets to Windows 11. If a Bluetooth headset offers several outputs, choose stereo. The app rejects outputs it recognizes as hands-free calling devices.
2. On the repository home page, select **Code → Download ZIP**. Extract the archive to a writable folder. Double-click `build.cmd` to generate the icon and build `AudioSwitch.exe` with the .NET Framework C# compiler included with Windows.
3. Run `AudioSwitch.exe` and choose different playback devices for **A** and **B**. Select **刷新设备** (Refresh devices) if a headset you just connected is missing.
4. Set your player to use the Windows default output. Select **开启双耳机** (Start dual playback). Minimize the window to keep both headsets playing. Closing it stops mirroring and leaves the direct output selected.

Run `AudioSwitch.exe /dual` to reuse the last pair that worked. If either device is offline, the app waits for you to choose a new pair so audio won’t unexpectedly play through speakers.

## Choose the direct output and switch devices

By default, **A plays directly** (直出) and **B receives the mirrored audio** (转播). For example, when watching a movie together, choose a wireless gaming headset’s Game output for A and a Bluetooth headset’s stereo output for B.

| Goal | What to select |
| --- | --- |
| Keep one headset on the direct path | Open **输出设置** (Output settings), choose **优先直出设备** (Preferred direct output), then select **保存** (Save). The preferred device plays directly even in slot B. If it’s outside the pair, A plays directly. |
| Change headsets or output settings | Select **停止并更换设备** (Stop and change devices), make your changes, then restart dual playback. |
| Use only the direct headset | Select **仅 A** (A only) or **仅 B** (B only). The app switches to the direct output and exits. |
| Switch back to speakers | In **输出设置**, choose your speakers under **备用输出** (Alternate output) and save. Select **备用输出** in the main window to switch back and exit. |

## Volume on the mirrored device

DualHeadphones remembers each mirrored device’s volume separately. On first use, the starting volume is capped at **25%**. On later starts, the app uses the lower of the current and saved levels. The slider changes the Windows volume for that device, which also affects other apps playing through it.

## Audio format and bitrate

- **Device format** shows the Windows shared-mode sample rate, bit depth, channel count and nominal bitrate. For example, 48 kHz, 16-bit stereo PCM runs at 1,536 kb/s.
- **软件转播** (Software mirroring) shows the actual rate of Float32 audio data submitted each second, including silent frames.

Neither reading reveals the wireless codec or actual over-the-air bitrate of a Bluetooth headset or proprietary wireless receiver.

## Playback limitations

Bluetooth audio may arrive slightly later. Exclusive-mode playback, protected audio and apps pinned to a different output may bypass mirroring. DualHeadphones uses the undocumented Windows `PolicyConfig` interface to switch the default playback device and leaves the default communications device unchanged.

## Local settings and privacy

The app saves device choices and volume levels in `AudioSwitch.settings` beside the executable. On first launch, it tries to import existing settings from `AudioSwitch.devices` and `AudioSwitch.volume` in the same folder. Keep these files private.

Audio stays in memory. The app never records it to disk or uploads it.
