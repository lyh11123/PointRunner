# PointRunner · 多点连点器 | Android 0.1.0

[下载签名 APK / Download APK](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/SHA256SUMS.txt) · [模拟器演示 / VM demo](demo/README.md) · [测试 / Tests](TESTING.md) · [构建 / Build](BUILD.md) · [English](#english)

**安卓预览版** · Android 8.0 及以上（最低 API 26，目标 API 35）· 简体中文和英语 · [MIT](LICENSE)

<img alt="安卓预览版主页" src="docs/home-zh.png" width="220"> <img alt="两点两轮的等待设置" src="docs/delays.png" width="220"> <img alt="独立测试应用实际收到 ABAB" src="docs/two-rounds.png" width="220">

## 第一次运行

1. 安装 APK 后打开 PointRunner，先阅读权限说明。愿意授权时，点「启用无障碍服务」，在系统设置中选中 PointRunner 并启用。系统限制此类服务时，遵循设备的安全提示。
2. 返回应用，点「显示悬浮条」，再打开一个安全的目标应用。可拖动顶部计数区把悬浮条移开。
3. 点「取点」，轻触第一个点。为每个新点重复此操作。取点时长按约一秒可取消。按记录顺序执行。
4. 点「设置」调整总轮数和每点的等待，单位为毫秒。默认 1 轮和 500 毫秒。等待可设 100 到 60000 毫秒。总轮数为 0 时持续执行，最多可指定 9999 轮。仅在还有下一次点按时等待，包括进入下一轮之前。最后一次点按完成即结束。可撤销最后一点或清空。
5. 点「开始」。点「暂停」会保留剩余等待时间，点「继续」恢复。点「停止」结束本轮任务并保留点位。点「收起」会停止并清空。要撤销权限，在系统无障碍设置中关闭服务。

**注意**　只在前台屏幕点按，手势可能打断手动触摸。检测到切换应用后会停止并清空，熄屏或系统配置发生变化时收起。悬浮条上的次数来自系统手势回调。目标应用是否执行操作要单独核对。切换检测依赖系统事件，可能延迟或缺失。同一应用内切换聊天、滚动、弹出对话框或布局变化均可能造成误点。切勿用于支付、发送、删除、授权等敏感操作。停止不能撤销已经发出的手势。

## 数据与权限

[服务配置](app/src/main/res/xml/runner.xml)仅订阅窗口状态变化，不请求读取窗口内容。前台包名、窗口类名用于判断是否应停止。点位只在内存中保存。应用不声明联网权限，不需要录屏、存储权限或独立的悬浮窗权限。悬浮条由无障碍服务显示。应用没有第三方运行时依赖。仅用于你有权自动化的操作。

## English

**Preview** for Android 8.0+ (API 26, target 35). The interface follows the system language, with Simplified Chinese and an English fallback.

1. Install the APK. Review the disclosure. If you agree, open Accessibility settings and enable PointRunner. Follow your device's security guidance if the setting is restricted.
2. Return to PointRunner, choose **Show toolbar**, then open a harmless target app. Drag the counter away from the targets.
3. Tap **Pick** and touch a position. Repeat in the desired order. Hold for about one second to cancel a pick.
4. **Edit** changes rounds and each post-gesture wait (100–60000 ms, default 500). Start with one round. Zero repeats until stopped. The upper limit is 9999 rounds. Waits apply between taps, including between rounds. Playback ends after the last tap. Undo or clear points as needed.
5. **Start**, **Pause**, **Resume** and **Stop** control playback. Stop keeps the points. Hide stops and clears them. Disable the service in Android settings to revoke access.

Gestures run on the foreground screen and can interrupt manual touches. An observed app switch clears the plan. Screen-off or configuration changes dismiss the controls. The counter measures completed gestures. Verify the actual effects in the target. Window events may be delayed or missing. Scrolling, dialogs and changes within one app can move buttons under a point. Avoid payments, sending messages, deletion and permissions. Stop cannot recall dispatched gestures.

The [service](app/src/main/res/xml/runner.xml) observes window state changes. It uses package and class identifiers to decide when to stop. Window content retrieval is disabled. Points stay in memory. The app has no Internet, storage or screen recording permission. The toolbar is an accessibility overlay. Only automate actions you are authorized to perform.

## 校验 / Verification

SHA-256 · `e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5`

签名证书 / Signing certificate SHA-256 · `d6b82e95d7583b456b14268d5f54c2e20276a393096daf034bb88090aefa5fc9`

[测试与已知限制 / Test results and limitations](TESTING.md) · [参考和依赖 / References and dependencies](../THIRD_PARTY_NOTICES.md) · [项目首页 / Project](../README.md)
