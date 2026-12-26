using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace FPSForge
{
    public class CpuCoreInfo
    {
        public ulong Mask;
        public List<int> Logical = new List<int>();
    }

    public class CpuTopologyInfo
    {
        public int LogicalCount;
        public ulong AllMask;
        public ulong NoSmtMask;
        public bool Native;
        public List<CpuCoreInfo> Cores = new List<CpuCoreInfo>();
        public bool CanDisableSmt { get { return Native && NoSmtMask != 0 && NoSmtMask != AllMask; } }
    }

    public static class CpuAffinity
    {
        private static readonly object Sync = new object();
        private static CpuTopologyInfo _topology;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetLogicalProcessorInformation(IntPtr buffer, ref uint returnLength);

        public static CpuTopologyInfo Topology()
        {
            lock (Sync)
            {
                if (_topology == null) _topology = Detect();
                return _topology;
            }
        }

        private static ulong MaskBits(int count)
        {
            ulong mask = 0;
            for (int i = 0; i < count && i < 64; i++) mask |= 1UL << i;
            return mask;
        }

        private static CpuTopologyInfo Detect()
        {
            CpuTopologyInfo info = new CpuTopologyInfo();
            int logical = Environment.ProcessorCount;
            if (logical < 1) logical = 1;
            if (logical > 64) logical = 64;
            info.LogicalCount = logical;
            info.AllMask = MaskBits(logical);
            if (IntPtr.Size == 8)
            {
                uint len = 0;
                GetLogicalProcessorInformation(IntPtr.Zero, ref len);
                if (len > 0)
                {
                    IntPtr buffer = Marshal.AllocHGlobal((int)len);
                    try
                    {
                        uint got = len;
                        if (GetLogicalProcessorInformation(buffer, ref got) && got % 32 == 0)
                        {
                            for (int off = 0; off + 32 <= (int)got; off += 32)
                            {
                                ulong mask = (ulong)Marshal.ReadInt64(buffer, off);
                                int relationship = Marshal.ReadInt32(buffer, off + 8);
                                if (relationship != 0) continue; // RelationProcessorCore
                                mask &= info.AllMask;
                                if (mask == 0) continue;
                                CpuCoreInfo core = new CpuCoreInfo();
                                core.Mask = mask;
                                for (int i = 0; i < logical; i++) if ((mask & (1UL << i)) != 0) core.Logical.Add(i);
                                if (core.Logical.Count > 0) info.Cores.Add(core);
                            }
                        }
                    }
                    catch { info.Cores.Clear(); }
                    finally { Marshal.FreeHGlobal(buffer); }
                }
            }

            if (info.Cores.Count > 0)
            {
                info.Cores.Sort(delegate(CpuCoreInfo a, CpuCoreInfo b) { return a.Logical[0].CompareTo(b.Logical[0]); });
                info.Native = true;
                ulong all = 0, noSmt = 0;
                foreach (CpuCoreInfo core in info.Cores)
                {
                    all |= core.Mask;
                    noSmt |= 1UL << core.Logical[0];
                }
                info.AllMask = all;
                info.NoSmtMask = noSmt;
                info.LogicalCount = 0;
                foreach (CpuCoreInfo core in info.Cores) info.LogicalCount += core.Logical.Count;
            }
            else
            {
                CpuCoreInfo allCore = new CpuCoreInfo();
                allCore.Mask = info.AllMask;
                for (int i = 0; i < info.LogicalCount; i++) allCore.Logical.Add(i);
                info.Cores.Add(allCore);
                info.Native = false;
                info.NoSmtMask = info.AllMask;
            }
            return info;
        }

        public static int CountBits(ulong mask)
        {
            int n = 0;
            for (int i = 0; i < 64; i++) if ((mask & (1UL << i)) != 0) n++;
            return n;
        }

        public static string FormatHex(ulong mask)
        {
            return mask.ToString("X", CultureInfo.InvariantCulture);
        }

        public static bool TryParseHex(string text, out ulong mask)
        {
            mask = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            return ulong.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out mask);
        }

        public static string GetMode(GameEntry g)
        {
            if (g == null || string.IsNullOrEmpty(g.CpuMode)) return "all";
            return g.CpuMode.ToLowerInvariant();
        }

        public static bool HasCustomAffinity(GameEntry g)
        {
            string mode = GetMode(g);
            if (mode == "all") return false;
            if (mode == "nosmt") return true;
            if (mode == "manual") return !string.IsNullOrEmpty(g.CpuMask);
            return false;
        }

        public static bool TryResolve(GameEntry g, out CpuTopologyInfo topology, out ulong mask, out string error)
        {
            topology = Topology();
            mask = 0;
            error = null;
            string mode = GetMode(g);
            if (mode == "all") { mask = topology.AllMask; return true; }
            if (mode == "nosmt")
            {
                if (!topology.Native || topology.NoSmtMask == 0)
                {
                    error = "Не вдалося визначити фізичні ядра CPU";
                    return false;
                }
                mask = topology.NoSmtMask;
                return true;
            }
            if (mode == "manual")
            {
                ulong parsed;
                if (!TryParseHex(g == null ? null : g.CpuMask, out parsed))
                {
                    error = "Некоректна маска потоків CPU";
                    return false;
                }
                mask = parsed & topology.AllMask;
                if (mask == 0)
                {
                    error = "У профілі не вибрано жодного потоку CPU";
                    return false;
                }
                return true;
            }
            error = "Невідомий режим потоків CPU";
            return false;
        }

        public static string SelectedList(ulong mask, int logicalCount)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < logicalCount && i < 64; i++) if ((mask & (1UL << i)) != 0) ids.Add(i.ToString(CultureInfo.InvariantCulture));
            return string.Join(", ", ids.ToArray());
        }

        public static string Summary(GameEntry g)
        {
            CpuTopologyInfo topo = Topology();
            string mode = GetMode(g);
            if (mode == "all") return "Усі потоки (" + topo.LogicalCount + ")";
            if (mode == "nosmt") return topo.CanDisableSmt ? "Без SMT (" + CountBits(topo.NoSmtMask) + " із " + topo.LogicalCount + ")" : "Без SMT недоступно";
            if (mode == "manual")
            {
                ulong parsed; if (TryParseHex(g.CpuMask, out parsed))
                {
                    ulong mask = parsed & topo.AllMask;
                    return "Вручну: " + CountBits(mask) + " із " + topo.LogicalCount;
                }
                return "Вручну (некоректна маска)";
            }
            return "Невідомий режим";
        }
    }

    public class LoweredProcessRecord
    {
        public int Pid;
        public string Name;
        public long StartTicks;
        public ProcessPriorityClass Original;
    }

    public static class GameBoost
    {
        private static int PriorityRank(ProcessPriorityClass p)
        {
            switch (p)
            {
                case ProcessPriorityClass.Idle: return 0;
                case ProcessPriorityClass.BelowNormal: return 1;
                case ProcessPriorityClass.Normal: return 2;
                case ProcessPriorityClass.AboveNormal: return 3;
                case ProcessPriorityClass.High: return 4;
                case ProcessPriorityClass.RealTime: return 5;
                default: return 2;
            }
        }

        // Знижує пріоритет уже запущених процесів із вибраних груп до BelowNormal.
        // Повертає кількість успішно змінених процесів; записи потрібні для відновлення.
        public static int LowerBackgroundProcesses(IEnumerable<string> names, IEnumerable<int> excludedPids, List<LoweredProcessRecord> records)
        {
            if (names == null || records == null) return 0;
            HashSet<string> wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names)
                if (!string.IsNullOrEmpty(n) && !BackgroundProcessManager.IsProtectedProcessName(n)) wanted.Add(n);
            if (wanted.Count == 0) return 0;
            HashSet<int> excluded = new HashSet<int>();
            if (excludedPids != null) foreach (int id in excludedPids) excluded.Add(id);
            excluded.Add(Process.GetCurrentProcess().Id);
            HashSet<int> recorded = new HashSet<int>();
            foreach (LoweredProcessRecord r in records) recorded.Add(r.Pid);
            int changed = 0;
            foreach (string name in wanted)
            {
                Process[] ps = null;
                try { ps = Process.GetProcessesByName(name); } catch { continue; }
                foreach (Process p in ps)
                {
                    try
                    {
                        int pid = p.Id;
                        if (excluded.Contains(pid) || recorded.Contains(pid)) continue;
                        string actual = p.ProcessName;
                        if (BackgroundProcessManager.IsProtectedProcessName(actual)) continue;
                        ProcessPriorityClass original;
                        try { original = p.PriorityClass; } catch { continue; }
                        if (PriorityRank(original) <= PriorityRank(ProcessPriorityClass.BelowNormal)) continue;
                        long ticks = 0;
                        try { ticks = p.StartTime.Ticks; } catch { }
                        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { continue; }
                        LoweredProcessRecord record = new LoweredProcessRecord();
                        record.Pid = pid; record.Name = actual; record.StartTicks = ticks; record.Original = original;
                        records.Add(record); recorded.Add(pid); changed++;
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
            }
            return changed;
        }

        public static int RestoreBackgroundProcesses(List<LoweredProcessRecord> records)
        {
            if (records == null) return 0;
            int restored = 0;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                LoweredProcessRecord r = records[i];
                try
                {
                    using (Process p = Process.GetProcessById(r.Pid))
                    {
                        if (!string.Equals(p.ProcessName, r.Name, StringComparison.OrdinalIgnoreCase)) continue;
                        long ticks = 0;
                        try { ticks = p.StartTime.Ticks; } catch { }
                        if (r.StartTicks != 0 && ticks != 0 && ticks != r.StartTicks) continue;
                        try { p.PriorityClass = r.Original; restored++; } catch { }
                    }
                }
                catch (ArgumentException) { }
                catch { }
            }
            records.Clear();
            return restored;
        }
    }
}
