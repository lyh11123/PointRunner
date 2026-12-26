using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Keys = System.Windows.Forms.Keys;

namespace PointRunner.Tests
{
    // Compile together with src/Engine.cs. Every nonempty plan uses a fake click handler.
    public static class EngineTests
    {
        public static void Main()
        {
            ForegroundModifiers();
            ConcurrentDelivery();
            Validation();
            LoopsAndProgress();
            Delays();
            PauseAndResume();
            StopAndRestart();
            Failures();
            BackgroundGuard();
            RetryTarget();
            StopWhileBlocked();
            TargetFailures();
            StopDuringPartialSend();
            Console.WriteLine("EngineTests passed (simulated clicks only).");
        }

        private static void Check(bool success, string label)
        {
            if (!success)
            {
                Console.Error.WriteLine("FAILED: " + label);
                throw new Exception(label);
            }
        }

        private static void ForegroundModifiers()
        {
            var step = new ClickStep { Button = 2 };
            foreach (var modifier in new[] { Keys.ControlKey, Keys.ShiftKey, Keys.Menu, Keys.LWin, Keys.RWin })
            {
                // Hold the key from the start, after positioning, or between the two presses.
                for (int when = 0; when <= 2; when++)
                {
                    int positions = 0, presses = 0;
                    string error = null;
                    try
                    {
                        Engine.ForegroundClick(step,
                            key => key == modifier && (when == 0 || when == 1 && positions > 0 ||
                                when == 2 && presses > 0) ? short.MinValue : (short)0,
                            (s, second) => positions++, right => presses++);
                    }
                    catch (InvalidOperationException ex) { error = ex.Message; }
                    Check(error != null && error.Contains("松开") && (when != 2 || error.Contains("第一次")),
                        "report blocked foreground click: " + modifier + " at " + when);
                    Check(presses == (when == 2 ? 1 : 0) && (when != 0 || positions == 0),
                        "no movement while held, no modified press: " + modifier + " at " + when);
                }
            }
            string trace = "";
            for (step.Button = 0; step.Button <= 2; step.Button++)
                Engine.ForegroundClick(step, key => 1,
                    (s, second) => trace += second ? "check " : "move ",
                    right => trace += right ? "right " : "left ");
            Check(trace == "move left move right move left check left ",
                "ignore low bit and verify pointer before second press without moving it again");
        }

        private static Plan MakePlan(params ClickStep[] steps)
        {
            return new Plan { Steps = new List<ClickStep>(steps) };
        }

        private static void CheckEmptySnapshot(Engine engine, string label)
        {
            RunSnapshot s = engine.Snapshot;
            Check(s.Sent == 0 && s.Round == 0 && s.Step == 0 &&
                s.LastSentLocal == default(DateTime) && s.RemainingMs == 0, label);
        }

        private static void Validation()
        {
            Check(Engine.Validate(null, false) != null, "null plan");
            Check(Engine.Validate(new Plan(), false) != null, "empty plan");
            ClickStep a = new ClickStep { X = -1920, IntervalMs = 1, AfterMs = 0 };
            ClickStep b = new ClickStep { Group = 3, Repeat = 2 };
            ClickStep c = new ClickStep { Group = 3, Repeat = 2 };
            Plan plan = MakePlan(a, b, c);
            Check(Engine.Validate(plan, false) == null, "signed coordinates and valid group");
            Check(Engine.Validate(MakePlan(b), false) == null, "single point group");
            Check(Engine.Validate(MakePlan(b, a, c), false) != null, "split group");
            c.Repeat++;
            Check(Engine.Validate(plan, false) != null, "mismatched group counts");
            plan = MakePlan(new ClickStep { Count = 999999, IntervalMs = 3600000, AfterMs = 3600000,
                Button = 2, Group = 1, Repeat = 999999 });
            plan.Rounds = 999999;
            Check(Engine.Validate(plan, false) == null, "inclusive upper bounds");
            plan.Rounds++;
            Check(Engine.Validate(plan, false) != null, "rounds above limit");
            plan.Rounds = 0;
            Check(Engine.Validate(plan, false) != null, "zero rounds");
            ClickStep[] invalid = {
                null, new ClickStep { Group = -1 }, new ClickStep { Repeat = 2 },
                new ClickStep { Group = 1 }, new ClickStep { Group = 1, Repeat = 1000000 },
                new ClickStep { Button = -1 }, new ClickStep { Button = 3 },
                new ClickStep { Count = 0 }, new ClickStep { Count = 1000000 },
                new ClickStep { IntervalMs = 0 }, new ClickStep { IntervalMs = 3600001 },
                new ClickStep { AfterMs = -1 }, new ClickStep { AfterMs = 3600001 }
            };
            foreach (ClickStep step in invalid)
                Check(!String.IsNullOrWhiteSpace(Engine.Validate(MakePlan(step), false)), "invalid step");
        }

        private static void LoopsAndProgress()
        {
            Plan plan = MakePlan(
                new ClickStep { Name = "A", Count = 2, IntervalMs = 1, AfterMs = 0 },
                new ClickStep { Name = "B", Button = 1, Group = 10, Repeat = 2, AfterMs = 0 },
                new ClickStep { Name = "C", Button = 2, Group = 10, Repeat = 2, AfterMs = 0 },
                new ClickStep { Name = "D", Group = 11, Repeat = 2, AfterMs = 0 });
            plan.Rounds = 2;
            string sequence = "";
            string[] reports = new string[16];
            string result = "pending";
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                Engine engine = null;
                engine = new Engine(
                    (r, i, p, a) =>
                    {
                        RunSnapshot s = engine.Snapshot;
                        Check(s.Sent == sequence.Length && s.Round == r && s.Step == i + 1,
                            "snapshot updated before progress");
                        reports[sequence.Length - 1] = String.Format("{0}{1}{2}{3}", r, i, p, a);
                    },
                    error => { result = error; done.Set(); },
                    step =>
                    {
                        Check(engine.Snapshot.Sent == sequence.Length, "count even when progress is throttled");
                        sequence += step.Name;
                    });
                CheckEmptySnapshot(engine, "before first run");
                DateTime start = DateTime.Now;
                engine.Start(plan);
                Check(done.WaitOne(3000) && result == null && !engine.Running, "normal completion");
                RunSnapshot final = engine.Snapshot;
                Check(final.Sent == 16 && final.Round == 2 && final.Step == 4 && final.RemainingMs == 0,
                    "all gestures counted once after completion");
                Check(final.LastSentLocal.Kind == DateTimeKind.Local && final.LastSentLocal >= start &&
                    final.LastSentLocal <= DateTime.Now, "last gesture uses local time");
                final.Sent = 0;
                Check(engine.Snapshot.Sent == 16, "snapshot returned by value");
            }
            Check(sequence == "AABCBCDDAABCBCDD", "nested order and double-click action count");
            string[] firstPass = { "1011", "1012", "1111", "1211", "1121", "1221", "1311", "1321" };
            for (int i = 0; i < firstPass.Length; i++) Check(reports[i] == firstPass[i], "progress " + i);
            Check(reports[15] == "2321", "final progress");
        }

        private static void Delays()
        {
            Plan plan = MakePlan(
                new ClickStep { Count = 2, IntervalMs = 60, AfterMs = 100 },
                new ClickStep { IntervalMs = 3600000, AfterMs = 80 });
            Stopwatch clock = Stopwatch.StartNew();
            List<long> times = new List<long>();
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                Engine engine = new Engine(null, e => done.Set(), s => times.Add(clock.ElapsedMilliseconds));
                engine.Start(plan);
                Check(done.WaitOne(2000), "no interval after final action");
                Check(times.Count == 3 && times[1] - times[0] >= 58, "interval between actions");
                Check(times[2] - times[1] >= 98, "delay after step");
                Check(clock.ElapsedMilliseconds - times[2] >= 78, "delay after last step");
            }
        }

        private static void PauseAndResume()
        {
            Plan plan = MakePlan(new ClickStep { Count = 2, IntervalMs = 600, AfterMs = 0 });
            using (ManualResetEvent first = new ManualResetEvent(false))
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                int count = 0;
                Engine engine = new Engine(null, e => done.Set(),
                    s => { Interlocked.Increment(ref count); first.Set(); });
                engine.Start(plan);
                Check(first.WaitOne(1000), "first click");
                Check(SpinWait.SpinUntil(() => engine.Snapshot.RemainingMs > 0, 1000), "interval started");
                Thread.Sleep(250);
                engine.Pause();
                engine.Pause();
                Check(engine.Running && engine.IsPaused, "pause state");
                RunSnapshot frozen = engine.Snapshot;
                Check(frozen.Sent == 1 && frozen.Round == 1 && frozen.Step == 1 &&
                    frozen.RemainingMs > 0 && frozen.RemainingMs < 600, "partially elapsed interval");
                Check(!done.WaitOne(700) && count == 1, "no clicks while paused");
                Check(engine.Snapshot.RemainingMs == frozen.RemainingMs &&
                    engine.Snapshot.LastSentLocal == frozen.LastSentLocal, "countdown freezes while paused");
                Stopwatch remaining = Stopwatch.StartNew();
                engine.Resume();
                engine.Resume();
                Check(SpinWait.SpinUntil(() => engine.Snapshot.RemainingMs < frozen.RemainingMs, 500),
                    "countdown resumes");
                Check(done.WaitOne(1000) && count == 2, "resume");
                Check(engine.Snapshot.Sent == 2 && engine.Snapshot.RemainingMs == 0, "resumed completion");
                Check(remaining.ElapsedMilliseconds >= 150 && remaining.ElapsedMilliseconds < 550,
                    "pause must preserve remaining interval");
            }
        }

        private static void StopAndRestart()
        {
            using (AutoResetEvent ready = new AutoResetEvent(false))
            using (AutoResetEvent done = new AutoResetEvent(false))
            {
                int clicks = 0;
                string result = null;
                Engine engine = null;
                engine = new Engine(null, e => { result = e; done.Set(); },
                    s =>
                    {
                        int n = Interlocked.Increment(ref clicks);
                        if (n == 1 || n == 2) CheckEmptySnapshot(engine, "snapshot reset before first delivery");
                        if (n == 1 || n == 4) ready.Set();
                    });
                engine.Start(MakePlan(new ClickStep { AfterMs = 3600000 }));
                Check(ready.WaitOne(1000), "long delay started");
                Check(SpinWait.SpinUntil(() => engine.Snapshot.RemainingMs > 0, 1000), "long wait observed");
                RunSnapshot waiting = engine.Snapshot;
                Check(waiting.Sent == 1 && waiting.RemainingMs > 3590000 && waiting.RemainingMs <= 3600000,
                    "long after-step countdown");
                engine.Stop();
                Check(engine.Snapshot.RemainingMs == 0, "stop clears countdown immediately");
                Check(done.WaitOne(500) && result == "已停止" && clicks == 1, "interrupt hour-long delay");
                RunSnapshot stopped = engine.Snapshot;
                Check(stopped.Sent == waiting.Sent && stopped.Round == 1 && stopped.Step == 1 &&
                    stopped.LastSentLocal == waiting.LastSentLocal && stopped.RemainingMs == 0,
                    "stop preserves last completed gesture");
                Plan forever = MakePlan(new ClickStep { AfterMs = 0 });
                forever.Forever = true;
                engine.Start(forever);
                Check(ready.WaitOne(1000), "forever continues beyond configured rounds");
                engine.Pause();
                engine.Start(forever);
                Check(engine.IsPaused, "duplicate start ignored");
                Check(engine.Snapshot.Sent >= 2, "ignored start does not reset statistics");
                engine.Stop();
                Check(done.WaitOne(500) && result == "已停止" && !engine.IsPaused && !engine.Running,
                    "stop while paused");
                Check(engine.Snapshot.Sent == clicks - 1 && engine.Snapshot.RemainingMs == 0,
                    "stopped forever run has exact count");
                engine.Start(MakePlan(new ClickStep { AfterMs = 0 }));
                Check(done.WaitOne(500) && result == null, "restart after stop");
                Check(engine.Snapshot.Sent == 1 && engine.Snapshot.Round == 1, "restart recounts from zero");
            }
        }

        private static void Failures()
        {
            using (AutoResetEvent done = new AutoResetEvent(false))
            {
                string result = null;
                int calls = 0;
                Engine engine = new Engine(null, e => { result = e; done.Set(); },
                    s => { calls++; throw new InvalidOperationException("测试错误"); });
                engine.Start(new Plan());
                Check(done.WaitOne(1000) && result != null && calls == 0, "reject invalid plan before clicking");
                engine.Start(MakePlan(new ClickStep { Count = 3 }));
                Check(done.WaitOne(1000) && result != null && result.Contains("测试错误") &&
                    !engine.Running && calls == 1, "abort on first failed click");
                CheckEmptySnapshot(engine, "failed gesture omitted");
            }
        }

        private static void BackgroundGuard()
        {
            Plan plan = new Plan();
            Check(!plan.Background && plan.TargetApp == "" && plan.ClientWidth == 0 && plan.ClientHeight == 0,
                "legacy plan defaults");
            // The empty plan guarantees that a regression in the guard cannot move the pointer.
            plan.Background = true;
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                string result = null;
                Engine engine = new Engine(null, e => { result = e; done.Set(); });
                engine.Start(plan);
                Check(done.WaitOne(1000) && !engine.Running && result != null &&
                    result.Contains("系统鼠标"), "background rejects native input before validating the steps");
            }
        }

        private static Plan WindowPlan(params ClickStep[] steps)
        {
            Plan plan = MakePlan(steps);
            plan.Background = true;
            plan.TargetApp = "test";
            plan.ClientWidth = 800;
            plan.ClientHeight = 600;
            return plan;
        }

        private static void RetryTarget()
        {
            Plan plan = WindowPlan(
                new ClickStep { Name = "A", Group = 5, Repeat = 2, AfterMs = 0 },
                new ClickStep { Name = "B", Group = 5, Repeat = 2, Button = 2, Count = 2, IntervalMs = 1, AfterMs = 0 },
                new ClickStep { Name = "C", AfterMs = 0 });
            using (AutoResetEvent blocked = new AutoResetEvent(false))
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                string sent = "", attempts = "", reports = "", result = "pending", reason = null;
                int failures = 0;
                Engine engine = new Engine(
                    (r, i, p, a) => reports += String.Format("{0}{1}{2}{3} ", r, i, p, a),
                    e => { result = e; done.Set(); },
                    step =>
                    {
                        attempts += step.Name;
                        if (sent.Length == 5 && failures < 2)
                        {
                            Check(step == plan.Steps[1] && step.Button == 2, "same double-click step");
                            failures++;
                            throw new TargetUnavailableException("窗口不可用");
                        }
                        sent += step.Name;
                    });
                engine.Blocked = e =>
                {
                    Check(engine.Running && engine.IsPaused, "pause before notifying the UI");
                    reason = e;
                    blocked.Set();
                };
                engine.Start(plan);
                DateTime beforeRetry = default(DateTime);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    Check(blocked.WaitOne(1000) && reason == "窗口不可用", "report target loss");
                    RunSnapshot s = engine.Snapshot;
                    Check(s.Sent == 5 && s.Round == 1 && s.Step == 2 && s.RemainingMs == 0,
                        "target loss preserves completed gestures only");
                    if (attempt == 0) beforeRetry = s.LastSentLocal;
                    else Check(s.LastSentLocal == beforeRetry, "failed retry preserves last sent time");
                    Check(!done.WaitOne(50) && sent == "ABBAB" && failures == attempt + 1 &&
                        reports == "1011 1111 1112 1021 1121 ", "no advance while blocked");
                    engine.Resume();
                }
                Check(done.WaitOne(1000) && result == null && !engine.IsPaused, "target restored");
                Check(engine.Snapshot.Sent == 7 && engine.Snapshot.Step == 3, "count successful retry once");
                Check(sent == "ABBABBC" && attempts == "ABBABBBBC", "retry only unsent action");
                Check(reports == "1011 1111 1112 1021 1121 1122 1211 ", "preserve all loop indices");
            }
        }

        private static void StopWhileBlocked()
        {
            using (ManualResetEvent blocked = new ManualResetEvent(false))
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                int calls = 0, reports = 0;
                string result = null;
                Engine engine = new Engine((r, i, p, a) => reports++, e => { result = e; done.Set(); },
                    s => { calls++; throw new TargetUnavailableException("窗口已关闭"); });
                engine.Blocked = e => blocked.Set();
                engine.Start(WindowPlan(new ClickStep()));
                Check(blocked.WaitOne(1000) && engine.IsPaused, "blocked before stop");
                CheckEmptySnapshot(engine, "blocked on first gesture");
                engine.Stop();
                engine.Resume();
                Check(done.WaitOne(500) && result == "已停止" && !engine.Running && !engine.IsPaused &&
                    reports == 0 && calls == 1, "stop interrupts target wait without another attempt");
            }
        }

        private static void StopDuringPartialSend()
        {
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                int attempts = 0;
                string result = null;
                Engine engine = null;
                engine = new Engine(null, message => { result = message; done.Set(); }, step =>
                {
                    attempts++;
                    engine.Stop();
                    throw new InvalidOperationException("部分动作已发送");
                });
                engine.Start(WindowPlan(new ClickStep { Count = 3 }));
                Check(done.WaitOne(2000) && !engine.Running, "stop during delivery completes");
                Check(attempts == 1 && engine.Snapshot.Sent == 0, "partial send never retried or counted");
                Check(result != null && result.Contains("部分动作已发送"), "stop must preserve a delivery failure");
            }
        }

        private static void ConcurrentDelivery()
        {
            // A pressed DOWN, and delays releasing UP. B must not slip between them.
            using (var pressed = new ManualResetEvent(false))
            using (var release = new ManualResetEvent(false))
            using (var delivered = new ManualResetEvent(false))
            using (var other = new ManualResetEvent(false))
            {
                Action<ClickStep> hold = s => { pressed.Set(); release.WaitOne(3000); };
                var first = new Engine(null, null, hold);
                var second = new Engine(null, null, s => delivered.Set());
                var third = new Engine(null, null, s => other.Set());
                var lane = new GestureQueue();
                first.BindWindow(lane, hold);
                second.BindWindow(lane, s => delivered.Set());
                third.BindWindow(new GestureQueue(), s => other.Set());
                var plan = WindowPlan(new ClickStep { AfterMs = 1500 });
                try
                {
                    first.Start(plan);
                    Check(pressed.WaitOne(1500), "first gesture starts");
                    second.Start(plan);
                    third.Start(plan);
                    Check(other.WaitOne(1000), "other windows run independently");
                    Check(!delivered.WaitOne(120), "same-window gesture must wait for the matching UP");
                    release.Set();
                    Check(delivered.WaitOne(900) && first.Running, "an after-delay does not reserve the window");
                }
                finally
                {
                    release.Set();
                    first.Stop(); second.Stop(); third.Stop();
                    Check(SpinWait.SpinUntil(() => !first.Running && !second.Running && !third.Running, 2000),
                        "concurrent jobs exit");
                }
            }
        }

        private static void TargetFailures()
        {
            using (AutoResetEvent done = new AutoResetEvent(false))
            {
                int calls = 0, blocked = 0;
                string result = null;
                Engine engine = new Engine(null, e => { result = e; done.Set(); },
                    s =>
                    {
                        calls++;
                        if (calls == 1) throw new TargetUnavailableException("窗口已关闭");
                        throw new InvalidOperationException("部分动作已发送");
                    });
                Plan plan = WindowPlan(new ClickStep { Count = 3 });
                engine.Start(plan);
                Check(done.WaitOne(1000) && result == "窗口已关闭" && !engine.IsPaused && calls == 1,
                    "close with reason when blocked callback is absent");
                engine.Blocked = e => blocked++;
                engine.Start(plan);
                Check(done.WaitOne(1000) && result != null && result.Contains("部分动作已发送") &&
                    blocked == 0 && calls == 2, "never retry a partially delivered gesture");
                CheckEmptySnapshot(engine, "partial gesture excluded");
            }
        }
    }
}
