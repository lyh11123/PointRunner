# PointRunner · 多点连点器

**简体中文** · [English](README.en.md)　|　[使用说明](使用说明.txt) · [版本记录](CHANGELOG.md) · [平台计划](#平台计划) · [技术参考](#技术参考) · [反馈问题](CONTRIBUTING.md)

PointRunner 按你记录的顺序和间隔自动点击。Windows 版默认在后台向指定窗口发送点击，鼠标留给你用。**窗口被遮挡时继续，最小化时暂停**。

Windows 每一步都能单独设置左键、右键或双击，以及执行次数、间隔和等待时间。可以只循环其中几步，也可以重复整套方案。

**[下载 Windows 版 v1.0.0（免安装 ZIP）](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/PointRunner-v1.0.0-windows.zip)** · [SHA-256 校验值](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/SHA256SUMS.txt) · [所有版本](https://github.com/lyh11123/PointRunner/releases)

Windows 10 / 11（64 位）· .NET Framework 4.8 或更高的 4.x 版本 · 简体中文界面 · [MIT](LICENSE)

> **Windows 1.1.0 仅供本地测试，尚未发布。** 如需同时运行多套后台方案，请从本次 PR 的源码[构建测试版](#windows-构建与测试)。上方 ZIP 和下方完整项目包均为 Windows v1.0.0。

**[下载 Android 预览版 0.1.0（签名 APK）](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk)** · [SHA-256 校验值](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/SHA256SUMS.txt) · [安卓使用说明](android/README.md)

Android 8.0 起 · 简体中文和英语 · 需要手动开启无障碍服务。**只在前台点按，会占用手机触摸输入。**

**[下载完整项目包](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/PointRunner-bundle-v1.0.0.zip)** · [校验值](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/SHA256SUMS.txt) · [目录与复核步骤](docs/BUNDLE.md) · [模拟器演示](android/demo/README.md)

一次下载 Windows 程序、Android 预览版、A/B 测试页和两端源码。解压后可直接运行 `Windows\PointRunner.exe`。模拟器和系统镜像需另备。

![Windows v1.0.0 在独立测试窗口中设置点击次数、间隔与完成后等待](docs/img/bound.png)

*Windows v1.0.0 编辑器。测试版顶部另有「任务」按钮。*

## 在 Windows 上试跑一轮

1. **稳定版**请先[校验 ZIP](docs/BUILD.md)，完整解压到可写目录。**测试版**请使用独立目录，先退出稳定版，避免热键冲突。双击 `PointRunner.exe`，启动时不会自动连点。Windows 可执行文件未签名。
2. 打开一个可以安全测试的窗口。点 **绑定并取点**，把鼠标移到目标窗口的内容区。第一次按 **F6** 只绑定窗口。
3. 将鼠标依次移到各按钮上，每处按一次 **F6**。取点本身不会点击。按 **F7**（测试版默认键）或 **F9**（稳定版）返回编辑器。
4. 选中一步，点 **试点一次**。这会实际发送一次动作。确认目标软件有响应后，从任务栏打开编辑器，将 **整套循环** 设为 1 轮，取消勾选 **一直循环**。
5. 按 **F8** 开始，编辑器会收起。遇到异常请按 **F9**。

| 操作 | Windows v1.0.0 稳定版 | Windows 1.1.0 本地测试版 |
| --- | --- | --- |
| 结束取点或取消选窗 | F9 | F7，其他任务继续 |
| 开始、暂停或继续 | F8 | F8，只控制选中的方案 |
| 停止 | F9 停止唯一的任务 | **停止当前** 只停所选方案。**全停**（F9）停止全部任务，取点期间按 F9 也有效 |
| 从任务栏打开编辑器 | 暂停运行 | 后台任务在准备启动和运行期间都不暂停。前台任务仍会暂停 |

**测试版**在编辑器底部显示实际键位。F7 被占用时自动改用 **Shift+F7**。两者都被占用时，从任务栏恢复编辑器即可结束取点或取消选窗，其他任务继续运行。**F9 仍会全停。**

## 在测试版中同时运行两套方案

![1.1.0 测试版同时运行两个后台任务](docs/img/parallel.png)

![右上角按任务编号显示两套方案的计数和等待时间](docs/img/parallel-status.png)

1. 新建后台方案 A、B，各自绑定窗口，分别在两个安全的测试按钮上取点。两个按钮可以在同一窗口。各设为每轮左键点一次，整套循环 60 轮，取消「一直循环」。A 完成后等待 3000 毫秒，B 等待 1000 毫秒。
2. 选 A 按 **F8**，从任务栏打开编辑器，切换到 B 再按 **F8**。观察右上角浮窗，A 等待时 B 仍能点击。浮窗按编号汇总进度。
3. 打开编辑器，点顶部的 **任务** 查看任务数并选择 A，或从方案下拉列表查看各方案状态并切换。按 **F8** 暂停 A，确认 B 仍在运行。点 **停止当前** 结束 A，按 **F9** 停止其余任务。

运行中或已暂停的方案只读，停止后才能编辑。单个任务出错只影响该任务。若最小化两套方案共享的目标窗口，两套都会暂停。前台模式会移动真实鼠标，只能单独运行。

**同一窗口的操作可能交错。** 程序每次向该窗口发完一个左键、右键或双击动作，才发送另一个动作。等待期间其他方案可以点击。请避免同时操作菜单、弹窗或会改变页面布局的控件。

## 怎样设置节奏

**同一点连续点三次。** 将执行次数设为 3、同一点间隔设为 100 毫秒、完成后等待设为 500 毫秒。第三次点击后只等待 500 毫秒。选择双击时，一组双击算一次动作。

**只重复中间两步。** 有 A、B、C、D 四个点时，选中 B，按住 Shift 再选 C。点「局部循环」并填 3，执行顺序为 `A → B C → B C → B C → D`。可以设置多段互不重叠的循环。用「预览顺序」检查整套方案，预览不会点击。

## 目标被挡住时，怎样判断任务还在跑？

![Windows v1.0.0 运行状态浮窗，示例已发送三次](docs/img/status.png)

上图为 v1.0.0 的右上角浮窗，显示轮次、步骤、等待倒计时、累计发送次数和最近发送时间。鼠标可穿过浮窗。手动暂停会冻结等待计时，结束后统计保留约 4 秒。

- **移动或遮挡**　窗口内坐标随窗口移动。即使被完全遮挡，后台任务仍会继续。
- **最小化或窗口变化**　目标关闭、隐藏、标题或尺寸改变，或者控件无法确认时，程序会暂停并提示。启动软件后需重新绑定窗口。
- **计数增加，目标没反应**　浮窗只统计完整发出的动作。部分游戏、网页或自绘控件会忽略后台消息，请用「试点一次」确认实际效果。
- **旧版方案**　橙色前台模式会移动真实指针。可把目标摆回原来的位置，再点「转为后台副本」。转换后请重新核对点位。

> 同一窗口内切换聊天、滚动页面或更换标签页时，标题和尺寸可能不变。开始前请确认按钮位置，避开发送、支付、删除等操作。F9 无法撤回已经发出的动作。

## Windows 方案与更新

方案保存在程序旁的 `plans.xml`，上一版保存在 `plans.xml.bak`。其中可能包含应用名、自定义名称、坐标及时间参数。请勿公开上传。新版解压到独立目录后，可先关闭程序，再复制自己的方案文件并重新绑定。程序没有内置遥测或上传功能。

## 安卓版怎么用

打开 PointRunner，阅读权限说明，手动启用服务。点「显示悬浮条」，切到目标应用。每点一次「取点」再轻触一个位置。进入「设置」调整各点等待时间和轮数，先跑一轮。0 轮表示持续执行。

<img alt="简体中文主页" src="android/docs/home-zh.png" width="210"> <img alt="两点两轮设置" src="android/docs/delays.png" width="210"> <img alt="测试页收到 ABAB" src="android/docs/two-rounds.png" width="210">

[Android 9 虚拟机实测](android/TESTING.md)收到了 A、B、A、B 四次点按。另有 43 项 Java 检查和 3 项 Android 15 框架界面测试。尚未用实体手机验证。

应用不联网，不读取聊天文字。检测到切换应用时会停止并清空点位。系统事件可能延迟，同一应用内切换界面也可能改变按钮位置。请避开支付、发送、删除等操作。详见[安卓构建指南](android/BUILD.md)。

## 平台计划

Windows 正式版和安卓预览版分别维护。具体测试场景见[路线图](docs/ROADMAP.md)。

| 平台 | 下一步 |
| --- | --- |
| Windows | 增加自定义快捷键。把窗口移到缩放比例不同的显示器上，测试点击能否落在原控件上。 |
| Android | 用不同品牌、屏幕密度和系统版本的实体手机验证悬浮条、手势取消和熄屏停止。后续评估多套方案。 |
| Linux | 分别评估 X11 和 Wayland 下的前台操作。X11 测试 [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html)，Wayland 测试通过 [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) 申请指针控制、通过 [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) 绑定停止键。 |

后续还计划支持跨设备迁移方案。保留步骤顺序、局部循环和等待时间，只需在新设备上重新取点。

## 技术参考

- [RunnerService.java](android/app/src/main/java/io/github/lyh11123/pointrunner/RunnerService.java) 使用 Android 的 [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService) 发送手势，按[手势回调](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService.GestureResultCallback)区分完成和取消。
- [WindowTarget.cs](src/WindowTarget.cs) 用 [ChildWindowFromPointEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-childwindowfrompointex) 逐层查找接收点击的控件，再通过 [PostMessageW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-postmessagew) 把消息放入队列。Windows 不会等待目标处理完消息才返回。
- [Main.cs](src/Main.cs) 用 [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) 注册全局快捷键。F8 或 F9 注册失败时，[编辑器](src/BindingUI.cs) 会阻止启动任务。请先释放冲突的快捷键，再重启 PointRunner。

[完整接口清单与代码位置](docs/REFERENCES.md) · [贡献指南](CONTRIBUTING.md) · [提交问题](https://github.com/lyh11123/PointRunner/issues)

## Windows 构建与测试

要试用 1.1.0，请将本次 PR 的源码放在独立目录，在仓库根目录用 Windows PowerShell 5.1 运行以下命令，生成 `bin\PointRunner.exe` 并运行默认测试。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

如需验证窗口定位和热键冲突，请保持桌面解锁，在第二条命令末尾加 `-Interactive`。测试会打开独立窗口。详见[构建、测试与打包](docs/BUILD.md)。

## 许可与分发

分发本软件的副本或实质性部分时，请保留 [LICENSE](LICENSE) 中的版权和许可声明。Windows 发行包使用系统已有的 .NET Framework，未捆绑第三方 DLL 或 NuGet 包。图标由项目的 [IconDesign.cs](src/IconDesign.cs) 绘制。接口文档、构建工具和素材的来源见[第三方声明](THIRD_PARTY_NOTICES.md)。

Copyright (c) 2026 lyh11123 · [MIT 英文原文](LICENSE) · [中文说明](LICENSE.zh-CN.md)
