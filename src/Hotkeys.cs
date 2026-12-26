using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PointRunner
{
    // One instance per window, accessed only by the UI thread. A native ID
    // identifies a registered chord, not an action: two actions can swap keys.
    internal sealed class Hotkeys : IDisposable
    {
        private static readonly string[] Names = { "", "Capture", "Toggle", "StopAll", "Finish" };
        private static readonly string[] Labels = { "", "取点", "开始或暂停", "全停", "结束取点" };
        private static readonly Regex Chord = new Regex(@"\A(Ctrl\+)?(Alt\+)?(Shift\+)?(F(?:[1-9]|10|11)|[A-Z0-9])\z");
        private readonly string file;
        private readonly Func<int,uint,uint,bool> register;
        private readonly Action<int> unregister;
        private readonly Dictionary<string,int> held = new Dictionary<string,int>();
        private int nextId = 1;
        private bool disposed;
        private string[] values = Defaults;

        public static string[] Defaults { get { return new[] { "", "F6", "F8", "F9", "F7" }; } }
        public string[] Values { get { return (string[])values.Clone(); } }
        public string this[int action] { get { return values[action]; } }
        public string Problem { get; private set; }

        public Hotkeys(string file, Func<int,uint,uint,bool> register, Action<int> unregister)
        {
            this.file = file;
            this.register = register;
            this.unregister = unregister;
            Problem = "";
            try { values = Load(); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)) throw;
                Problem = "快捷键配置损坏或无法读取，暂用默认键。请打开快捷键设置检查。";
            }
            for (int i = 1; i < values.Length; i++)
                if (!Acquire(values[i])) Problem += Conflict(i, values[i]);
        }

        public bool Active(int action)
        {
            return action > 0 && action < values.Length && held.ContainsKey(values[action]);
        }

        public int ActionFor(int nativeId)
        {
            for (int i = 1; i < values.Length; i++)
            {
                int id;
                if (held.TryGetValue(values[i], out id) && id == nativeId) return i;
            }
            return 0;
        }

        public static string Validate(string[] draft)
        {
            if (draft == null || draft.Length != Names.Length) return "请设置四个快捷键。";
            for (int i = 1; i < draft.Length; i++)
            {
                var match = Chord.Match(draft[i] ?? "");
                if (!match.Success || (match.Groups[4].Length == 1 && !match.Groups[1].Success && !match.Groups[2].Success))
                    return Labels[i] + "请用 F1–F11，或为字母、数字加上 Ctrl 或 Alt。";
                if (match.Groups[2].Success && match.Groups[4].Value == "F4")
                    return "请避开用于关闭窗口的 Alt+F4。";
                int other = Array.IndexOf(draft, draft[i], 1, i - 1);
                if (other >= 1) return Labels[other] + "和" + Labels[i] + "不能同时使用 " + draft[i] + "。";
            }
            return null;
        }

        private static string Conflict(int action, string key)
        {
            return Labels[action] + "键 " + key + " 被占用或无法注册，请更换或重试。";
        }

        private bool Acquire(string key)
        {
            if (held.ContainsKey(key)) return true;
            var groups = Chord.Match(key).Groups;
            uint mods = 0x4000; // MOD_NOREPEAT
            if (groups[1].Success) mods |= 2;
            if (groups[2].Success) mods |= 1;
            if (groups[3].Success) mods |= 4;
            string vk = groups[4].Value;
            uint code = vk.Length == 1 ? vk[0] : 0x6Fu + UInt32.Parse(vk.Substring(1));
            // IDs below 0xC000 are reserved for applications. Delay reuse so
            // queued messages from retired shortcuts are normally ignored.
            if (nextId >= 0xC000) nextId = 1;
            while (held.ContainsValue(nextId)) nextId++;
            int id = nextId++;
            if (!register(id, mods, code)) return false;
            held.Add(key, id);
            return true;
        }

        private void ReleaseExcept(string[] keep)
        {
            foreach (string key in held.Keys.ToArray())
                if (!keep.Contains(key))
                {
                    unregister(held[key]);
                    held.Remove(key);
                }
        }

        public string Apply(string[] draft)
        {
            if (disposed) return "快捷键已停用。";
            string error = Validate(draft);
            if (error != null) return error;
            var next = (string[])draft.Clone();
            next[0] = "";
            // Some configured keys may have been unavailable at startup.
            var keep = held.Keys.ToArray();
            // Reserve all new keys before saving. Until the atomic replacement
            // succeeds the previous mappings, especially StopAll, remain live.
            try
            {
                for (int i = 1; i < next.Length; i++)
                    if (!Acquire(next[i])) return Conflict(i, next[i]);
                Save(next);
                keep = values = next;
                Problem = "";
                return null;
            }
            catch (IOException) { return "无法保存快捷键，请检查文件占用和目录写入权限。"; }
            catch (UnauthorizedAccessException) { return "没有权限保存快捷键，请使用可写目录。"; }
            finally { ReleaseExcept(keep); }
        }

        private string[] Load()
        {
            var saved = new string[Names.Length];
            saved[0] = "";
            using (var reader = new StreamReader(file, Encoding.UTF8))
            {
                if (reader.BaseStream.Length > 4096) throw new InvalidDataException();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var parts = line.Split('=');
                    int action = Array.IndexOf(Names, parts[0]);
                    if (parts.Length != 2 || action < 1 || saved[action] != null) throw new InvalidDataException();
                    saved[action] = parts[1];
                }
            }
            if (Validate(saved) != null) throw new InvalidDataException();
            return saved;
        }

        private void Save(string[] next)
        {
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
                    for (int i = 1; i < next.Length; i++) writer.WriteLine(Names[i] + "=" + next[i]);
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public void Dispose()
        {
            disposed = true;
            ReleaseExcept(new string[0]);
        }
    }
}
