using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PointRunner;

// No real window, keyboard, system-wide registrations, or user settings.
public static class HotkeyTests
{
    private static int passed;
    private static void Check(bool condition, string name)
    {
        if (!condition)
        {
            Console.Error.WriteLine("FAILED: " + name);
            throw new Exception(name);
        }
        passed++;
    }

    private sealed class Keyboard
    {
        public readonly Dictionary<int,uint> Held = new Dictionary<int,uint>();
        public uint Block;
        public int Attempts;
        public bool Register(int id, uint mods, uint vk)
        {
            Attempts++;
            Check(id > 0 && id < 0xC000 && !Held.ContainsKey(id), "valid, unique registration ID");
            Check((mods & 0x4000) != 0, "disable auto-repeat");
            uint chord = ((mods & 7) << 16) | vk;
            if (Block == chord || Held.ContainsValue(chord)) return false;
            Held.Add(id, chord);
            return true;
        }
        public void Release(int id) { Check(Held.Remove(id), "only unregister owned IDs"); }
        public int Id(uint chord) { return Held.Single(pair => pair.Value == chord).Key; }
    }

    private static void Validation()
    {
        Check(Hotkeys.Validate(null) != null && Hotkeys.Validate(new string[4]) != null, "malformed array");
        foreach (string key in new[] { null, "", "F0", "F12", "Shift+F12", "F01", "F8", "Alt+F4",
            "Ctrl+Ctrl+A", "Shift+A", "A", "1", "Ctrl", "Alt+Tab", "Win+Q", "Ctrl+1\nStopAll=F2" })
        {
            var draft = Hotkeys.Defaults;
            draft[1] = key;
            Check(Hotkeys.Validate(draft) != null, "reject " + key);
        }
        foreach (string key in new[] { "F1", "F11", "Ctrl+A", "Alt+0", "Shift+F7", "Ctrl+Alt+Shift+F1" })
        {
            var draft = Hotkeys.Defaults;
            draft[1] = key;
            Check(Hotkeys.Validate(draft) == null, "accept " + key);
        }
    }

    private static void Registration(string file)
    {
        var keyboard = new Keyboard { Block = 0x76 };
        var keys = new Hotkeys(file, keyboard.Register, keyboard.Release);
        using (keys)
        {
            Check(keys.Values.SequenceEqual(new[] {"", "F6", "F8", "F9", "F7"}), "defaults");
            Check(!keys.Active(4) && keys.Problem.Contains("F7") && keyboard.Attempts == 4,
                "unavailable F7 is explicit, never silently replaced");
            Check(keys.Active(3) && keys.ActionFor(keyboard.Id(0x78)) == 3, "emergency stop remains available");
            Check(keys.ActionFor(0) == 0 && keys.ActionFor(999999) == 0, "unknown registrations ignored");
            keyboard.Block = 0x70;
            var retry = keys.Values;
            retry[1] = "F7"; retry[4] = "F1";
            Check(keys.Apply(retry) != null && !keys.Active(4) && keyboard.Held.Count == 3,
                "failed retry must not silently activate a previously unavailable key");
            keyboard.Block = 0;
            Check(keys.Apply(keys.Values) == null && keys.Active(4) && keys.Problem == "", "retry without restart");
            int attempts = keyboard.Attempts;
            var swap = keys.Values;
            swap[1] = "F8"; swap[2] = "F6";
            Check(keys[1] == "F6" && keys.Apply(swap) == null && keyboard.Attempts == attempts, "swap held keys");
            Check(keys.ActionFor(keyboard.Id(0x77)) == 1 && keys.ActionFor(keyboard.Id(0x75)) == 2, "swapped routing");
            string original = File.ReadAllText(file);
            int oldStop = keyboard.Id(0x78);
            var changed = new[] { "", "Ctrl+Alt+Shift+F1", "Ctrl+Z", "Alt+0", "Shift+F7" };
            keyboard.Block = 0x10030;
            Check(keys.Apply(changed).Contains("Alt+0") && keyboard.Held.Count == 4 && keys.ActionFor(oldStop) == 3,
                "late conflict rolls back reservations");
            Check(keys.Values.SequenceEqual(swap) && File.ReadAllText(file) == original, "conflict retains saved keys");
            keyboard.Block = 0;
            using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Check(keys.Apply(changed) != null, "locked file prevents saving");
            Check(File.ReadAllText(file) == original && keys.ActionFor(oldStop) == 3 && keyboard.Held.Count == 4,
                "failed save keeps registrations and settings");
            Check(keys.Apply(changed) == null && keys.ActionFor(oldStop) == 0 && keyboard.Held.Count == 4, "release obsolete ID");
            Check(keys.ActionFor(keyboard.Id(0x70070)) == 1 && keys.ActionFor(keyboard.Id(0x2005A)) == 2 &&
                keys.ActionFor(keyboard.Id(0x10030)) == 3 && keys.ActionFor(keyboard.Id(0x40076)) == 4, "virtual key routing");
            changed[1] = "F9";
            Check(keys[1] == "Ctrl+Alt+Shift+F1", "saved values do not alias draft");
        }
        keys.Dispose();
        Check(keyboard.Held.Count == 0 && !keys.Active(3), "dispose is idempotent");
        keyboard.Block = 0x10030;
        using (var loaded = new Hotkeys(file, keyboard.Register, keyboard.Release))
        {
            Check(loaded[3] == "Alt+0" && !loaded.Active(3) && loaded.Problem.Contains("Alt+0"), "blocked custom stop at startup");
            Check(loaded.Apply(Hotkeys.Defaults) == null && loaded.Active(3) && loaded[3] == "F9", "restore defaults");
        }
    }

    private static void Corrupt(string file)
    {
        var keyboard = new Keyboard();
        string broken = "Toggle=F1\nCapture=F2\nStopAll=F2\nFinish=F5";
        File.WriteAllText(file, broken);
        using (var keys = new Hotkeys(file, keyboard.Register, keyboard.Release))
        {
            Check(keys.Problem.Length > 0 && keys.Values.SequenceEqual(Hotkeys.Defaults), "corrupt settings reported");
            Check(File.ReadAllText(file) == broken, "no overwrite on load");
            Check(keys.Apply(keys.Values) == null && keys.Problem == "", "explicit save repairs file");
        }
    }

    public static void Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "PointRunner-keys-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "hotkeys.ini");
        try
        {
            Validation();
            Registration(file);
            Corrupt(file);
            Check(Directory.GetFiles(dir).Length == 1, "no leftover temporary files");
            Console.WriteLine("HotkeyTests passed ({0} checks).", passed);
        }
        finally { File.Delete(file); Directory.Delete(dir); }
    }
}
