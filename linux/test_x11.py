"""Use a dedicated xvfb-run display. Never move a user's pointer."""

import os
import re
import unittest
from pathlib import Path

from Xlib import X, XK, display

from x11 import Client, UnsafeTarget


def isolated_display():
    match = re.fullmatch(r":([1-9][0-9]*)(?:\.0)?", os.environ.get("DISPLAY", ""))
    if not match:
        return False
    try:
        pid = int(Path(f"/tmp/.X{match[1]}-lock").read_text().strip())
        proc = Path(f"/proc/{pid}")
        args = (proc / "cmdline").read_bytes().split(b"\0")
        return (proc / "exe").resolve().name == "Xvfb" and (":" + match[1]).encode() in args
    except (ValueError, OSError):
        return False


def setUpModule():
    if not isolated_display():
        raise RuntimeError("Run inside a dedicated xvfb-run -a display")
    # Xvfb resets asynchronously if the last client disconnects between tests.
    keepalive = display.Display()
    unittest.addModuleCleanup(keepalive.close)


class IsolatedX11(unittest.TestCase):
    def setUp(self):
        self.server = display.Display()
        self.addCleanup(self.server.close)
        self.root = self.server.screen().root
        self.top = self.root.create_window(10, 20, 300, 150, 0, X.CopyFromParent)
        self.top.set_wm_class("sample", "Sample")
        self.mask = X.ButtonPressMask | X.ButtonReleaseMask
        self.child = self.top.create_window(40, 40, 80, 50, 0, X.CopyFromParent,
                                            event_mask=self.mask)
        self.child.map()
        self.top.map()
        self.root.warp_pointer(55, 67)
        self.server.sync()
        self.backend = Client()
        self.addCleanup(self.backend.close)

    def buttons(self):
        self.server.sync()
        result = []
        while self.server.pending_events():
            event = self.server.next_event()
            if event.type in (X.ButtonPress, X.ButtonRelease):
                result.append((event.type, event.window.id, event.detail,
                               event.event_x, event.event_y))
        return result


class TargetTests(IsolatedX11):
    def test_pair_reaches_only_picked_child_after_move_and_cover(self):
        point = self.backend.capture()
        self.top.configure(x=100, y=150)
        cover = self.root.create_window(0, 0, 500, 500, 0, X.CopyFromParent,
                                        event_mask=self.mask)
        cover.map()
        self.root.warp_pointer(90, 100)
        self.server.sync()
        self.backend.send(point, 3)
        self.assertEqual(self.buttons(), [(X.ButtonPress, self.child.id, 3, 5, 7),
                                          (X.ButtonRelease, self.child.id, 3, 5, 7)])
        pointer = self.root.query_pointer()
        self.assertEqual((pointer.root_x, pointer.root_y), (90, 100))

    def test_different_application_cannot_join_an_existing_plan(self):
        self.backend.capture()
        other = self.root.create_window(0, 0, 500, 500, 0, X.CopyFromParent)
        other.set_wm_class("other", "Other")
        other.map()
        self.server.sync()
        with self.assertRaises(UnsafeTarget):
            self.backend.capture()

    def test_reject_root_and_own_window(self):
        self.root.warp_pointer(4, 4)
        self.server.sync()
        with self.assertRaises(UnsafeTarget):
            self.backend.capture()
        self.root.warp_pointer(55, 67)
        self.server.sync()
        with self.assertRaises(UnsafeTarget):
            self.backend.capture(own_id=self.child.id)

    def test_unmap_resize_destroy_or_cover_child_blocks_clicks(self):
        for change in (self.child.unmap, lambda: self.top.configure(width=290),
                       lambda: self.child.configure(x=30), self.child.destroy):
            point = self.backend.capture()
            change()
            self.server.sync()
            with self.assertRaises(UnsafeTarget):
                self.backend.send(point, 1)
            self.assertEqual(self.buttons(), [])
            if change != self.child.destroy:
                self.child.map()
                self.top.configure(width=300)
                self.child.configure(x=40)
                self.server.sync()

    def test_new_sibling_at_target_never_receives_event(self):
        point = self.backend.capture()
        sibling = self.top.create_window(40, 40, 80, 50, 0, X.CopyFromParent,
                                         event_mask=self.mask)
        sibling.map()
        self.server.sync()
        with self.assertRaises(UnsafeTarget):
            self.backend.send(point, 1)
        self.assertFalse(self.buttons())

    def test_destroyed_child_reusing_same_xid_is_rejected(self):
        point = self.backend.capture()
        self.child.destroy()
        replacement = self.top.create_window(40, 40, 80, 50, 0, X.CopyFromParent,
                                              event_mask=self.mask)
        self.assertEqual(replacement.id, self.child.id)
        replacement.map()
        self.server.sync()
        with self.assertRaises(UnsafeTarget):
            self.backend.send(point, 1)
        self.assertFalse(self.buttons())


class GrabTests(IsolatedX11):
    def key(self, name):
        return self.server.keysym_to_keycode(XK.string_to_keysym(name))

    def test_grab_conflict_is_atomic(self):
        from Xlib import error
        self.root.grab_key(self.key("F6"), 0, False, X.GrabModeAsync, X.GrabModeAsync)
        self.server.sync()
        self.assertFalse(self.backend.arm(picking=True))
        collision = error.CatchError()
        self.root.grab_key(self.key("F9"), 0, False, X.GrabModeAsync, X.GrabModeAsync,
                           onerror=collision)
        self.server.sync()
        self.assertIsNone(collision.get_error())
        self.assertFalse(self.backend.arm(picking=False))

    def test_global_stop_and_capture_release(self):
        from Xlib.ext import xtest
        self.assertTrue(self.backend.arm(picking=True))
        for key in ("F6", "F9"):
            xtest.fake_input(self.server, X.KeyPress, self.key(key))
            xtest.fake_input(self.server, X.KeyRelease, self.key(key))
        self.server.sync()
        self.assertEqual(self.backend.keys(), ["F6", "F9"])
        self.backend.disarm()
        other = Client()
        self.addCleanup(other.close)
        self.assertTrue(other.arm(picking=True))


class WindowTests(IsolatedX11):
    def setUp(self):
        super().setUp()
        import tkinter as tk
        from pointrunner import Window
        win = tk.Tk()
        win.geometry("+355+35")
        self.app = Window(win)
        self.addCleanup(self.app.close)
        win.update()
        self.assertFalse(self.buttons())

    def press(self, name):
        from Xlib.ext import xtest
        xtest.fake_input(self.server, X.KeyPress, self.keycode(name))
        xtest.fake_input(self.server, X.KeyRelease, self.keycode(name))
        self.server.sync()
        self.app.pump()

    def keycode(self, name):
        return self.server.keysym_to_keycode(XK.string_to_keysym(name))

    def pick(self):
        self.app.pick.invoke()
        self.press("F6")
        self.app.pick.invoke()

    def test_capture_preview_then_run_and_pause_with_stop(self):
        self.pick()
        self.app.preview.invoke()
        self.app.pump()
        self.assertFalse(self.buttons())
        self.app.rounds.set("0")
        self.app.start.invoke()
        self.app.pump()
        self.assertEqual(self.buttons(), [(X.ButtonPress, self.child.id, 1, 5, 7),
                                          (X.ButtonRelease, self.child.id, 1, 5, 7)])
        self.app.pause.invoke()
        self.assertTrue(self.app.pause.instate(["!disabled"]))
        self.press("F9")
        self.assertTrue(self.app.start.instate(["!disabled"]))
        self.assertTrue(self.backend.arm(picking=False))

    def test_multiple_capture_reorder_edit_remove(self):
        self.app.pick.invoke()
        self.press("F6")
        self.root.warp_pointer(60, 70)
        self.server.sync()
        self.press("F6")
        self.app.pick.invoke()
        self.app.up.invoke()
        self.app.wait.set("125")
        self.app.right.set(True)
        self.app.apply.invoke()
        self.assertEqual(len(self.app.steps), 2)
        self.assertEqual(self.app.steps[0].wait, 125)
        self.app.start.invoke()
        self.app.pump()
        self.assertEqual(self.buttons(), [(X.ButtonPress, self.child.id, 3, 10, 10),
                                          (X.ButtonRelease, self.child.id, 3, 10, 10)])
        self.app.stop.invoke()
        self.app.remove.invoke()
        self.assertEqual(len(self.app.steps), 1)
        self.app.clear.invoke()
        self.assertFalse(self.app.steps)

    def test_f9_conflict_or_target_change_blocks_run(self):
        self.pick()
        self.assertEqual(len(self.app.steps), 1)
        self.assertTrue(self.backend.arm(picking=False))
        self.app.start.invoke()
        self.app.pump()
        self.assertFalse(self.buttons())
        self.assertTrue(self.app.start.instate(["!disabled"]))
        self.backend.disarm()
        self.top.destroy()
        self.server.sync()
        self.app.start.invoke()
        self.app.pump()
        self.assertTrue(self.app.start.instate(["!disabled"]))
        self.assertTrue(self.backend.arm(picking=True))

    def test_explicit_wayland_session_refused(self):
        from pointrunner import supported
        self.assertFalse(supported({"DISPLAY": ":1", "XDG_SESSION_TYPE": "wayland"}))
        self.assertFalse(supported({"DISPLAY": ":1", "WAYLAND_DISPLAY": "wayland-0"}))
        self.assertFalse(supported({}))
        self.assertTrue(supported({"DISPLAY": ":1", "XDG_SESSION_TYPE": "x11"}))

    def test_edited_values_must_be_applied_before_start(self):
        self.pick()
        self.app.right.set(True)
        self.app.start.invoke()
        self.app.pump()
        self.assertFalse(self.buttons())
        self.app.apply.invoke()
        self.app.start.invoke()
        self.assertEqual([e[2] for e in self.buttons()], [3, 3])

    def test_bound_tk_widget_receives_real_synthetic_pair(self):
        import tkinter as tk
        target = tk.Toplevel(self.app.root)
        target.geometry("150x80+20+20")
        button = tk.Button(target, text="hello")
        button.pack(expand=True, fill="both")
        received = []
        button.bind("<ButtonPress-1>", lambda e: received.append(("down", e.send_event)))
        button.bind("<ButtonRelease-1>", lambda e: received.append(("up", e.send_event)))
        target.update()
        self.root.warp_pointer(75, 47)
        self.server.sync()
        self.pick()
        self.app.start.invoke()
        target.update()
        self.assertEqual(received, [("down", True), ("up", True)])

    def test_check_is_read_only_and_returns_without_event_loop(self):
        import subprocess
        import sys
        script = str(Path(__file__).with_name("pointrunner.py"))
        try:
            result = subprocess.run([sys.executable, "-B", script, "--check"],
                                    capture_output=True, text=True, timeout=5)
        except subprocess.TimeoutExpired:
            self.fail("Display probe did not exit")
        self.assertEqual(result.returncode, 0)
        self.assertIn("X11", result.stdout)
        self.assertTrue(self.backend.arm(picking=True))
        self.assertFalse(self.buttons())

    def test_tk_event_loop_stops_at_round_limit_and_releases_keys(self):
        self.pick()
        self.app.wait.set("100")
        self.app.apply.invoke()
        self.app.rounds.set("2")
        self.app.start.invoke()
        self.app.root.after(500, self.app.root.quit)
        self.app.root.mainloop()
        self.assertEqual([e[0] for e in self.buttons()], [
            X.ButtonPress, X.ButtonRelease, X.ButtonPress, X.ButtonRelease])
        self.assertTrue(self.backend.arm(picking=True))

    def test_stale_later_step_blocks_entire_start(self):
        child = self.top.create_window(140, 40, 80, 50, 0, X.CopyFromParent,
                                       event_mask=self.mask)
        child.map()
        self.server.sync()
        self.pick()
        self.root.warp_pointer(155, 67)
        self.server.sync()
        self.pick()
        self.assertEqual(len(self.app.steps), 2)
        child.destroy()
        self.server.sync()
        self.app.start.invoke()
        self.assertFalse(self.buttons())
        self.assertTrue(self.backend.arm(picking=True))
