using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using PointRunner;

// Compile with src\Engine.cs, src\WindowTarget.cs and src\app.manifest.
// Run hidden, redirect stdout to see the results. No synthetic global input.
static class WindowTests
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
    static readonly StringBuilder messages = new StringBuilder();
    static bool activated;
    static Process client;
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr CreateWindowEx(int ex,string cls,string label,int style,int x,int y,int w,int h,IntPtr parent,IntPtr id,IntPtr mod,IntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr target,int msg,IntPtr w,IntPtr l);

    // Consume the messages directly. Default click handlers are allowed to bring
    // their own window to the front, which must never happen during testing.
    static bool Record(string recipient, ref Message m)
    {
        if (m.Msg < 0x201 || m.Msg > 0x206) return false;
        int xy = m.LParam.ToInt32();
        messages.AppendFormat("{0}:{1:X}:{2}:{3},{4}|", recipient, m.Msg, m.WParam.ToInt32(), xy & 65535, xy >> 16);
        return true;
    }

    sealed class Surface : Form
    {
        readonly string id;
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000; return p; }
        }
        protected override void WndProc(ref Message m)
        {
            if (!Record(id, ref m)) base.WndProc(ref m);
        }
        public Surface(string id, Point location)
        {
            this.id = id;
            Text = "PointRunnerTest";
            ShowInTaskbar = false;
            TopMost = true;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = new Rectangle(location, new Size(160, 90));
            Activated += delegate { if (GetForegroundWindow() == Handle) activated = true; };
        }
    }

    sealed class Child : Panel
    {
        protected override void WndProc(ref Message m)
        {
            if (!Record(Name, ref m)) base.WndProc(ref m);
        }
    }

    static void Serve()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        Point location = new Point(area.Left + 18, area.Bottom - 126);
        Surface form = new Surface("root", location);
        using (Surface cover = new Surface("cover", location))
        try
        {
            Child parent = new Child { Name = "parent", Bounds = new Rectangle(10, 10, 110, 70) };
            Child child = new Child { Name = "child", Bounds = new Rectangle(20, 10, 70, 45) };
            form.Controls.Add(parent);
            parent.Controls.Add(child);
            ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
            ShowWindow(form.Handle, 4); // First call may use STARTUPINFO
            ShowWindow(parent.Handle, 4);
            ShowWindow(child.Handle, 4);
            Application.DoEvents();
            Point p = form.PointToScreen(new Point(40, 35));
            Console.WriteLine("{0} {1} {2}", form.Handle.ToInt64(), p.X, p.Y);
            IntPtr box=IntPtr.Zero;
            string line;
            while ((line = Console.ReadLine()) != null && line != "exit")
            {
                Application.DoEvents();
                switch (line)
                {
                    case "events": break;
                    case "checkbox":
                        box=CreateWindowEx(0,"BUTTON","",0x50000003,122,20,32,26,form.Handle,new IntPtr(634),IntPtr.Zero,IntPtr.Zero);
                        if(box==IntPtr.Zero)throw new Exception("control missing");
                        break;
                    case "state":
                        messages.Append(SendMessage(box,0xF0,IntPtr.Zero,IntPtr.Zero).ToInt32());
                        break;
                    case "handle": messages.Append(form.Handle.ToInt64()); break;
                    case "coverHandle": messages.Append(cover.Handle.ToInt64()); break;
                    case "removeCover": ShowWindow(cover.Handle, 0); break;
                    case "cover": ShowWindow(cover.Handle, 4); break;
                    case "move": form.Left += 12; break;
                    case "disable": child.Enabled = false; break;
                    case "enable": child.Enabled = true; break;
                    case "disableRoot": form.Enabled = false; break;
                    case "enableRoot": form.Enabled = true; break;
                    case "border": child.BorderStyle = BorderStyle.FixedSingle; break;
                    case "hideChild": ShowWindow(child.Handle, 0); break;
                    case "showChild": ShowWindow(child.Handle, 4); break;
                    case "resize": form.Width += 2; break;
                    case "restoreSize": form.Width -= 2; break;
                    case "rename": form.Text += "X"; break;
                    case "restoreName": form.Text = "PointRunnerTest"; break;
                    case "hide": ShowWindow(form.Handle, 0); break;
                    case "show": ShowWindow(form.Handle, 4); break;
                    case "min": ShowWindow(form.Handle, 7); break; // SW_SHOWMINNOACTIVE
                    case "restore": ShowWindow(form.Handle, 4); break;
                    case "replace":
                        form.Dispose();
                        form = new Surface("new", location);
                        ShowWindow(form.Handle, 4);
                        break;
                    default: throw new Exception("Unknown test command");
                }
                Application.DoEvents();
                if (activated || GetForegroundWindow() == form.Handle || GetForegroundWindow() == cover.Handle)
                    throw new Exception("Focus event " + activated + " foreground " + (GetForegroundWindow() == form.Handle) + " cover " + (GetForegroundWindow() == cover.Handle));
                Console.WriteLine("ok" + messages);
                messages.Clear();
            }
        }
        finally { form.Dispose(); }
    }

    static void Assert(bool pass, string what)
    {
        if (!pass) throw new Exception(what);
    }

    static void Command(string command, string expected = "")
    {
        client.StandardInput.WriteLine(command);
        string actual = client.StandardOutput.ReadLine();
        Assert(actual == "ok" + expected, "Unexpected response for " + command + " " + actual);
    }

    static void Reject(Action a, string what, bool retryable = false)
    {
        try { a(); }
        catch (InvalidOperationException e)
        {
            Assert(!retryable || e is TargetUnavailableException, what + " should be retryable");
            return;
        }
        throw new Exception("Expected rejection " + what);
    }

    static void Test()
    {
        string[] data = client.StandardOutput.ReadLine().Split(' ');
        IntPtr expectedRoot = new IntPtr(Int64.Parse(data[0]));
        Point p = new Point(Int32.Parse(data[1]), Int32.Parse(data[2]));
        WindowTarget t = WindowTarget.PickAt(p, expectedRoot);
        Assert(t.Width == 160 && t.Height == 90 && t.Check() == null, "target dimensions");
        Assert(t.AppName == Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location), "app identity");
        Assert(t.Contains(0, 0) && t.Contains(159, 89) && !t.Contains(-1, 1) &&
            !t.Contains(160, 88) && !t.Contains(10, 90), "edges");
        Assert(t.CaptureAt(p.X, p.Y) == new Point(40, 35), "capture");
        Command("cover");
        Reject(delegate { t.CaptureAt(p); }, "covered capture");
        Assert(t.ToClient(p.X, p.Y) == new Point(40, 35), "covered conversion");
        Reject(delegate { t.ToClient(p.X - 41, p.Y); }, "outside");
        Command("move");
        Assert(t.ToClient(p.X, p.Y) == new Point(28, 35), "moved conversion");
        ClickStep step = new ClickStep { X = 40, Y = 35 };
        t.Post(step);
        step.Button = 1;
        t.Post(step);
        step.Button = 2;
        t.Post(step);
        t.Post(new ClickStep { X = 11, Y = 12 });
        t.Post(new ClickStep { X = 151, Y = 83 });
        t.Post(new ClickStep { X = 0, Y = 0 });
        Command("events", "child:201:1:10,15|child:202:0:10,15|child:204:2:10,15|child:205:0:10,15|" +
            "child:201:1:10,15|child:202:0:10,15|child:203:1:10,15|child:202:0:10,15|" +
            "parent:201:1:1,2|parent:202:0:1,2|root:201:1:151,83|root:202:0:151,83|" +
            "root:201:1:0,0|root:202:0:0,0|");
        string[] states = { "disable", "enable", "hideChild", "showChild", "resize", "restoreSize",
            "rename", "restoreName", "disableRoot", "enableRoot", "hide", "show", "min", "restore" };
        for (int i = 0; i < states.Length; i += 2)
        {
            Command(states[i]);
            if (i >= 4) Assert(t.Check() != null, "Check " + states[i]);
            Reject(delegate { t.Post(step); }, states[i], true);
            Command(states[i+1]);
            Assert(t.Check() == null, states[i+1] + " " + t.Check());
        }
        Command("border");
        Reject(delegate { t.Post(new ClickStep { X = 30, Y = 35 }); }, "child border", true);
        Command("checkbox");
        Command("state","0");
        // On a shared interactive desktop wait for a short idle period before
        // measuring. The action and both assertions below still run exactly once.
        Point saved=Cursor.Position;
        var idle=Stopwatch.StartNew();
        var timeout=Stopwatch.StartNew();
        while(idle.ElapsedMilliseconds<150){
            System.Threading.Thread.Sleep(10);
            Point sample=Cursor.Position;
            if(sample!=saved){saved=sample;idle.Restart();}
            Assert(timeout.ElapsedMilliseconds<10000,"desktop cursor is busy, retry when idle");
        }
        IntPtr initial=GetForegroundWindow();
        t.Post(new ClickStep { X = 129, Y = 32 });
        Command("state","1");
        Assert(saved==Cursor.Position, "cursor changed during native button action");
        Assert(initial==GetForegroundWindow(),"foreground changed during native button action");
        Console.WriteLine("PASS native checkbox toggled without cursor / foreground change");
        Command("replace");
        Assert(t.Check() != null, "same-title replacement");
        Reject(delegate { t.Post(step); }, "replacement", true);
        Command("events");
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "serve") { Serve(); return 0; }
            ProcessStartInfo start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "serve") {
                WindowStyle = ProcessWindowStyle.Hidden, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true
            };
            using (client = Process.Start(start))
            {
                try { Test(); }
                finally
                {
                    if (!client.HasExited) client.StandardInput.Close();
                    if (!client.WaitForExit(3000)) client.Kill();
                }
                Assert(client.ExitCode == 0, "target error");
            }
            Console.WriteLine("PASS background clicks, no activation, nested controls, guarded states, coordinate conversion");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL " + ex); return 1; }
    }
}
