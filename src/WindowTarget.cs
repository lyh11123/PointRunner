using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PointRunner
{
    // Bound once. Never search for a replacement by title, application name or position.
    public sealed class WindowTarget
    {
        const uint GA_ROOT = 2, PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        const uint LeftDown = 0x201, LeftUp = 0x202, LeftDouble = 0x203,
            RightDown = 0x204, RightUp = 0x205;
        const int DWMWA_CLOAKED = 14, TitleLimit = 4096;
        const string Gone = "目标窗口已关闭或被替换，请重新选择窗口。";
        const string InvalidPoint = "请在目标窗口的客户区内选点，避开标题栏和边框。";
        const string BadControl = "无法确认点击位置的控件，请检查控件是否可见、可用且属于目标应用。";

        readonly IntPtr root;
        internal bool SameWindow(WindowTarget other) { return other != null && root == other.root; }
        readonly uint processId, threadId;
        readonly string className, title;
        public string AppName { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }

        WindowTarget(IntPtr handle)
        {
            root = handle;
            threadId = GetWindowThreadProcessId(root, out processId);
            if (threadId == 0 || processId == 0 || processId == GetCurrentProcessId())
                throw new InvalidOperationException("请将鼠标移到其他应用的窗口内。");
            className = ClassOf(root);
            if (root == GetDesktopWindow() || root == GetShellWindow() ||
                String.IsNullOrEmpty(className) || className == "Progman" || className == "WorkerW" ||
                className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd" || className == "#32768")
                throw new InvalidOperationException("不能选择桌面、任务栏或弹出菜单。");

            using (SafeProcessHandle handleToApp = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId))
            {
                int capacity = 32768;
                StringBuilder path = new StringBuilder(capacity);
                if (handleToApp.IsInvalid || !QueryFullProcessImageName(handleToApp, 0, path, ref capacity))
                    throw new InvalidOperationException("无法确认目标应用，请检查窗口权限。");
                AppName = Path.GetFileNameWithoutExtension(path.ToString());
            }
            // Keep the title private and in memory only. Never put it in a plan or diagnostic.
            title = ReadTitle(TitleLimit + 2);
            if (title == null)
                throw new InvalidOperationException("无法确认目标窗口的标题。");
            Rect bounds;
            if (!GetClientRect(root, out bounds) || bounds.Right <= 0 || bounds.Bottom <= 0)
                throw new InvalidOperationException("目标窗口没有可用的客户区。");
            Width = bounds.Right;
            Height = bounds.Bottom;
            BindWeixinChildren();
        }

        public static WindowTarget Pick()
        {
            return PickAt(CursorPoint(), IntPtr.Zero);
        }

        internal static WindowTarget PickAt(int x, int y)
        {
            return PickAt(new Point(x, y), IntPtr.Zero);
        }

        // Tests can insist on a known test window before any information is read.
        internal static WindowTarget PickAt(Point screen, IntPtr expectedRoot)
        {
            IntPtr handle = RootAt(screen);
            if (handle == IntPtr.Zero || (expectedRoot != IntPtr.Zero && handle != expectedRoot))
                throw new InvalidOperationException("请把鼠标移到要选择的窗口内。");
            WindowTarget target = new WindowTarget(handle);
            target.ScreenPoint(screen, false);
            return target;
        }

        static Point CursorPoint()
        {
            Point screen;
            if (!GetCursorPos(out screen))
                throw new InvalidOperationException("无法获取鼠标位置。");
            return screen;
        }

        static IntPtr RootAt(Point screen)
        {
            return GetAncestor(WindowFromPoint(screen), GA_ROOT);
        }

        static string ClassOf(IntPtr hwnd)
        {
            StringBuilder buffer = new StringBuilder(256);
            return GetClassName(hwnd, buffer, buffer.Capacity) == 0 ? null : buffer.ToString();
        }

        string ReadTitle(int capacity)
        {
            StringBuilder buffer = new StringBuilder(capacity);
            SetLastError(0);
            int count = GetWindowText(root, buffer, capacity);
            if ((count == 0 && Marshal.GetLastWin32Error() != 0) || count >= capacity - 1)
                return null;
            return buffer.ToString();
        }

        bool SameRoot()
        {
            uint owner;
            return GetWindowThreadProcessId(root, out owner) == threadId && owner == processId &&
                GetAncestor(root, GA_ROOT) == root && ClassOf(root) == className;
        }

        public string Check()
        {
            if (!SameRoot()) return Gone;
            if (IsIconic(root)) return "目标窗口已最小化，请还原后继续。";
            int cloaked;
            if (DwmGetWindowAttribute(root, DWMWA_CLOAKED, out cloaked, sizeof(int)) != 0)
                return "无法确认目标窗口的显示状态，请重新选择窗口。";
            if (!IsWindowVisible(root) || cloaked != 0)
                return "目标窗口已隐藏，请恢复显示后继续。";
            if (!IsWindowEnabled(root)) return "目标窗口暂不可用，请先处理弹出的对话框。";
            if (IsHungAppWindow(root)) return "目标窗口未响应，请稍后继续。";
            Rect bounds;
            if (!GetClientRect(root, out bounds)) return Gone;
            if (bounds.Right != Width || bounds.Bottom != Height)
                return "目标窗口客户区大小已改变，请恢复到 " + Width + " × " + Height + " 后继续。";
            if (ReadTitle(title.Length + 2) != title)
                return "目标窗口标题已改变，请恢复原页面或重新选择窗口。";
            return null;
        }

        public bool Contains(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public Point CapturePoint()
        {
            return CaptureAt(CursorPoint());
        }

        internal Point CaptureAt(int x, int y)
        {
            return CaptureAt(new Point(x, y));
        }

        internal Point CaptureAt(Point screen)
        {
            return ScreenPoint(screen, true);
        }

        Point ScreenPoint(Point screen, bool recording)
        {
            if (RootAt(screen) != root)
                throw new InvalidOperationException("请把鼠标移到已选窗口内，并确保取点位置没有被遮挡。");
            Point client = ToClient(screen.X, screen.Y);
            IntPtr child;
            Point local;
            if(recording) Resolve(client, out child, out local);
            if (RootAt(screen) != root || Map(root, IntPtr.Zero, client) != screen)
                throw new InvalidOperationException("取点时窗口位置发生变化，请重新取点。");
            return client;
        }

        // Converting saved screen coordinates must work even with the editor in front.
        public Point ToClient(int x, int y)
        {
            string error = Check();
            if (error != null) throw new InvalidOperationException(error);
            Point p = Map(IntPtr.Zero, root, new Point(x, y));
            if (!Contains(p.X, p.Y)) throw new InvalidOperationException(InvalidPoint);
            return p;
        }

        static Point Map(IntPtr from, IntPtr to, Point point)
        {
            SetLastError(0);
            if (MapWindowPoints(from, to, ref point, 1) == 0 && Marshal.GetLastWin32Error() != 0)
                throw new TargetUnavailableException(BadControl);
            return point;
        }

        // Weixin 4 uses a Qt host plus a separate, embedded Radium renderer.
        // Never accept an arbitrary process just because it is a descendant HWND.
        const string WidgetClass = "Chrome_WidgetWin_0", RendererClass = "Chrome_RenderWidgetHostHWND";
        const uint ParentWindow = 1, SkipTransparent = 4;
        const int ExStyle = -20, Transparent = 0x20;
        sealed class Peer
        {
            public uint Pid, Thread;
            public IntPtr Parent;
            public string Class;
        }
        readonly Dictionary<IntPtr, Peer> peers = new Dictionary<IntPtr, Peer>();

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct ProcessEntry
        {
            public uint Size, Usage, Id;
            public UIntPtr Heap;
            public uint Module, Threads, ParentId;
            public int Priority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string File;
        }
        [DllImport("kernel32.dll")] static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Process32FirstW(SafeFileHandle s, ref ProcessEntry e);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Process32NextW(SafeFileHandle s, ref ProcessEntry e);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr previous,string cls,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowLong(IntPtr h,int index);

        bool VerifiedHelper(uint pid)
        {
            using (var app = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid))
            {
                int size=32768;
                var b=new StringBuilder(size);
                if(app.IsInvalid || !QueryFullProcessImageName(app,0,b,ref size))return false;
                string expected=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Tencent\xwechat\xplugin\plugins\RadiumWMPF\WeChatAppEx.exe");
                if(!String.Equals(b.ToString(),expected,StringComparison.OrdinalIgnoreCase))return false;
            }
            // Verify the parent once at bind time. Only the exact handles existing
            // at that moment may be used. No searching by name during playback.
            using(var snap=CreateToolhelp32Snapshot(2,0))
            {
                ProcessEntry p = new ProcessEntry();
                p.Size=(uint)Marshal.SizeOf(typeof(ProcessEntry));
                if(snap.IsInvalid || !Process32FirstW(snap,ref p))return false;
                do {
                    if(p.Id==pid)return p.ParentId==processId;
                } while(Process32NextW(snap,ref p));
            }
            return false;
        }

        void BindWeixinChildren()
        {
            if(!String.Equals(AppName,"Weixin",StringComparison.OrdinalIgnoreCase) ||
               !className.StartsWith("Qt",StringComparison.Ordinal) ||
               !className.EndsWith("QWindowIcon",StringComparison.Ordinal))return;
            IntPtr panel=IntPtr.Zero;
            var trusted=new HashSet<uint>();
            for(int i=0;i<64;i++){
                panel=FindWindowEx(root,panel,WidgetClass,null);
                if(panel==IntPtr.Zero)break;
                uint id;
                uint thread=GetWindowThreadProcessId(panel,out id);
                if(thread==0 || GetAncestor(panel,GA_ROOT)!=root || GetAncestor(panel,ParentWindow)!=root ||
                   !IsWindowVisible(panel) || !IsWindowEnabled(panel))continue;
                if(!trusted.Contains(id) && !VerifiedHelper(id))continue;
                trusted.Add(id);
                peers[panel]=new Peer{Pid=id,Thread=thread,Parent=root,Class=WidgetClass};
                IntPtr child=IntPtr.Zero;
                for(int j=0;j<64;j++){
                    child=FindWindowEx(panel,child,RendererClass,null);
                    if(child==IntPtr.Zero)break;
                    uint renderPid;
                    uint tid=GetWindowThreadProcessId(child,out renderPid);
                    if(tid!=0 && renderPid==id && GetAncestor(child,GA_ROOT)==root &&
                       GetAncestor(child,ParentWindow)==panel && IsWindowVisible(child) && IsWindowEnabled(child))
                        peers[child]=new Peer{Pid=id,Thread=tid,Parent=panel,Class=RendererClass};
                }
            }
        }
        bool PeerMatches(IntPtr child,uint id,uint tid)
        {
            Peer p;
            if(!peers.TryGetValue(child,out p) || id!=p.Pid || tid!=p.Thread ||
               p.Parent!=GetAncestor(child,ParentWindow) || ClassOf(child)!=p.Class)return false;
            if(p.Parent==root)return p.Class==WidgetClass;
            uint owner;
            uint thread=GetWindowThreadProcessId(p.Parent,out owner);
            Peer panel;
            return peers.TryGetValue(p.Parent,out panel) && panel.Parent==root && owner==id &&
                   panel.Pid==owner && thread==panel.Thread && GetAncestor(p.Parent,ParentWindow)==root &&
                   ClassOf(p.Parent)==WidgetClass;
        }

        bool ValidChild(IntPtr hwnd, bool release=false)
        {
            uint pid;
            uint thread=GetWindowThreadProcessId(hwnd,out pid);
            return hwnd!=IntPtr.Zero && thread!=0 && GetAncestor(hwnd,GA_ROOT)==root &&
                (pid==processId || PeerMatches(hwnd,pid,thread)) &&
                (release || (IsWindowVisible(hwnd) && IsWindowEnabled(hwnd)));
        }

        static IntPtr BelowPaintLayer(IntPtr parent, IntPtr layer, Point local)
        {
            // SkipTransparent skips every transparent sibling. Only the paint
            // layer is known to be safe to skip at this point.
            IntPtr candidate = ChildWindowFromPointEx(parent, local, SkipTransparent);
            Point screen = Map(parent, IntPtr.Zero, local);
            IntPtr sibling = layer;
            for (int i = 0; i < 64; i++)
            {
                sibling = FindWindowEx(parent, sibling, null, null);
                if (sibling == candidate || (sibling == IntPtr.Zero && candidate == parent))
                    return candidate;
                Rect bounds;
                if (sibling == IntPtr.Zero || !GetWindowRect(sibling, out bounds) ||
                    (screen.X >= bounds.Left && screen.X < bounds.Right &&
                     screen.Y >= bounds.Top && screen.Y < bounds.Bottom))
                    break;
            }
            throw new TargetUnavailableException(BadControl);
        }

        void Resolve(Point point, out IntPtr hwnd, out Point local)
        {
            hwnd=root;local=point;
            for(int depth=0;depth<64;depth++){
                IntPtr child=ChildWindowFromPointEx(hwnd,local,0);
                if(child==hwnd)return;
                // Ignore only the known click-through paint layer. The real
                // Chromium renderer also has WS_EX_TRANSPARENT and needs input.
                if(child!=IntPtr.Zero && ClassOf(child)=="MMUIRenderSubWindowHW" &&
                   (GetWindowLong(child,ExStyle)&Transparent)!=0 && ValidChild(child)){
                    child=BelowPaintLayer(hwnd,child,local);
                    if(child==hwnd)return;
                }
                if(child==IntPtr.Zero)
                    throw new TargetUnavailableException("位置在控件边框外，请把鼠标移到内容区内。");
                if(!ValidChild(child)){
                    if(!IsWindowVisible(child)||!IsWindowEnabled(child))
                        throw new TargetUnavailableException("该位置的控件已隐藏或不可用，请换一个可操作的位置。");
                    throw new TargetUnavailableException("此处的子窗口未通过归属检查，可能已更换。请重新绑定目标窗口。");
                }
                local=Map(hwnd,child,local);
                hwnd=child;
            }
            throw new TargetUnavailableException(BadControl);
        }

        // The editor is per-monitor aware. The receiving HWND may use scaled logical pixels.
        static IntPtr Pack(IntPtr hwnd, Point local)
        {
            // Map both corners in one operation so moving the window cannot change the delta.
            Rect pair = new Rect { Right = local.X, Bottom = local.Y };
            SetLastError(0);
            if (MapWindowPoints(hwnd, IntPtr.Zero, ref pair, 2) == 0 && Marshal.GetLastWin32Error() != 0)
                throw new TargetUnavailableException(BadControl);
            Point origin = new Point(pair.Left, pair.Top);
            Point screen = new Point(pair.Right, pair.Bottom);
            if (!PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref origin) ||
                !PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref screen))
                throw new TargetUnavailableException("无法确认目标窗口的显示缩放。");
            int x = screen.X - origin.X, y = screen.Y - origin.Y;
            if (x < 0 || x > Int16.MaxValue || y < 0 || y > Int16.MaxValue)
                throw new TargetUnavailableException("点击位置超出窗口消息的坐标范围。");
            return new IntPtr(x | (y << 16));
        }

        public void Post(ClickStep s)
        {
            if (s == null || s.Button < 0 || s.Button > 2 || !Contains(s.X, s.Y))
                throw new InvalidOperationException("点击方式或窗口坐标无效。");
            int sent = 0;
            try
            {
                Point point = new Point(s.X, s.Y);
                IntPtr recipient = IntPtr.Zero;
                for (int press = 0; press < (s.Button == 2 ? 2 : 1); press++)
                {
                    string error = Check();
                    if (error != null) throw new TargetUnavailableException(error);
                    IntPtr hwnd;
                    Point local;
                    Resolve(point, out hwnd, out local);
                    if (press != 0 && hwnd != recipient)
                        throw new TargetUnavailableException(BadControl);
                    recipient = hwnd;
                    IntPtr coords = Pack(hwnd, local);
                    bool right = s.Button == 1;
                    SendPart(hwnd, right ? RightDown : press == 0 ? LeftDown : LeftDouble,
                        right ? 2 : 1, coords);
                    sent++;
                    // Always pair UP with the original recipient, even if DOWN changed the layout.
                    SendPart(hwnd, right ? RightUp : LeftUp, 0, coords);
                    sent++;
                }
            }
            catch (TargetUnavailableException ex)
            {
                if (sent == 0) throw;
                throw new InvalidOperationException("仅发送了部分点击消息，已停止以免重复点击。" + ex.Message, ex);
            }
        }

        void SendPart(IntPtr hwnd, uint message, int keys, IntPtr coords)
        {
            if (!SameRoot() || !ValidChild(hwnd, message == LeftUp || message == RightUp))
                throw new TargetUnavailableException(BadControl);
            if (!PostMessage(hwnd, message, new IntPtr(keys), coords))
                throw new TargetUnavailableException("系统未接受窗口消息，请检查目标应用的权限及响应状态。");
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern void SetLastError(uint error);
        [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, StringBuilder path, ref int size);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hwnd, StringBuilder buffer, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern int GetWindowText(IntPtr hwnd, StringBuilder buffer, int capacity);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr parent, Point local, uint flags);
        [DllImport("user32.dll", SetLastError = true)]
        static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Point point, uint count);
        [DllImport("user32.dll", SetLastError = true)]
        static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Rect pair, uint count);
        [DllImport("user32.dll")] static extern bool PhysicalToLogicalPointForPerMonitorDPI(IntPtr hwnd, ref Point point);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr keys, IntPtr coords);
    }
}
