using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PointRunner;

// Compile with src\Engine.cs, src\WindowTarget.cs and src\app.manifest.
// The target process owns the form and transparent layer. The driver owns
// the unrelated nested child. All HWNDs are created by this test.
static class WeixinLayersTests
{
    const int WS_EX_TRANSPARENT = 0x20, WS_CHILD_VISIBLE = 0x50000000;
    static readonly StringBuilder events = new StringBuilder();
    static readonly WindowProc NativeProc = Receive;
    static bool activated;

    delegate IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WindowClass
    {
        public uint style;
        public WindowProc proc;
        public int clsExtra, wndExtra;
        public IntPtr instance, icon, cursor, background, menu;
        public string name;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string module);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern ushort RegisterClass(ref WindowClass wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowEx(int ex, string cls, string title, int style, int x, int y,
        int width, int height, IntPtr parent, IntPtr id, IntPtr module, IntPtr param);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr DefWindowProc(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr hwnd, Point point, uint flags);

    static void Assert(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    static bool Record(string name, int msg, IntPtr w, IntPtr l)
    {
        if (msg < 0x201 || msg > 0x206) return false;
        int xy = l.ToInt32();
        events.AppendFormat("{0}:{1:X}:{2}:{3},{4}|", name, msg, w.ToInt32(), xy & 65535, xy >> 16);
        return true;
    }

    static IntPtr Receive(IntPtr hwnd, int msg, IntPtr w, IntPtr l)
    {
        if (Record("native", msg, w, l)) return IntPtr.Zero;
        return DefWindowProc(hwnd, msg, w, l);
    }

    static IntPtr Child(IntPtr parent, string name, int ex, int width)
    {
        var wc = new WindowClass { proc = NativeProc, instance = GetModuleHandle(null), name = name };
        if (RegisterClass(ref wc) == 0) throw new System.ComponentModel.Win32Exception();
        IntPtr handle = CreateWindowEx(ex, name, "", WS_CHILD_VISIBLE, 0, 0, width, 90,
            parent, IntPtr.Zero, wc.instance, IntPtr.Zero);
        if (handle == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        return handle;
    }

    sealed class Surface : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000; return p; }
        }
        protected override void WndProc(ref Message m)
        {
            if (!Record("root", m.Msg, m.WParam, m.LParam)) base.WndProc(ref m);
        }
    }

    sealed class Host : Panel
    {
        protected override void WndProc(ref Message m)
        {
            if (!Record("host", m.Msg, m.WParam, m.LParam)) base.WndProc(ref m);
        }
    }

    static void Serve()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        using (var form = new Surface {
            Text = "PointRunnerLayersTest", ShowInTaskbar = false, TopMost = true,
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
            AutoScaleMode = AutoScaleMode.None, Bounds = new Rectangle(area.Left + 18, area.Bottom - 126, 160, 90)
        })
        {
            var host = new Host { Bounds = new Rectangle(80, 0, 80, 90) };
            form.Controls.Add(host);
            IntPtr root = form.Handle;
            form.Activated += delegate { if (GetForegroundWindow() == root) activated = true; };
            ShowWindow(root, 4);
            ShowWindow(root, 4);
            ShowWindow(host.Handle, 4);
            IntPtr layer = Child(root, "MMUIRenderSubWindowHW", WS_EX_TRANSPARENT, 80);
            // Only the leftmost 24 pixels have a second transparent sibling below the paint layer.
            Child(root, "OtherTransparentControl", WS_EX_TRANSPARENT, 24);
            Application.DoEvents();
            Assert(ChildWindowFromPointEx(root, new Point(40, 35), 0) == layer, "Missing render layer");
            Assert(ChildWindowFromPointEx(root, new Point(12, 35), 0) == layer, "Wrong layer order");
            Point p = form.PointToScreen(new Point(40, 35));
            Console.WriteLine("{0} {1} {2} {3}", root.ToInt64(), host.Handle.ToInt64(), p.X, p.Y);

            // Pump synchronous window messages while the driver creates its child.
            ThreadPool.QueueUserWorkItem(delegate {
                Console.ReadLine();
                form.BeginInvoke(new Action(Application.ExitThread));
            });
            Application.Run();
            Application.DoEvents();
            Assert(!activated && GetForegroundWindow() != root, "Test window activated");
            Assert(events.ToString() == "root:201:1:40,35|root:202:0:40,35|", "Target events: " + events);
        }
    }

    static void Reject(Action action, string label)
    {
        try { action(); }
        catch (TargetUnavailableException) { return; }
        throw new Exception("Expected rejection of " + label);
    }

    static void Test(Process server)
    {
        string[] data = server.StandardOutput.ReadLine().Split(' ');
        IntPtr root = new IntPtr(Int64.Parse(data[0])), host = new IntPtr(Int64.Parse(data[1]));
        Point screen = new Point(Int32.Parse(data[2]), Int32.Parse(data[3]));
        uint pid;
        Assert(GetWindowThreadProcessId(host, out pid) != 0 && pid == server.Id, "Wrong test host");
        WindowTarget t = WindowTarget.PickAt(screen, root);
        Assert(t.CaptureAt(screen) == new Point(40, 35), "Capture through render layer");
        t.Post(new ClickStep { X = 40, Y = 35 });

        Reject(delegate { t.Post(new ClickStep { X = 12, Y = 35 }); }, "post through two transparent siblings");
        Reject(delegate { t.CaptureAt(screen.X - 28, screen.Y); }, "capture through two transparent siblings");

        IntPtr foreign = Child(host, "Chrome_WidgetWin_0", 0, 80);
        try
        {
            Point nested = new Point(screen.X + 80, screen.Y);
            Assert(WindowFromPoint(nested) == foreign, "Missing foreign child");
            Assert(t.Check() == null, "Root changed during setup");
            Reject(delegate { t.CaptureAt(nested); }, "foreign capture");
            Reject(delegate { t.Post(new ClickStep { X = 120, Y = 35 }); }, "foreign post");
            Application.DoEvents();
            Assert(events.Length == 0, "Foreign child received " + events);
        }
        finally { DestroyWindow(foreign); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "serve") { Serve(); return 0; }
            var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "serve") {
                WindowStyle = ProcessWindowStyle.Hidden, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true
            };
            using (Process server = Process.Start(start))
            {
                try { Test(server); }
                finally
                {
                    if (!server.HasExited) server.StandardInput.Close();
                    if (!server.WaitForExit(3000)) server.Kill();
                    if (server.HasExited && server.ExitCode != 0) Console.WriteLine(server.StandardOutput.ReadToEnd());
                }
                Assert(server.ExitCode == 0, "Target failed");
            }
            Console.WriteLine("PASS transparent render layer and foreign nested child isolation");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL " + ex); return 1; }
    }
}
