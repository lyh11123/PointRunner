using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace PointRunner
{
    public sealed class NamedPlan
    {
        public string Title;
        public Plan Data = new Plan();
        public override string ToString() { return Title; }
    }

    public sealed class Library
    {
        public List<NamedPlan> Items = new List<NamedPlan>();
        public int Selected = 0;
        // Session only. An unreadable file may contain newer plans than the fallback.
        internal string SaveBlockReason { get; set; }

        internal string BackgroundCopyTitle()
        {
            const string suffix = " · 后台";
            string title = Items[Selected].Title;
            string extra = suffix;
            for (int i = 2; ; i++)
            {
                int length = Math.Min(32 - extra.Length, title.Length);
                // An unpaired UTF-16 surrogate would prevent saving the whole XML library.
                if (length > 0 && Char.IsHighSurrogate(title[length - 1])) length--;
                string candidate = title.Substring(0, length).TrimEnd() + extra;
                if (!Items.Exists(item => String.Equals(item.Title, candidate, StringComparison.OrdinalIgnoreCase)))
                    return candidate;
                extra = suffix + " " + i;
            }
        }
    }

    public static class Plans
    {
        public static Plan Copy(Plan p)
        {
            Plan result = new Plan {
                Rounds = p.Rounds, Forever = p.Forever, Background = p.Background,
                TargetApp = p.TargetApp, ClientWidth = p.ClientWidth, ClientHeight = p.ClientHeight
            };
            foreach (ClickStep s in p.Steps) result.Steps.Add(Copy(s));
            return result;
        }

        public static ClickStep Copy(ClickStep s)
        {
            return new ClickStep {
                X = s.X, Y = s.Y, Button = s.Button, Name = s.Name,
                Count = s.Count, IntervalMs = s.IntervalMs, AfterMs = s.AfterMs,
                Group = s.Group, Repeat = s.Repeat
            };
        }

        // 所有范围均从 0 开始，包含首尾。调用前各组须连续且组号互异。
        private static bool ValidRange(Plan p, int first, int last)
        {
            return p != null && p.Steps != null && first >= 0 && first <= last && last < p.Steps.Count;
        }

        // i 为插入位置。两个同组步骤之间不能插入其他组或独立步骤。
        private static bool Boundary(List<ClickStep> rows, int i)
        {
            return i == 0 || i == rows.Count || rows[i].Group == 0 || rows[i].Group != rows[i - 1].Group;
        }

        private static HashSet<int> UsedGroups(List<ClickStep> rows)
        {
            HashSet<int> ids = new HashSet<int>();
            foreach (ClickStep row in rows) ids.Add(row.Group);
            return ids;
        }

        private static int FreeGroup(HashSet<int> used, int start)
        {
            while (used.Contains(start)) start++;
            return start;
        }

        public static string SetGroup(Plan p, int first, int last, int repeat)
        {
            if (!ValidRange(p, first, last)) return "请先选择连续的步骤。";
            if (repeat < 2 || repeat > 999999) return "组循环次数须为 2 到 999999，包含首次执行。";
            List<ClickStep> rows = p.Steps;
            int id = rows[first].Group;
            const string overlap = "选区与已有循环组重叠。请选择完整的一组修改次数，或先解除分组。";
            if (!Boundary(rows, first) || !Boundary(rows, last + 1)) return overlap;
            for (int i = first; i <= last; i++)
                if (rows[i].Group != id) return overlap;

            if (id == 0) id = FreeGroup(UsedGroups(rows), 1);
            for (int i = first; i <= last; i++)
            {
                rows[i].Group = id;
                rows[i].Repeat = repeat;
            }
            return null;
        }

        // 选中任意成员即可解除整组。删除部分成员时，即使只剩一步也保留循环。
        public static void Ungroup(Plan p, int index)
        {
            if (!ValidRange(p, index, index)) return;
            int id = p.Steps[index].Group;
            if (id == 0) return;
            foreach (ClickStep row in p.Steps)
                if (row.Group == id) { row.Group = 0; row.Repeat = 1; }
        }

        public static void Remove(Plan p, int first, int last)
        {
            if (ValidRange(p, first, last)) p.Steps.RemoveRange(first, last - first + 1);
        }

        // 完整选区与相邻的一步或一整组交换。组内选区只能在本组中移动一步。
        // 返回移动后的首行，下标无效或操作会拆组时返回 -1，原方案不变。
        public static int Move(Plan p, int first, int last, int direction)
        {
            if (!ValidRange(p, first, last) || (direction != -1 && direction != 1)) return -1;
            List<ClickStep> rows = p.Steps;
            int neighbor = direction < 0 ? first - 1 : last + 1;
            if (neighbor < 0 || neighbor >= rows.Count) return -1;
            int destination = first + direction;
            if (!Boundary(rows, first) || !Boundary(rows, last + 1))
            {
                int id = rows[first].Group;
                if (id == 0 || rows[last].Group != id || rows[neighbor].Group != id) return -1;
            }
            else if (direction < 0)
            {
                while (!Boundary(rows, destination)) destination--;
            }
            else
            {
                while (!Boundary(rows, neighbor + 1)) { neighbor++; destination++; }
            }

            List<ClickStep> selection = rows.GetRange(first, last - first + 1);
            rows.RemoveRange(first, selection.Count);
            rows.InsertRange(destination, selection);
            return destination;
        }

        // 紧接选区插入深拷贝，返回副本首行。完整组另编号，组内部分副本仍属原组。
        // 选区跨组且包含不完整的组，或下标无效时，返回 -1，原方案不变。
        public static int Duplicate(Plan p, int first, int last)
        {
            if (!ValidRange(p, first, last)) return -1;
            List<ClickStep> rows = p.Steps;
            bool partial = !Boundary(rows, first) || !Boundary(rows, last + 1);
            if (partial && (rows[first].Group == 0 || rows[first].Group != rows[last].Group)) return -1;

            List<ClickStep> copies = new List<ClickStep>();
            HashSet<int> used = UsedGroups(rows);
            int newId = 0;
            for (int i = first; i <= last; i++)
            {
                ClickStep row = Copy(rows[i]);
                if (!partial && row.Group != 0)
                {
                    if (Boundary(rows, i)) newId = FreeGroup(used, newId + 1);
                    row.Group = newId;
                }
                copies.Add(row);
            }
            rows.InsertRange(last + 1, copies);
            return last + 1;
        }

        // 固定版本、元素和字段。缺失的坐标、次数等不能被默认值悄悄补齐。
        private static void Validate(Library lib)
        {
            if (lib == null || lib.Items == null || lib.Selected < 0 || lib.Selected >= lib.Items.Count)
                throw new InvalidDataException("方案列表或选中的方案无效。");
            foreach (NamedPlan item in lib.Items)
            {
                if (item == null || String.IsNullOrWhiteSpace(item.Title) || item.Data == null || item.Data.Steps == null)
                    throw new InvalidDataException("方案名称或内容缺失。");
                Plan plan = item.Data;
                if (plan.Rounds < 1 || plan.Rounds > 999999)
                    throw new InvalidDataException("总轮数应为 1 到 999999。");
                if (plan.ClientWidth < 0 || plan.ClientHeight < 0)
                    throw new InvalidDataException("窗口客户区尺寸不能为负数。");
                // 未绑定的方案允许应用名为空、尺寸为零。坐标是否可用在运行前检查。
                if (plan.Steps.Count > 0)
                {
                    string error = Engine.Validate(plan, false);
                    if (error != null) throw new InvalidDataException(item.Title + "：" + error);
                }
            }
        }

        private static void CheckNode(XmlNode node, string tag, int attributes)
        {
            if (node == null || node.NodeType != XmlNodeType.Element ||
                node.Name != tag || node.Attributes.Count != attributes)
                throw new InvalidDataException(tag + " 的格式无效。");
        }

        private static string Field(XmlNode node, string name)
        {
            XmlAttribute attr = node.Attributes[name];
            if (attr == null) throw new InvalidDataException("缺少字段 " + name + "。");
            return attr.Value;
        }

        private static int Number(XmlNode node, string name)
        {
            return XmlConvert.ToInt32(Field(node, name));
        }

        private static Library Read(string path)
        {
            XmlReaderSettings settings = new XmlReaderSettings {
                XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit,
                IgnoreComments = true, IgnoreWhitespace = true, IgnoreProcessingInstructions = true
            };
            XmlDocument doc = new XmlDocument { XmlResolver = null };
            using (FileStream input = File.OpenRead(path))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);

            XmlElement root = doc.DocumentElement;
            CheckNode(root, "Library", 2);
            string version = Field(root, "version");
            if (version != "1" && version != "2") throw new InvalidDataException("无法识别的方案文件版本。");
            Library lib = new Library { Selected = Number(root, "selected") };
            foreach (XmlNode item in root.ChildNodes)
            {
                CheckNode(item, "Plan", version == "1" ? 3 : 7);
                NamedPlan named = new NamedPlan { Title = Field(item, "title") };
                named.Data.Rounds = Number(item, "rounds");
                named.Data.Forever = XmlConvert.ToBoolean(Field(item, "forever"));
                // v1 只记录了屏幕坐标，保留前台模式，不能按窗口坐标解释。
                if (version == "2")
                {
                    named.Data.Background = XmlConvert.ToBoolean(Field(item, "background"));
                    named.Data.TargetApp = Field(item, "targetApp");
                    named.Data.ClientWidth = Number(item, "clientWidth");
                    named.Data.ClientHeight = Number(item, "clientHeight");
                }
                foreach (XmlNode row in item.ChildNodes)
                {
                    CheckNode(row, "Step", 9);
                    if (row.HasChildNodes) throw new InvalidDataException("步骤内不能包含其他内容。");
                    named.Data.Steps.Add(new ClickStep {
                        Name = Field(row, "name"), X = Number(row, "x"), Y = Number(row, "y"),
                        Button = Number(row, "button"), Count = Number(row, "count"),
                        IntervalMs = Number(row, "intervalMs"), AfterMs = Number(row, "afterMs"),
                        Group = Number(row, "group"), Repeat = Number(row, "repeat")
                    });
                }
                lib.Items.Add(named);
            }
            Validate(lib);
            return lib;
        }

        private static void Write(Stream output, Library lib)
        {
            XmlWriterSettings settings = new XmlWriterSettings {
                Encoding = new UTF8Encoding(false), Indent = true, NewLineHandling = NewLineHandling.Entitize
            };
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("Library");
                writer.WriteAttributeString("version", "2");
                writer.WriteAttributeString("selected", XmlConvert.ToString(lib.Selected));
                foreach (NamedPlan item in lib.Items)
                {
                    writer.WriteStartElement("Plan");
                    writer.WriteAttributeString("title", item.Title);
                    writer.WriteAttributeString("rounds", XmlConvert.ToString(item.Data.Rounds));
                    writer.WriteAttributeString("forever", XmlConvert.ToString(item.Data.Forever));
                    // 只记录应用标识与客户区尺寸，窗口句柄和窗口标题仅供当次运行使用。
                    writer.WriteAttributeString("background", XmlConvert.ToString(item.Data.Background));
                    writer.WriteAttributeString("targetApp", item.Data.TargetApp);
                    writer.WriteAttributeString("clientWidth", XmlConvert.ToString(item.Data.ClientWidth));
                    writer.WriteAttributeString("clientHeight", XmlConvert.ToString(item.Data.ClientHeight));
                    foreach (ClickStep s in item.Data.Steps)
                    {
                        writer.WriteStartElement("Step");
                        writer.WriteAttributeString("name", s.Name);
                        writer.WriteAttributeString("x", XmlConvert.ToString(s.X));
                        writer.WriteAttributeString("y", XmlConvert.ToString(s.Y));
                        writer.WriteAttributeString("button", XmlConvert.ToString(s.Button));
                        writer.WriteAttributeString("count", XmlConvert.ToString(s.Count));
                        writer.WriteAttributeString("intervalMs", XmlConvert.ToString(s.IntervalMs));
                        writer.WriteAttributeString("afterMs", XmlConvert.ToString(s.AfterMs));
                        writer.WriteAttributeString("group", XmlConvert.ToString(s.Group));
                        writer.WriteAttributeString("repeat", XmlConvert.ToString(s.Repeat));
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
        }

        private static bool InvalidFile(Exception ex)
        {
            return ex is XmlException || ex is InvalidDataException || ex is FormatException || ex is OverflowException;
        }

        private static Library TryRead(string path, out Exception error)
        {
            error = null;
            try { return Read(path); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (Exception ex)
            {
                if (!InvalidFile(ex) && !(ex is IOException) && !(ex is UnauthorizedAccessException)) throw;
                error = ex;
                return null;
            }
        }

        public static Library Load(string path, out string warning)
        {
            warning = null;
            Exception error, backupError;
            Library lib = TryRead(path, out error);
            if (lib != null) return lib;
            lib = TryRead(path + ".bak", out backupError);
            if (lib != null || error != null || backupError != null)
            {
                warning = error == null ? "找不到方案文件。" : "读取方案文件失败：" + error.Message;
                if (backupError != null) warning += "\r\n读取备份失败：" + backupError.Message;
                warning += lib != null ? "\r\n已从 .bak 备份恢复。" : "\r\n已打开空白方案。";
            }
            if (lib == null)
            {
                lib = new Library();
                lib.Items.Add(new NamedPlan { Title = "默认方案", Data = new Plan { Background = true } });
            }
            if ((error != null && !InvalidFile(error)) || (backupError != null && !InvalidFile(backupError)))
            {
                lib.SaveBlockReason = "方案文件或备份暂时无法访问，本次只读。请检查文件占用和权限后重新打开连点器。";
                warning = lib.SaveBlockReason + "\r\n" + warning;
            }
            else if (error != null) warning += "\r\n下次保存时，损坏的原文件将保留为 .corrupt-*。";
            return lib;
        }

        public static void Save(string path, Library lib)
        {
            if (lib != null && lib.SaveBlockReason != null) throw new IOException(lib.SaveBlockReason);
            Validate(lib);
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string suffix = Guid.NewGuid().ToString("N");
            string temp = path + "." + suffix + ".tmp";
            try
            {
                using (FileStream output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Write(output, lib);
                    output.Flush(true);
                }

                if (!File.Exists(path))
                {
                    File.Move(temp, path);
                    return;
                }
                // 替换前核实原件。损坏的文件独立留存，不覆盖可用备份。
                // 读取时遇到锁定、权限等 I/O 错误则放弃保存，保留原件。
                string backup = path + ".bak";
                try { Read(path); }
                catch (Exception ex)
                {
                    if (!InvalidFile(ex)) throw;
                    backup = path + ".corrupt-" + suffix;
                }
                File.Replace(temp, path, backup);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
