# Android 0.1.0 · 验证记录 / Verification

2026-12-16 · [APK](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/SHA256SUMS.txt)

| 环境 / Environment | 结果 / Result | 范围 / Coverage |
| --- | --- | --- |
| JDK 17 | 43 PASS | 25 项顺序与计时，18 项窗口和任务控制。 / 25 scheduling checks and 18 checks for session state and target changes. |
| [Robolectric](https://robolectric.org/) 4.14.1 · API 35 | 3 PASS | 首页、权限说明与取消、独立测试页的布局和状态。 / Launcher, consent cancellation and fixture layout, input and restoration. |
| [QEMU](https://www.qemu.org/) 11.1.0 · [Android-x86 9.0-r2](https://www.android-x86.org/releases/releasenote-9-0-r2.html) · API 28 | 11 PASS | 在同一虚拟机内安装正式候选 APK 与独立测试 APK，运行 [device.py](test/device.py)。 / Installed the release candidate and the separate test fixture on the same VM. The count includes three environment checks. |
| [apksig](https://android.googlesource.com/platform/tools/apksig/) | v2 + v3 PASS | 签名、证书一致性与资源对齐。 / Signature verification, certificate match and resource alignment. |

## 实际操作 / System test

| 操作 / Operation | 观察 / Observation |
| --- | --- |
| 先取 A 再取 B / Pick A then B | 取点期间底层按钮未收到点击。 / Neither button received a click during capture. |
| 两轮 / Two rounds | 独立应用收到 A、B、A、B。 / The independent target reported ABAB. |
| 每点后等待 600、400 毫秒 / Wait 600 and 400 ms | 实测三次间隔 696、480、673 毫秒。含手势、执行调度和虚拟机负载，仅代表本次测试。 / Intervals were 696, 480 and 673 ms in this run, including gesture and scheduling overhead. |
| 连续循环、暂停、继续、停止 / Repeat, pause, resume and stop | 暂停超过等待时长仍保持 A。恢复后收到 B、A。停止后计数不变。 / A remained the only event during pause. Resume delivered B then A. Stop prevented further taps. |
| 切到编辑器再返回 / Switch to editor and back | 旧点位清空。另行检查计数归零且默认一轮。 / Old positions cleared. A separate visual check confirmed zero completed taps and one default round. |
| 补充检查 / Additional interactive checks | 悬浮条遮住点位时拒绝启动。屏幕熄灭再唤醒、宽高切换后，悬浮条消失，后续点击停止。 / Toolbar overlap blocked startup. Screen-off and a portrait-to-landscape resize dismissed playback and stopped further taps. |

没有使用个人手机、微信或其他真实业务应用。尚未在实体设备、厂商定制系统或 Android 15 完整系统上验证手势。Robolectric 中的界面测试不能证明系统会接收手势。模拟器不涵盖所有屏幕密度、多窗口、系统弹窗或多显示器情形。

No personal phone or messaging account was involved. Physical devices, vendor-specific builds and full-system gesture delivery on Android 15 remain untested. Robolectric verifies UI behavior. Actual gesture dispatch was checked on Android 9 only. Density variations, multi-window layouts, dialogs and multiple displays need further testing.

## 复测 / Reproduce

1. 按[构建指南](BUILD.md)分别构建应用和测试页。只在可丢弃的独立虚拟机内安装。 / Follow the [build guide](BUILD.md) for the app and fixture. Install both only in a disposable VM.
2. 本次使用 QEMU 标准 PC、2 个虚拟 CPU、3072 MB 内存、硬件加速、Android-x86 9.0-r2 Live CD 和隔离的用户网络。仅将调试连接映射到回环地址 `127.0.0.1:15555`。不要转发到实体设备。 / Use a QEMU Standard PC with 2 vCPUs, 3072 MB RAM, hardware acceleration, the Android-x86 9.0-r2 live ISO and restricted user networking. Forward only the isolated guest debug port to loopback at `127.0.0.1:15555`. Never point this test at a personal device.
3. 选择简体中文，设置竖屏 540 × 960、160 dpi、系统默认字体大小。手动启用 PointRunner 无障碍服务，显示悬浮条后打开测试应用，确认右上角悬浮条在默认位置、没有点位、默认 1 轮。 / Select Simplified Chinese and use portrait 540 × 960 at 160 dpi with default font scaling. Enable the service manually. Show the toolbar, open the fixture and verify that the default top-right position, zero points and one round are shown.
4. 在独立的 Python 环境中安装 [adb-shell 0.4.4](https://pypi.org/project/adb-shell/0.4.4/)，进入本目录执行命令。脚本使用固定坐标，只应在上述配置中运行。测试图片保存在本地 `build/evidence/`。 / Install [adb-shell 0.4.4](https://pypi.org/project/adb-shell/0.4.4/) in an isolated Python environment. From this directory run the command below. The script uses fixed coordinates for this layout. Evidence stays under `build/evidence/`.

```console
python test/device.py --isolated-vm
```
