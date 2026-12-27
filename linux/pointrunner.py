"""PointRunner · a single-session X11 window clicker."""

import argparse
import os
import time
import tkinter as tk
from tkinter import font, ttk

from Xlib import error

from sequence import Sequence, Step
from x11 import Client, UnsafeTarget


def supported(env):
    session = env.get("XDG_SESSION_TYPE", "").lower()
    return bool(env.get("DISPLAY")) and session != "wayland" and not (
        env.get("WAYLAND_DISPLAY") and session != "x11")


def now_ms():
    return time.monotonic_ns() // 1_000_000


class Window:
    def __init__(self, root):
        self.root = root
        self.backend = Client()
        self.steps = []
        self.run = None
        self.picking = False
        self.timer = None
        self.wait = tk.StringVar(root, "500")
        self.rounds = tk.StringVar(root, "1")
        self.right = tk.BooleanVar(root)
        language = next((os.environ[k] for k in ("LC_ALL", "LC_MESSAGES", "LANG")
                         if os.environ.get(k)), "en")
        cjk = any(name.startswith(("Noto Sans CJK", "WenQuanYi", "Source Han Sans",
                                  "Microsoft YaHei", "Droid Sans Fallback", "SimHei"))
                  for name in font.families(root))
        self.zh = language.lower().startswith("zh") and cjk
        self.build()
        self.update_controls()
        self.root.protocol("WM_DELETE_WINDOW", self.close)

    def tr(self, zh, en):
        return zh if self.zh else en

    def build(self):
        tr = self.tr
        root = self.root
        root.title("PointRunner · X11")
        style = ttk.Style(root)
        style.theme_use("clam")
        bg, ink, teal = "#f3f6f8", "#172f41", "#006e60"
        style.configure(".", background=bg, foreground=ink)
        style.configure("TButton", padding=(9, 7), width=0)
        style.configure("Go.TButton", background=teal, foreground="white")
        style.map("Go.TButton", background=[("disabled", "#e2e9ec"),
                                             ("active", "#005c52")])
        style.configure("Stop.TButton", foreground="#a52b36")
        style.configure("Treeview", rowheight=max(31, font.nametofont(
            "TkDefaultFont").metrics("linespace") + 10), background="white")
        style.map("Treeview", background=[("selected", "#d5f3ed")],
                  foreground=[("selected", "#12453d")])
        page = ttk.Frame(root, padding=18)
        page.pack(expand=True, fill="both")
        banner = ttk.Frame(page)
        banner.pack(fill="x")
        self.heading = font.nametofont("TkDefaultFont").copy()
        self.heading.configure(size=15, weight="bold")
        ttk.Label(banner, text="PointRunner", font=self.heading).pack(side="left")
        ttk.Label(banner, text=tr("X11 预览版", "X11 preview"),
                  foreground=teal).pack(side="left", padx=12)
        self.pick = ttk.Button(banner, command=self.toggle_pick)
        self.pick.pack(side="right")
        ttk.Label(page, text=tr(
            "点「开始取点」，移到目标上按 F6。首次取点绑定窗口。F9 立即停止，关闭清空方案。",
            "Choose Pick points, hover and press F6. The first point binds a window. F9 stops. Closing clears the plan."),
            wraplength=680, justify="left").pack(anchor="w", pady=(10, 12))

        pane = ttk.Frame(page)
        pane.pack(expand=True, fill="both")
        self.table = ttk.Treeview(pane, columns=("index", "xy", "click", "wait"),
                                  show="headings", selectmode="browse", height=7)
        labels = ("#", tr("窗口坐标", "Window point"), tr("鼠标", "Button"),
                  tr("点击后等待", "Wait after click"))
        for key, label, width in zip(self.table["columns"], labels, (45, 185, 120, 160)):
            self.table.heading(key, text=label)
            self.table.column(key, width=width, anchor="center")
        scroll = ttk.Scrollbar(pane, command=self.table.yview)
        self.table.configure(yscrollcommand=scroll.set)
        scroll.pack(side="right", fill="y")
        self.table.pack(side="left", expand=True, fill="both")
        self.table.bind("<<TreeviewSelect>>", self.select)

        edit = ttk.Frame(page)
        edit.pack(fill="x", pady=10)
        self.up = ttk.Button(edit, text=tr("上移", "Up"), command=lambda: self.move(-1))
        self.down = ttk.Button(edit, text=tr("下移", "Down"), command=lambda: self.move(1))
        self.remove = ttk.Button(edit, text=tr("删除", "Remove"), command=self.delete)
        self.clear = ttk.Button(edit, text=tr("清空解绑", "Reset"), command=self.reset)
        for item in (self.up, self.down, self.remove, self.clear):
            item.pack(side="left", padx=(0, 4))
        self.apply = ttk.Button(edit, text=tr("应用到选中行", "Apply to row"), command=self.edit)
        self.apply.pack(side="right")
        ttk.Label(edit, text=" ms ").pack(side="right")
        self.delay = ttk.Entry(edit, width=7, textvariable=self.wait)
        self.delay.pack(side="right")
        self.click = ttk.Checkbutton(edit, text=tr("右键", "Right click"), variable=self.right)
        self.click.pack(side="right", padx=6)
        ttk.Separator(page).pack(fill="x", pady=(2, 12))
        footer = ttk.Frame(page)
        footer.pack(fill="x")
        ttk.Label(footer, text=tr("轮数", "Rounds")).pack(side="left")
        self.loops = ttk.Entry(footer, width=5, textvariable=self.rounds)
        self.loops.pack(side="left", padx=6)
        ttk.Label(footer, text=tr("0 表示无限", "0 repeats forever")).pack(side="left")
        self.start = ttk.Button(footer, text=tr("开始", "Start"), style="Go.TButton",
                                command=lambda: self.launch(False))
        self.stop = ttk.Button(footer, text=tr("全停  F9", "Stop  F9"), style="Stop.TButton",
                               command=self.finish)
        self.pause = ttk.Button(footer, command=self.toggle_pause)
        self.preview = ttk.Button(footer, text=tr("预览一轮", "Preview once"),
                                  command=lambda: self.launch(True))
        for item in (self.stop, self.pause, self.start, self.preview):
            item.pack(side="right", padx=(5, 0))
        self.status = ttk.Label(page, text=tr("就绪 · 请先在安全位置试点，部分程序拒收后台点击。",
                                             "Ready · Test a safe control first. Some apps ignore synthetic clicks."),
                                foreground=teal, wraplength=690)
        self.status.pack(anchor="w", pady=(14, 0))
        root.update_idletasks()
        root.minsize(max(root.winfo_reqwidth(), 710), root.winfo_reqheight())

    def update_controls(self):
        tr = self.tr
        idle = self.run is None and not self.picking
        editable = idle and bool(self.steps)
        for control in (self.up, self.down, self.remove, self.apply, self.clear,
                        self.preview, self.start):
            control.state(["!disabled" if editable else "disabled"])
        for control in (self.loops, self.delay, self.click):
            control.state(["!disabled" if idle else "disabled"])
        self.pick.state(["!disabled" if not self.run else "disabled"])
        self.pick.configure(text=tr("结束取点", "Done picking") if self.picking else
                            tr("开始取点", "Pick points"))
        self.pause.state(["!disabled" if self.run else "disabled"])
        self.pause.configure(text=tr("继续", "Resume") if self.run and
                             self.run.paused_at is not None else tr("暂停", "Pause"))
        self.stop.state(["disabled" if idle else "!disabled"])

    def index(self):
        selected = self.table.selection()
        return int(selected[0]) if selected else None

    def select(self, _event):
        index = self.index()
        if index is not None:
            self.wait.set(str(self.steps[index].wait))
            self.right.set(self.steps[index].button == 3)

    def redraw(self, index):
        self.table.delete(*self.table.get_children())
        for i, step in enumerate(self.steps):
            action = self.tr("左键", "Left") if step.button == 1 else self.tr("右键", "Right")
            point = step.target
            self.table.insert("", "end", iid=str(i),
                              values=(i + 1, f"{point.x}, {point.y}", action, f"{step.wait} ms"))
        if self.steps:
            self.table.selection_set(str(index))
            self.table.see(str(index))
            self.select(None)
        self.update_controls()

    def move(self, offset):
        i = self.index()
        if i is not None and 0 <= i + offset < len(self.steps):
            self.steps.insert(i + offset, self.steps.pop(i))
            self.redraw(i + offset)

    def delete(self):
        i = self.index()
        if i is None:
            return
        if len(self.steps) == 1:
            self.reset()
        else:
            self.steps.pop(i)
            self.redraw(min(i, len(self.steps) - 1))

    def reset(self):
        self.backend.close()
        self.backend = Client()
        self.steps.clear()
        self.redraw(0)
        self.status.configure(text=self.tr("已清空并解绑。", "Plan and binding cleared."))

    def edit(self):
        i = self.index()
        if i is None:
            return
        try:
            delay = int(self.wait.get())
            if not 100 <= delay <= 600000:
                raise ValueError
        except ValueError:
            self.status.configure(text=self.tr("请输入 100 至 600000 毫秒。", "Enter 100 to 600000 ms."))
            return
        self.steps[i] = Step(self.steps[i].target, 3 if self.right.get() else 1, delay)
        self.redraw(i)
        self.status.configure(text=self.tr("已更新选中行。", "Selected step updated."))

    def toggle_pick(self):
        if self.picking:
            self.finish()
        elif self.backend.arm(picking=True):
            self.picking = True
            self.update_controls()
            self.status.configure(text=self.tr("移到目标上按 F6 取点，可连续追加。", "Hover and press F6 for each point."))
            self.pump()
        else:
            self.status.configure(text=self.tr("无法注册 F6 或 F9，未开始取点。",
                                              "F6 or F9 unavailable. Picking blocked."))

    def launch(self, preview):
        i = self.index()
        if i is not None and (self.wait.get() != str(self.steps[i].wait) or
                              self.right.get() != (self.steps[i].button == 3)):
            self.status.configure(text=self.tr("请先应用当前行的修改。", "Apply your edits to this row first."))
            return
        try:
            plan = Sequence(self.steps, 1 if preview else int(self.rounds.get()), preview)
        except ValueError:
            self.status.configure(text=self.tr("轮数范围为 0 至 9999。", "Enter 0 to 9999 rounds."))
            return
        if not self.backend.arm(picking=False):
            self.status.configure(text=self.tr("无法注册 F9，已阻止启动。", "F9 unavailable. Start blocked."))
            return
        if not preview:
            try:
                for step in plan.steps:
                    self.backend.validate(step.target)
            except UnsafeTarget:
                self.finish(self.tr("有点位已失效，未发送任何点击。", "A target changed. No clicks sent."))
                return
        self.run = plan
        self.update_controls()
        self.pump()

    def toggle_pause(self):
        paused = self.run.paused_at is None
        self.run.set_paused(paused, now_ms())
        self.status.configure(text=self.tr("已暂停", "Paused") if paused else self.tr("已继续", "Resumed"))
        self.update_controls()

    def finish(self, message=None):
        if self.timer is not None:
            self.root.after_cancel(self.timer)
            self.timer = None
        self.run = None
        self.picking = False
        self.backend.disarm()
        self.update_controls()
        self.status.configure(text=message or self.tr("已停止。", "Stopped."))

    def pump(self):
        if self.timer is not None:
            self.root.after_cancel(self.timer)
            self.timer = None
        if not (self.run or self.picking):
            return
        tr = self.tr
        try:
            keys = self.backend.keys()
            if "F9" in keys:
                self.finish()
                return
            if self.picking and "F6" in keys:
                try:
                    point = self.backend.capture(self.root.winfo_id())
                except UnsafeTarget:
                    self.status.configure(text=tr("请在同一目标窗口内取点。换窗口请先清空解绑。",
                                                  "Pick inside the same target. Reset to change windows."))
                else:
                    self.steps.append(Step(point, 1, 500))
                    self.redraw(len(self.steps) - 1)
                    self.status.configure(text=tr("已绑定 · F6 继续追加", "Bound · F6 adds another point"))
            if self.run:
                index = self.run.tick(now_ms(), self.backend.send)
                if index is not None:
                    self.table.selection_set(str(index))
                    self.table.see(str(index))
                    prefix = tr("预览，不发送", "Preview only") if self.run.preview else tr("已发送", "Sent")
                    message = f"{prefix} · {self.run.count}"
                    if self.run.done:
                        self.finish(message + tr(" · 已完成", " · Done"))
                        return
                    self.status.configure(text=message)
            self.timer = self.root.after(30, self.pump)
        except UnsafeTarget:
            self.finish(tr("窗口或控件发生变化，已停止。请核对后重新取点。",
                           "Target changed. Stopped. Verify the window and pick again."))

    def close(self):
        if self.timer is not None:
            self.root.after_cancel(self.timer)
        self.backend.close()
        self.root.destroy()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Check the X11 connection only")
    args = parser.parse_args()
    if not supported(os.environ):
        raise SystemExit("PointRunner requires an X11 session. Wayland is not supported.")
    try:
        if args.check:
            Client().close()
            print("X11 connection OK. No shortcuts grabbed or input sent.")
            return
        root = tk.Tk()
        Window(root)
        root.mainloop()
    except (tk.TclError, error.DisplayError, error.ConnectionClosedError, OSError):
        raise SystemExit("Unable to open an X11 session. Check DISPLAY and X11 access.") from None


if __name__ == "__main__":
    main()
