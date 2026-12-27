"""Window-relative X11 events. No pointer movement or focus changes."""

from dataclasses import dataclass

from Xlib import X, XK, Xatom, display, error
from Xlib.protocol import event


class UnsafeTarget(Exception):
    """A binding cannot be verified. Stop rather than falling back to global input."""


@dataclass(frozen=True)
class Point:
    client: object
    x: int
    y: int
    size: tuple
    child: object
    offset: tuple
    child_size: tuple


def dimensions(window):
    info = window.get_geometry()
    return info.width, info.height


def locate(client, x, y):
    """Find the innermost mapped child even when a different app covers this one."""
    size = dimensions(client)
    window = client
    for _ in range(64):
        coords = window.translate_coords(client, x, y)
        if not coords.same_screen:
            raise UnsafeTarget
        if not coords.child:
            break
        window = coords.child
    else:
        raise UnsafeTarget
    if window.get_attributes().map_state != X.IsViewable:
        raise UnsafeTarget
    w, h = dimensions(window)
    if not (0 <= x < size[0] and 0 <= y < size[1] and
            0 <= coords.x < w and 0 <= coords.y < h):
        raise UnsafeTarget
    return Point(client, x, y, size, window, (coords.x, coords.y), (w, h))


class Client:
    def __init__(self):
        self.display = display.Display()
        self.root = self.display.screen().root
        self.bound = None
        self.destroyed = set()
        self.grabs = []
        self.presses = []

    def capture(self, own_id=None):
        try:
            pointer = self.root.query_pointer()
            node = pointer.child
            client = None
            for _ in range(64):
                if not node:
                    break
                if node.id == own_id:
                    raise UnsafeTarget
                if not client and node.get_property(Xatom.WM_CLASS, X.AnyPropertyType, 0, 1):
                    client = node
                node = node.translate_coords(self.root, pointer.root_x, pointer.root_y).child
            else:
                raise UnsafeTarget
            if not client or (self.bound and client != self.bound):
                raise UnsafeTarget
            xy = client.translate_coords(self.root, pointer.root_x, pointer.root_y)
            point = locate(client, xy.x, xy.y)
            for window in (client, point.child):
                window.change_attributes(event_mask=X.StructureNotifyMask)
            self.display.sync()
            self._read_events()
            if self.destroyed.intersection((client.id, point.child.id)):
                raise UnsafeTarget
            self.bound = client
            return point
        except error.XError as exc:
            raise UnsafeTarget from exc

    def validate(self, target):
        if target.client != self.bound:
            raise UnsafeTarget
        try:
            if locate(self.bound, target.x, target.y) != target:
                raise UnsafeTarget
            screen = self.root.translate_coords(self.bound, target.x, target.y)
            self._read_events()
            if self.destroyed.intersection((self.bound.id, target.child.id)) or "F9" in self.presses:
                raise UnsafeTarget
            return screen
        except error.XError as exc:
            raise UnsafeTarget from exc

    def send(self, target, button):
        if button not in (1, 3):
            raise UnsafeTarget
        screen = self.validate(target)
        try:
            fields = dict(time=X.CurrentTime, root=self.root, window=target.child,
                          child=X.NONE, detail=button, same_screen=True,
                          root_x=screen.x, root_y=screen.y,
                          event_x=target.offset[0], event_y=target.offset[1])
            state = X.Button1Mask if button == 1 else X.Button3Mask
            errors = error.CatchError()
            # A zero mask and no propagation address only the owning X client.
            target.child.send_event(event.ButtonPress(state=0, **fields), onerror=errors)
            target.child.send_event(event.ButtonRelease(state=state, **fields), onerror=errors)
            self.display.sync()
            if errors.get_error():
                raise UnsafeTarget
        except error.XError as exc:
            raise UnsafeTarget from exc

    def close(self):
        self.display.close()

    def arm(self, picking):
        """Grab only plain keys, including lock-key variants. Roll back on conflict."""
        self.disarm()
        num = self.display.keysym_to_keycode(XK.XK_Num_Lock)
        modifiers = {0, X.LockMask}
        for i, mapping in enumerate(self.display.get_modifier_mapping()):
            if num and num in mapping:
                modifiers.update((1 << i, (1 << i) | X.LockMask))
        for name in (("F9", "F6") if picking else ("F9",)):
            code = self.display.keysym_to_keycode(XK.string_to_keysym(name))
            if not code:
                self.disarm()
                return False
            conflict = error.CatchError()
            for mask in modifiers:
                self.root.grab_key(code, mask, False, X.GrabModeAsync, X.GrabModeAsync,
                                   onerror=conflict)
                self.grabs.append((name, code, mask))
            self.display.sync()
            if conflict.get_error():
                self.disarm()
                return False
        return True

    def _read_events(self):
        while self.display.pending_events():
            msg = self.display.next_event()
            if msg.type == X.DestroyNotify:
                self.destroyed.add(msg.window.id)
            elif msg.type == X.KeyPress and not msg.send_event:
                for name, code, _ in self.grabs:
                    if code == msg.detail:
                        self.presses.append(name)
                        break

    def keys(self):
        self._read_events()
        pressed, self.presses = self.presses, []
        return pressed

    def disarm(self):
        for _, code, mask in self.grabs:
            self.root.ungrab_key(code, mask)
        self.grabs.clear()
        self.display.sync()
        self.keys()
