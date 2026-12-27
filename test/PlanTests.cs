using System;
using System.IO;
using System.Linq;
using PointRunner;

// Run from the project directory. No Engine instance, screen access or mouse input.
public static class PlanTests
{
    private static int passed;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        passed++;
    }

    private static Plan Sample()
    {
        Plan p = new Plan { Rounds = 23, Forever = true };
        foreach (char ch in "abcdefghi")
            p.Steps.Add(new ClickStep { Name = ch.ToString(), X = -ch, Y = ch });
        Plans.SetGroup(p, 1, 3, 4);
        Plans.SetGroup(p, 4, 5, 5);
        Plans.SetGroup(p, 7, 7, 6);
        return p;
    }

    private static string Names(Plan p)
    {
        return String.Concat(p.Steps.Select(s => s.Name));
    }

    private static string Layout(Plan p)
    {
        return String.Join("|", p.Steps.Select(s => s.Name + ":" + s.Group + ":" + s.Repeat));
    }

    private static void Editing()
    {
        Plan p = Sample();
        int id = p.Steps[2].Group;
        string original = Layout(p);
        Check(Engine.Validate(p, false) == null && id > 0, "initial grouping");
        Check(Plans.SetGroup(p, 0, 1, 3) != null && Plans.SetGroup(p, 1, 5, 2) != null &&
              Plans.SetGroup(p, 2, 3, 2) != null && Plans.SetGroup(p, -1, 0, 3) != null, "reject overlaps");
        Check(Plans.SetGroup(p, 0, 0, 1) != null && Plans.SetGroup(p, 1, 3, 1000000) != null &&
              original == Layout(p), "rejected edits changed plan");
        Check(Plans.SetGroup(p, 1, 3, 999999) == null &&
              p.Steps.GetRange(1, 3).All(s => s.Group == id && s.Repeat == 999999), "edit repeat");
        Plans.Remove(p, 2, 3);
        Check(p.Steps[1].Group == id && p.Steps[1].Repeat == 999999, "preserve singleton");
        Plans.Ungroup(p, 3);
        Check(p.Steps.GetRange(2, 2).All(s => s.Group == 0 && s.Repeat == 1), "ungroup entire group");

        p = Sample();
        Check(Plans.Move(p, 0, 0, 1) == 3 && Names(p) == "bcdaefghi", "skip group");
        Check(Plans.Move(p, 3, 3, -1) == 0 && Layout(p) == original, "skip group upward");
        Check(Plans.Move(p, 1, 3, 1) == 3 && Names(p) == "aefbcdghi", "swap groups");
        Check(Plans.Move(p, 4, 5, -1) == 3 && Names(p) == "aefcdbghi", "within group");
        Check(Plans.Move(p, 3, 3, -1) == -1 && Plans.Move(p, 5, 6, 1) == -1, "cannot split groups");

        p = Sample();
        Check(Plans.Duplicate(p, 2, 4) == -1 && Layout(p) == original, "mixed partial duplicate");
        Check(Plans.Duplicate(p, 1, 5) == 6 && Names(p) == "abcdefbcdefghi", "duplicate adjacent groups");
        Check(p.Steps[6].Group != id && p.Steps[9].Group != p.Steps[4].Group &&
              p.Steps[6].Group != p.Steps[9].Group && Engine.Validate(p, false) == null, "fresh group IDs");
        Check(Plans.Duplicate(p, 2, 3) == 4 && p.Steps[4].Group == id && p.Steps[5].Group == id, "partial duplicate");
        p.Steps[4].X = 500;
        Check(p.Steps[2].X != 500, "duplicated by reference");
        Plan copy = Plans.Copy(p);
        copy.Steps[4].X = 800;
        Check(p.Steps[4].X == 500 && copy.Forever && copy.Rounds == 23 && Layout(copy) == Layout(p), "plan copy");

        p = Sample();
        p.Steps[7].Group = Int32.MaxValue;
        Check(Plans.SetGroup(p, 0, 0, 2) == null && Plans.Duplicate(p, 0, 7) == 8 &&
              Engine.Validate(p, false) == null, "allocate distinct IDs without overflow");

        // Exercise every contiguous selection, including mixed whole and partial groups.
        p = Sample();
        for (int start = 0; start < p.Steps.Count; start++)
            for (int end = start; end < p.Steps.Count; end++)
            {
                foreach (int direction in new[] { -1, 1 })
                {
                    Plan moved = Plans.Copy(p);
                    int index = Plans.Move(moved, start, end, direction);
                    Check(Engine.Validate(moved, false) == null, "invalid after move");
                    if (index != -1)
                        Check(Plans.Move(moved, index, index + end - start, -direction) == start, "reverse move");
                    Check(Layout(moved) == original, "reversed or refused move changed data");
                }

                Plan duplicated = Plans.Copy(p);
                int offset = Plans.Duplicate(duplicated, start, end);
                if (offset >= 0)
                {
                    Check(offset == end + 1 && Engine.Validate(duplicated, false) == null, "invalid duplicate");
                    Plans.Remove(duplicated, offset, offset + end - start);
                }
                Check(Layout(duplicated) == original, "duplicate changed source");
                Plan removed = Plans.Copy(p);
                Plans.Remove(removed, start, end);
                Check(removed.Steps.Count == 0 || Engine.Validate(removed, false) == null, "invalid after removal");
            }
    }

    private static void BackgroundCopyTitles(string folder)
    {
        const string target = "\U0001F3AF";
        string path = Path.Combine(folder, "copy-titles.xml");
        var library = new Library();
        string original = new string('a', 26) + target;
        library.Items.Add(new NamedPlan { Title = original });
        library.Items.Add(new NamedPlan { Title = library.BackgroundCopyTitle() });
        Check(library.Items[1].Title == new string('a', 26) + " · 后台",
              "copy suffix must not split a surrogate pair");

        string shorter = new string('b', 24) + target;
        library.Items.Add(new NamedPlan { Title = shorter });
        library.Selected = 2;
        library.Items.Add(new NamedPlan { Title = library.BackgroundCopyTitle() });
        library.Items.Add(new NamedPlan { Title = library.BackgroundCopyTitle() });
        Check(library.Items[3].Title == shorter + " · 后台" &&
              library.Items[4].Title == new string('b', 24) + " · 后台 2",
              "preserve emoji when it fits but never split it for a numbered copy");

        Plans.Save(path, library);
        string warning;
        Library saved = Plans.Load(path, out warning);
        Check(warning == null && saved.Items[0].Title == original &&
              saved.Items.Select(p => p.Title).SequenceEqual(library.Items.Select(p => p.Title)),
              "copy titles must leave the entire library readable");
    }

    private static void Migration(string folder)
    {
        const string legacy =
            "<Library version=\"1\" selected=\"1\">" +
            "<Plan title=\"空白\" rounds=\"1\" forever=\"false\"/>" +
            "<Plan title=\"旧方案\" rounds=\"12\" forever=\"true\">" +
            "<Step name=\"旧点\" x=\"-300\" y=\"55\" button=\"1\" count=\"3\" intervalMs=\"50\" " +
            "afterMs=\"77\" group=\"9\" repeat=\"2\"/>" +
            "</Plan></Library>";
        string path = Path.Combine(folder, "legacy.xml");
        File.WriteAllText(path, legacy);
        string warning;
        Library lib = Plans.Load(path, out warning);
        Check(warning == null && File.ReadAllText(path) == legacy && !File.Exists(path + ".bak"),
              "reading v1 rewrote the file");
        Check(lib.Selected == 1 && lib.Items.Count == 2 && lib.Items.All(item =>
              !item.Data.Background && item.Data.TargetApp == "" &&
              item.Data.ClientWidth == 0 && item.Data.ClientHeight == 0), "legacy mode");
        Plan old = lib.Items[1].Data;
        Check(old.Forever && old.Rounds == 12 && Layout(old) == "旧点:9:2" &&
              old.Steps[0].X == -300 && old.Steps[0].Y == 55, "legacy screen coordinates");

        lib.Items.Add(new NamedPlan { Title = "新方案", Data = new Plan { Background = true } });
        Plans.Save(path, lib);
        string upgraded = File.ReadAllText(path);
        Check(upgraded.Contains("version=\"2\"") && File.ReadAllText(path + ".bak") == legacy,
              "upgrade must retain v1 backup");
        lib = Plans.Load(path, out warning);
        Check(warning == null && lib.Selected == 1 && !lib.Items[1].Data.Background &&
              lib.Items[1].Data.Steps[0].X == -300 && lib.Items[2].Data.Background, "mixed modes in v2");

        string damaged = upgraded.Replace("background=\"false\"", "background=\"?\"");
        File.WriteAllText(path, damaged);
        lib = Plans.Load(path, out warning);
        Check(warning != null && lib.Items.Count == 2 && lib.Selected == 1 &&
              !lib.Items[1].Data.Background && Layout(lib.Items[1].Data) == "旧点:9:2", "recover v1 backup");
        Plans.Save(path, lib);
        string archive = Directory.GetFiles(folder, "legacy.xml.corrupt-*").Single();
        Check(File.ReadAllText(archive) == damaged && File.ReadAllText(path + ".bak") == legacy &&
              File.ReadAllText(path).Contains("version=\"2\""), "save after v1 recovery");
    }

    private static void LockedAtStartup(string folder)
    {
        string path = Path.Combine(folder, "locked.xml");
        string backup = path + ".bak", warning;
        Library lib = Plans.Load(path, out warning);
        lib.Items[0].Title = "旧版";
        Plans.Save(path, lib);
        lib.Items[0].Title = "最新版";
        Plans.Save(path, lib);
        string current = File.ReadAllText(path), previous = File.ReadAllText(backup);

        foreach (string lockedPath in new[] { path, backup })
        {
            if (lockedPath == backup) File.Delete(path);
            Library fallback;
            using (File.Open(lockedPath, FileMode.Open, FileAccess.Read, FileShare.None))
                fallback = Plans.Load(path, out warning);

            // A delayed autosave must not overwrite a newer file after the lock clears.
            fallback.Items[0].Title = "临时改动";
            bool blocked = false;
            try { Plans.Save(path, fallback); } catch (IOException) { blocked = true; }
            Check(blocked, "save after a startup read lock must be refused");
            Check(warning != null && warning.Contains("只读"), "read lock needs a visible warning");
            Check((lockedPath == path ? File.ReadAllText(path) == current : !File.Exists(path)) &&
                  File.ReadAllText(backup) == previous, "read lock must preserve both files");
        }
        Library reopened = Plans.Load(path, out warning);
        Plans.Save(path, reopened);
        Check(File.Exists(path) && reopened.Items[0].Title == "旧版", "save after reopening unlocked backup");
    }

    private static void Storage(string folder)
    {
        string path = Path.Combine(folder, "测试.xml");
        string warning;
        Library lib = Plans.Load(path, out warning);
        Check(warning == null && lib.Items.Count == 1 && lib.Items[0].Title == "默认方案" &&
              lib.Items[0].Data.Steps.Count == 0 && lib.Items[0].Data.Background && !File.Exists(path), "first use");
        string title = "方案 & <测> \"试\"";
        string label = "测试\r\n<&>\t\"";
        Plan p = Sample();
        p.Background = true;
        p.TargetApp = "示例 & Sample";
        p.ClientWidth = 800;
        p.ClientHeight = 480;
        Plan copy = Plans.Copy(p);
        Check(copy.Background && copy.TargetApp == p.TargetApp && copy.ClientWidth == 800 &&
              copy.ClientHeight == 480, "copied target metadata");
        p.Steps[1] = new ClickStep {
            Name = label, X = -1920, Y = -100, Button = 2, Count = 999999,
            IntervalMs = 3600000, AfterMs = 0, Group = p.Steps[1].Group, Repeat = 4
        };
        lib.Items.Add(new NamedPlan { Title = title, Data = p });
        lib.Selected = 1;
        Plans.Save(path, lib);
        Library loaded = Plans.Load(path, out warning);
        Check(warning == null && loaded.Selected == 1 && loaded.Items.Count == 2 &&
              loaded.Items[1].ToString() == title && loaded.Items[1].Data.Forever &&
              loaded.Items[1].Data.Rounds == p.Rounds && Layout(loaded.Items[1].Data) == Layout(p), "round trip");
        Plan blank = loaded.Items[0].Data;
        Check(blank.Background && blank.TargetApp == "" && blank.ClientWidth == 0 &&
              blank.ClientHeight == 0 && blank.Steps.Count == 0, "unbound empty background plan");
        Plan target = loaded.Items[1].Data;
        Check(target.Background && target.TargetApp == p.TargetApp && target.ClientWidth == 800 &&
              target.ClientHeight == 480, "target round trip");
        ClickStep row = loaded.Items[1].Data.Steps[1];
        Check(row.X == -1920 && row.Y == -100 && row.Button == 2 && row.Count == 999999 &&
              row.IntervalMs == 3600000 && row.AfterMs == 0 && row.Name == label, "step fields");

        string xml = File.ReadAllText(path);
        foreach (string broken in new[] {
            "<Library", "<!DOCTYPE Library><Library/>", xml.Replace("version=\"2\"", "version=\"3\""),
            xml.Replace("version=\"2\"", "version=\"1\""), xml.Replace("background=\"true\"", ""),
            xml.Replace("targetApp=\"\"", "windowTitle=\"example\""), xml.Replace("clientWidth=\"800\"", "hwnd=\"1\""),
            xml.Replace("clientHeight=\"480\"", "clientHeight=\"-1\""),
            xml.Replace("selected=\"1\"", "selected=\"-1\""), xml.Replace("x=\"-1920\"", ""),
            xml.Replace("count=\"999999\"", "count=\"0\""), xml.Replace("y=\"-100\"", "y=\"overflow\""),
            xml.Replace("afterMs=\"0\" group=\"1\" repeat=\"4\"", "afterMs=\"0\" group=\"1\" repeat=\"3\""),
            xml.Replace("x=\"-1920\"", "x=\"2147483648\"")
        })
        {
            File.WriteAllText(path, broken);
            loaded = Plans.Load(path, out warning);
            Check(!String.IsNullOrEmpty(warning) && loaded.Items.Count == 1 &&
                  loaded.Items[0].Data.Steps.Count == 0 && loaded.Items[0].Data.Background &&
                  File.ReadAllText(path) == broken, "corrupt no backup");
        }
        File.WriteAllText(path, xml);

        lib.Items[1].Title = "第二版";
        Plans.Save(path, lib);
        Check(File.ReadAllText(path + ".bak") == xml, "first backup");
        string previous = File.ReadAllText(path);
        lib.Items[1].Title = "第三版";
        Plans.Save(path, lib);
        Check(File.ReadAllText(path + ".bak") == previous, "refresh backup");
        string current = File.ReadAllText(path);
        p.Steps[1].Repeat = 5;
        try { Plans.Save(path, lib); throw new Exception("invalid group saved"); }
        catch (InvalidDataException) { }
        p.Steps[1].Repeat = 4;
        p.Steps[1].Name = "bad\u0001";
        try { Plans.Save(path, lib); throw new Exception("invalid XML character saved"); }
        catch (ArgumentException) { }
        p.Steps[1].Name = label;
        Check(File.ReadAllText(path) == current && Directory.GetFiles(folder, "*.tmp").Length == 0,
              "serialization failure changed original or left temp files");
        using (FileStream locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            try { Plans.Save(path, lib); throw new Exception("overwrote locked file"); }
            catch (IOException) { }
        }
        Check(File.ReadAllText(path) == current && File.ReadAllText(path + ".bak") == previous &&
              Directory.GetFiles(folder, "*.tmp").Length == 0, "failed save changed files");

        File.WriteAllText(path, "broken");
        loaded = Plans.Load(path, out warning);
        Check(warning != null && loaded.Items[1].Title == "第二版" && File.ReadAllText(path) == "broken" &&
              loaded.Items[1].Data.Background && loaded.Items[1].Data.TargetApp == p.TargetApp, "backup recovery");
        Plans.Save(path, loaded);
        string archive = Directory.GetFiles(folder, "测试.xml.corrupt-*").Single();
        Check(File.ReadAllText(archive) == "broken" && File.ReadAllText(path + ".bak") == previous, "preserve original and backup");
        File.Delete(path);
        loaded = Plans.Load(path, out warning);
        Check(warning != null && loaded.Items[1].Title == "第二版", "missing primary");
    }

    public static void Main()
    {
        Editing();
        string root = Path.GetFullPath("test");
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Run from the project directory.");
        string folder = Path.Combine(root, "PlanTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try { Storage(folder); Migration(folder); LockedAtStartup(folder); BackgroundCopyTitles(folder); }
        finally
        {
            foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }
        Console.WriteLine("Plan tests passed: " + passed);
    }
}
