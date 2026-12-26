using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PointRunner
{
    public class ClickStep
    {
        public int X, Y, Button, Count = 1, IntervalMs = 100, AfterMs = 500, Group, Repeat = 1;
        public string Name = "";
    }

    public class Plan
    {
        public List<ClickStep> Steps = new List<ClickStep>();
        public int Rounds = 1;
        public bool Forever;
        public bool Background;
        public string TargetApp = "";
        public int ClientWidth, ClientHeight;
    }

    // Only signal this before any part of a gesture has been delivered.
    public class TargetUnavailableException : InvalidOperationException
    {
        public TargetUnavailableException(string message) : base(message) { }
    }

    public struct RunSnapshot
    {
        public long Sent;
        public DateTime LastSentLocal;
        public int RemainingMs;
        public int Round, Step;
    }

    // FIFO per destination. Never hold the lock while posting messages or waiting between steps.
    internal sealed class GestureQueue
    {
        private readonly LinkedList<object> waiting = new LinkedList<object>();

        internal bool Send(Func<bool> ready, Action post)
        {
            LinkedListNode<object> ticket;
            lock (waiting) ticket = waiting.AddLast(new object());
            try
            {
                lock (waiting)
                {
                    while (waiting.First != ticket)
                    {
                        if (!ready()) return false;
                        Monitor.Wait(waiting, 20);
                    }
                }
                if (!ready()) return false;
                post();
                return true;
            }
            finally
            {
                lock (waiting)
                {
                    waiting.Remove(ticket);
                    Monitor.PulseAll(waiting);
                }
            }
        }
    }

    public sealed class Engine
    {
        private readonly object gate = new object();
        private readonly Stopwatch activeTime = new Stopwatch();
        private RunSnapshot snapshot;
        private double waitDeadlineMs;
        private readonly Action<int, int, int, int> progress;
        private readonly Action<string> finished;
        // Publish the queue and recipient together when a paused task is rebound.
        private sealed class Route
        {
            public GestureQueue Queue;
            public Action<ClickStep> Send;
        }
        private volatile Route route;
        internal void BindWindow(GestureQueue queue, Action<ClickStep> send)
        {
            if (queue == null || send == null || useNativeMouse)
                throw new InvalidOperationException("后台任务缺少绑定窗口。");
            route = new Route { Queue = queue, Send = send };
        }
        private readonly bool useNativeMouse;
        private bool running, paused, stopping;

        public Engine(Action<int, int, int, int> progress, Action<string> finished,
            Action<ClickStep> fakeClick = null)
        {
            this.progress = progress;
            this.finished = finished;
            useNativeMouse = fakeClick == null;
            route = new Route { Send = fakeClick ?? NativeMouse.Click };
        }

        public bool Running { get { lock (gate) return running; } }
        public bool IsPaused { get { lock (gate) return paused; } }
        public Action<string> Blocked { get; set; }

        public RunSnapshot Snapshot
        {
            get
            {
                lock (gate)
                {
                    RunSnapshot result = snapshot;
                    result.RemainingMs = running && !stopping ? RemainingWaitMs() : 0;
                    return result;
                }
            }
        }

        public static string Validate(Plan plan, bool checkScreen)
        {
            if (plan == null || plan.Steps == null || plan.Steps.Count == 0)
                return "请先添加至少一个点击点。";
            if (plan.Rounds < 1 || plan.Rounds > 999999)
                return "总轮数应为 1 到 999999。";

            // Background coordinates are relative to the bound window's client area.
            checkScreen = checkScreen && !plan.Background;
            Screen[] screens = checkScreen ? Screen.AllScreens : null;
            HashSet<int> groups = new HashSet<int>();
            ClickStep previous = null;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                ClickStep step = plan.Steps[i];
                string at = "第 " + (i + 1) + " 个点";
                if (step == null) return at + "缺少点击设置。";
                if (step.Button < 0 || step.Button > 2)
                    return at + "的点击方式无效。";
                if (step.Count < 1 || step.Count > 999999)
                    return at + "的点击次数应为 1 到 999999。";
                if (step.IntervalMs < 1 || step.IntervalMs > 3600000)
                    return at + "的点击间隔应为 1 到 3600000 毫秒。";
                if (step.AfterMs < 0 || step.AfterMs > 3600000)
                    return at + "的后续等待应为 0 到 3600000 毫秒。";
                if (step.Group < 0 || (step.Group == 0 && step.Repeat != 1))
                    return at + "的局部循环设置无效。";
                if (step.Group > 0)
                {
                    if (step.Repeat < 2 || step.Repeat > 999999)
                        return at + "的局部循环次数应为 2 到 999999。";
                    if (previous != null && previous.Group == step.Group)
                    {
                        if (step.Repeat != previous.Repeat)
                            return at + "与同组其他点的局部循环次数不一致。";
                    }
                    else if (!groups.Add(step.Group))
                        return at + "所属的局部循环不连续。";
                }
                if (checkScreen && !Array.Exists(screens, s => s.Bounds.Contains(step.X, step.Y)))
                    return at + "的坐标 (" + step.X + ", " + step.Y + ") 不在当前屏幕内。";
                previous = step;
            }
            return null;
        }

        // The caller owns the plan snapshot. Callbacks run on the worker thread.
        public void Start(Plan plan)
        {
            lock (gate)
            {
                if (running) return;
                Thread worker = new Thread(delegate() { Run(plan); });
                worker.IsBackground = true;
                worker.Name = "PointRunner";
                paused = stopping = false;
                snapshot = new RunSnapshot();
                waitDeadlineMs = 0;
                activeTime.Restart();
                running = true;
                try { worker.Start(); }
                catch
                {
                    activeTime.Stop();
                    running = false;
                    throw;
                }
            }
        }

        public void Stop()
        {
            lock (gate)
            {
                if (!running) return;
                stopping = true;
                paused = false;
                Monitor.PulseAll(gate);
            }
        }

        public void Pause()
        {
            PauseIfRunning();
        }

        private bool PauseIfRunning()
        {
            lock (gate)
            {
                if (!running || stopping) return false;
                if (paused) return true;
                activeTime.Stop();
                paused = true;
                Monitor.PulseAll(gate);
                return true;
            }
        }

        public void Resume()
        {
            lock (gate)
            {
                if (!paused) return;
                paused = false;
                activeTime.Start();
                Monitor.PulseAll(gate);
            }
        }

        // Both the worker and the snapshot read the same deadline under gate.
        // The stopwatch counts only running time, even after multiple pauses.
        private int RemainingWaitMs()
        {
            double left = waitDeadlineMs - activeTime.Elapsed.TotalMilliseconds;
            return left > 0 ? (int)Math.Ceiling(left) : 0;
        }

        private bool Wait(int milliseconds)
        {
            lock (gate)
            {
                waitDeadlineMs = activeTime.Elapsed.TotalMilliseconds + milliseconds;
                while (!stopping)
                {
                    if (paused)
                        Monitor.Wait(gate);
                    else
                    {
                        int left = RemainingWaitMs();
                        if (left == 0) break;
                        Monitor.Wait(gate, left);
                    }
                }
                waitDeadlineMs = 0;
                return !stopping;
            }
        }

        private void Run(Plan plan)
        {
            string result;
            try
            {
                result = plan != null && plan.Background && useNativeMouse
                    ? "后台点击必须绑定目标窗口，已禁止使用系统鼠标。"
                    : Validate(plan, useNativeMouse);
                if (result == null) Execute(plan);
            }
            catch (TargetUnavailableException ex)
            {
                result = ex.Message;
            }
            catch (Exception ex)
            {
                result = "点击已中止。" + ex.Message;
            }
            lock (gate)
            {
                activeTime.Stop();
                if (stopping && result == null) result = "已停止";
                running = paused = false;
            }
            if (finished != null) finished(result);
        }

        private bool DeliverClick(ClickStep step)
        {
            while (Wait(0))
            {
                try
                {
                    Route dest = route;
                    if (dest.Queue == null) dest.Send(step);
                    else if (!dest.Queue.Send(() =>
                    {
                        lock (gate) return !stopping && !paused && route == dest;
                    }, () => dest.Send(step))) continue;
                    return true;
                }
                catch (TargetUnavailableException ex)
                {
                    // No event was sent. Preserve the current loop indices and wait
                    // for an explicit resume. Notify the UI outside the state lock.
                    Action<string> notify = Blocked;
                    if (notify == null) throw;
                    if (!PauseIfRunning()) return false;
                    notify(ex.Message);
                }
            }
            return false;
        }

        private void Execute(Plan plan)
        {
            Stopwatch reportTime = Stopwatch.StartNew();
            int initialReports = 12;
            int round = 1;
            while (true)
            {
                for (int first = 0; first < plan.Steps.Count; )
                {
                    ClickStep head = plan.Steps[first];
                    int end = first + 1;
                    if (head.Group > 0)
                        while (end < plan.Steps.Count && plan.Steps[end].Group == head.Group) end++;

                    for (int pass = 1; pass <= head.Repeat; pass++)
                    for (int i = first; i < end; i++)
                    {
                        ClickStep step = plan.Steps[i];
                        for (int action = 1; action <= step.Count; action++)
                        {
                            if (!DeliverClick(step)) return;
                            lock (gate)
                            {
                                snapshot.Sent++;
                                snapshot.LastSentLocal = DateTime.Now;
                                snapshot.Round = round;
                                snapshot.Step = i + 1;
                            }
                            bool last = !plan.Forever && round == plan.Rounds &&
                                i == plan.Steps.Count - 1 && pass == head.Repeat && action == step.Count;
                            if (progress != null && (initialReports > 0 || last || reportTime.ElapsedMilliseconds >= 33))
                            {
                                if (initialReports > 0) initialReports--;
                                reportTime.Restart();
                                progress(round, i, pass, action);
                            }
                            int delay = action < step.Count ? step.IntervalMs : step.AfterMs;
                            // Yield between zero-delay steps, including across group and round boundaries.
                            if (delay == 0 && !last) delay = 1;
                            if (!Wait(delay)) return;
                        }
                    }
                    first = end;
                }
                if (!plan.Forever && round >= plan.Rounds) return;
                if (round < int.MaxValue) round++;
            }
        }

        private static readonly Keys[] Modifiers = {
            Keys.ControlKey, Keys.ShiftKey, Keys.Menu, Keys.LWin, Keys.RWin
        };

        private static void RequireReleased(Func<Keys, short> keyState, bool second)
        {
            // GetAsyncKeyState's high bit means down now. Never synthesize a key-up.
            foreach (Keys key in Modifiers)
                if (keyState(key) < 0)
                    throw new InvalidOperationException((second ? "双击已发出第一次点击，第二次已取消。" : "") +
                        "请松开 Ctrl、Alt、Shift 和 Win 键，核对目标后再启动前台方案。");
        }

        internal static void ForegroundClick(ClickStep step, Func<Keys, short> keyState,
            Action<ClickStep, bool> position, Action<bool> sendPair)
        {
            RequireReleased(keyState, false);
            for (int i = 0; i < (step.Button == 2 ? 2 : 1); i++)
            {
                position(step, i != 0);
                RequireReleased(keyState, i != 0);
                sendPair(step.Button == 1);
            }
        }

        private static class NativeMouse
        {
            // INPUT's union starts at a pointer-aligned offset on 64-bit Windows.
            [StructLayout(LayoutKind.Sequential)]
            private struct MouseInput
            {
                public int X, Y;
                public uint Data, Flags, Time;
                public UIntPtr Extra;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct Input
            {
                public uint Type;
                public MouseInput Mouse;

                public Input(uint flags)
                {
                    Type = 0; // INPUT_MOUSE
                    Mouse = new MouseInput { Flags = flags };
                }
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct Point { public int X, Y; }

            [DllImport("user32.dll")]
            private static extern bool SetCursorPos(int x, int y);
            [DllImport("user32.dll")]
            private static extern bool GetCursorPos(out Point point);
            [DllImport("user32.dll")]
            private static extern uint SendInput(uint count, Input[] inputs, int size);
            [DllImport("user32.dll")]
            private static extern short GetAsyncKeyState(Keys key);

            private static readonly int InputSize = Marshal.SizeOf(typeof(Input));
            private static readonly Input[] Left = { new Input(0x0002), new Input(0x0004) };
            private static readonly Input[] Right = { new Input(0x0008), new Input(0x0010) };
            private static readonly Func<Keys, short> ReadKey = GetAsyncKeyState;
            private static readonly Action<ClickStep, bool> PositionCursor = Position;
            private static readonly Action<bool> Press = SendPair;

            public static void Click(ClickStep step)
            {
                ForegroundClick(step, ReadKey, PositionCursor, Press);
            }

            private static void Position(ClickStep step, bool second)
            {
                // The process is per-monitor DPI aware. Signed coordinates work on all monitors.
                Point actual;
                if ((!second && !SetCursorPos(step.X, step.Y)) || !GetCursorPos(out actual) ||
                    actual.X != step.X || actual.Y != step.Y)
                    throw new InvalidOperationException(second ? "双击已发出第一次点击，指针位置变化，第二次已取消。" :
                        "无法将鼠标定位到指定坐标，请检查屏幕布局或鼠标限制。");

#if PROBE
                if (!Probe.InsideTestSurface(step.X,step.Y)) throw new InvalidOperationException("Target outside test form.");
#endif
            }

            private static void SendPair(bool right)
            {
                Input[] batch = right ? Right : Left;
                uint sent = SendInput((uint)batch.Length, batch, InputSize);
                if (sent == batch.Length) return;

                // Each down/up pair is submitted together. Release a partially injected pair.
                if ((sent & 1) != 0 && SendInput(1, new[] { batch[1] }, InputSize) != 1)
                    throw new InvalidOperationException("鼠标按键释放失败，请手动按下并松开鼠标按键。");
                throw new InvalidOperationException("系统未接受模拟点击，请检查目标窗口的权限。");
            }
        }
    }
}
