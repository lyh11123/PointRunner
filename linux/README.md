# PointRunner · Linux X11 预览版

[English](#english) · 0.1.0-preview.1

只需一个接受 X11 合成事件的测试窗口。先预览，再尝试一次点击。程序不移动鼠标，不切换焦点，不保存窗口标题、账号或点位。退出后需要重新绑定。

## 在 Ubuntu 或 Debian 上运行

在图形会话中打开终端，进入项目根目录。使用 Python 3.10 或更新版本。

```sh
sudo apt install python3-tk python3-xlib
/usr/bin/python3 -B linux/pointrunner.py
```

已解压 Linux 包时，进入含有本文件的文件夹，运行 `/usr/bin/python3 -B pointrunner.py`。若中文显示为方块，请安装中文字体（如 `fonts-noto-cjk`）。

1. 先打开一个没有敏感操作的 X11 测试窗口。点「开始取点」，把鼠标移到目标按钮上按 **F6**，同时绑定窗口并记录第一点。继续在该窗口按 **F6** 追加，回编辑器结束取点。
2. 选中要调整的行，设置左右键和点击后等待时间（100～600000 毫秒），点「应用到选中行」。可上移或下移改变顺序。先设 **1 轮**，点「预览一轮」查看顺序，预览期间不发点击。轮数 0 表示无限循环。
3. 确认无误后启动，查看目标程序是否响应。运行中可暂停和继续。**F9 全停**，取点或预览期间也有效。快捷键冲突时先释放冲突键，程序不会自动改用组合键。

**使用限制**

- 只支持一个绑定窗口。通过 X11 向已确认的控件发送按下和释放事件，不会改用真实鼠标。目标可以忽略事件，已发送不代表操作已成功。
- 同一控件可能换了内容。不要用来确认付款、删除、发送消息。窗口或控件失效时请停止并重新取点。
- WSL2 可借助 WSLg 运行 Linux 图形程序。仅针对同一 X11 显示中的 Linux 客户端，不能操作 Windows 窗口或原生 Wayland 窗口。WSLg 下按键由当前桌面分配，使用前先在测试窗口核对 F9。

## English

Run from the checkout root on a graphical Ubuntu or Debian session with Python 3.10 or newer. Install `python3-tk` and `python3-xlib` as above. Launch with `/usr/bin/python3 -B linux/pointrunner.py`. In the extracted package, run `/usr/bin/python3 -B pointrunner.py` next to this guide.

1. Open a harmless X11 test window. Start picking and press **F6** over the first button to bind and record it. Press **F6** again over other points in the same window. Finish picking in the editor.
2. Use Up and Down to change order. Select a row, set the mouse button and wait after clicking (100–600000 ms), then click Apply to row. Choose one round and preview without sending clicks. Zero rounds means repeat until stopped.
3. Start only when ready. Verify the target responds. Pause or resume in the editor. **F9 stops everything**, including preview and picking. Resolve key conflicts before starting.

One bound X11 client at a time. Synthetic button events are sent directly to the selected control. The app leaves the pointer and focus in place. Clients can ignore events. A control can change meaning even if its geometry stays the same. Avoid payments, deletion and messaging. Rebind after target changes. No saved points, account details or window titles.

WSLg can display Linux apps. Windows and native Wayland windows are outside the X11 session. Test the stop key with a harmless window first. Key routing depends on your desktop.

## WSL2 · WSLg

Ubuntu 22.04 的 WSLg 会话可能同时提供 X11 和 Wayland。仅在目标是 Linux X11 程序时，进入项目根目录用下列命令检查显示，再按第二行启动。检查阶段不抓键、不发送点击。若无法确认是 X11 目标，先用下面的隔离测试。

On WSLg with both display protocols, explicitly select X11 for this process only. Run the display check first, then start the editor. The check takes no shortcuts and sends no clicks. Use only with Linux X11 clients.

```sh
env -u WAYLAND_DISPLAY XDG_SESSION_TYPE=x11 /usr/bin/python3 -B linux/pointrunner.py --check
env -u WAYLAND_DISPLAY XDG_SESSION_TYPE=x11 /usr/bin/python3 -B linux/pointrunner.py
```

## 隔离测试与打包 / Isolated tests and packaging

在源码根目录运行以下命令。测试在独立虚拟显示内创建自己的窗口。不要把测试指向日常桌面。
Run from the checkout root. Keep integration tests on a private virtual display.

```sh
sudo apt install xvfb xauth
env -u WAYLAND_DISPLAY XDG_SESSION_TYPE=x11 xvfb-run -a /usr/bin/python3 -B -m unittest discover -s linux -v
/usr/bin/python3 -B linux/package.py
/usr/bin/python3 -B linux/package.py --verify
(cd bin && sha256sum -c PointRunner-linux-v0.1.0-preview.1.tar.gz.sha256)
```

产物 / Output · `bin/PointRunner-linux-v0.1.0-preview.1.tar.gz`

[Python Xlib](https://github.com/python-xlib/python-xlib) · [XSendEvent](https://manpages.debian.org/bookworm/libx11-doc/XSendEvent.3.en.html) · [WSLg](https://learn.microsoft.com/windows/wsl/tutorials/gui-apps)
