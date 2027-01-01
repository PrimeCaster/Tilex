using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Tilex
{
    public enum LayoutMode
    {
        TwoVertical = 0,     // Left | Right
        TwoHorizontal = 1,   // Top / Bottom
        ThreeLeftMain = 2,   // Big Left | Top-Right / Bottom-Right
        ThreeTopMain = 3,    // Big Top / Bottom-Left | Bottom-Right
        ThreeColumns = 4,    // Col1 | Col2 | Col3
        FourGrid = 5         // 2x2 Grid
    }

    public class LayoutMeta
    {
        public LayoutMode Mode { get; set; }
        public string DisplayName { get; set; }
        public string ShortLabel { get; set; }
        public int SlotCount { get; set; }
        public string[] SlotLabels { get; set; }

        public LayoutMeta(LayoutMode mode, string displayName, string shortLabel, int slotCount, string[] slotLabels)
        {
            Mode = mode;
            DisplayName = displayName;
            ShortLabel = shortLabel;
            SlotCount = slotCount;
            SlotLabels = slotLabels;
        }

        public static readonly LayoutMeta[] All = new LayoutMeta[]
        {
            new LayoutMeta(LayoutMode.TwoVertical,   "2-Split: Left / Right",         "2-V", 2, new string[] { "Left", "Right" }),
            new LayoutMeta(LayoutMode.TwoHorizontal, "2-Split: Top / Bottom",         "2-H", 2, new string[] { "Top", "Bottom" }),
            new LayoutMeta(LayoutMode.ThreeLeftMain, "3-Split: Main Left + 2 Right",  "3-L", 3, new string[] { "Main (Left)", "Top-Right", "Bottom-Right" }),
            new LayoutMeta(LayoutMode.ThreeTopMain,  "3-Split: Main Top + 2 Bottom",  "3-T", 3, new string[] { "Main (Top)", "Bottom-Left", "Bottom-Right" }),
            new LayoutMeta(LayoutMode.ThreeColumns,  "3-Split: 3 Columns",            "3-C", 3, new string[] { "Left", "Center", "Right" }),
            new LayoutMeta(LayoutMode.FourGrid,      "4-Split: 2x2 Grid",             "2x2", 4, new string[] { "Top-Left", "Top-Right", "Bottom-Left", "Bottom-Right" })
        };

        public static LayoutMeta Get(LayoutMode mode)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Mode == mode) return All[i];
            }
            return All[All.Length - 1];
        }
    }

    public class SlotConfig
    {
        public string Label { get; set; }
        public string ProcessName { get; set; }
        public string TitleContains { get; set; }
        public string ExecutablePath { get; set; }
        public string Arguments { get; set; }

        public SlotConfig()
        {
            Label = "";
            ProcessName = "";
            TitleContains = "";
            ExecutablePath = "";
            Arguments = "";
        }

        public SlotConfig Clone()
        {
            SlotConfig c = new SlotConfig();
            c.Label = Label;
            c.ProcessName = ProcessName;
            c.TitleContains = TitleContains;
            c.ExecutablePath = ExecutablePath;
            c.Arguments = Arguments;
            return c;
        }
    }

    public class LayoutPreset
    {
        public string Name { get; set; }
        public LayoutMode Mode { get; set; }
        public double SplitX { get; set; }       // Primary vertical split (0.15 - 0.85)
        public double SplitX2 { get; set; }      // Secondary vertical split for 3-col (0.30 - 0.90)
        public double SplitY { get; set; }       // Horizontal split (0.15 - 0.85)
        public double SplitYRight { get; set; }  // Right column Y split for 4-split optional independent? Shared SplitY keeps center crosshair clean
        public bool AutoLaunchMissing { get; set; }
        public int GapPixels { get; set; }
        public List<SlotConfig> Slots { get; set; }

        public LayoutPreset()
        {
            Name = "Untitled";
            Mode = LayoutMode.FourGrid;
            SplitX = 0.5;
            SplitX2 = 0.6667;
            SplitY = 0.5;
            SplitYRight = 0.5;
            AutoLaunchMissing = false;
            GapPixels = 4;
            Slots = new List<SlotConfig>();
        }

        public void EnsureSlotCount()
        {
            LayoutMeta meta = LayoutMeta.Get(Mode);
            if (Slots == null) Slots = new List<SlotConfig>();
            while (Slots.Count < meta.SlotCount)
            {
                SlotConfig sc = new SlotConfig();
                sc.Label = meta.SlotLabels[Slots.Count];
                Slots.Add(sc);
            }
            for (int i = 0; i < meta.SlotCount; i++)
            {
                Slots[i].Label = meta.SlotLabels[i];
            }
        }

        public void ResetRatiosEqual()
        {
            SplitX = (Mode == LayoutMode.ThreeColumns) ? (1.0 / 3.0) : 0.5;
            SplitX2 = 2.0 / 3.0;
            SplitY = 0.5;
            SplitYRight = 0.5;
        }

        public LayoutPreset Clone()
        {
            LayoutPreset p = new LayoutPreset();
            p.Name = Name;
            p.Mode = Mode;
            p.SplitX = SplitX;
            p.SplitX2 = SplitX2;
            p.SplitY = SplitY;
            p.SplitYRight = SplitYRight;
            p.AutoLaunchMissing = AutoLaunchMissing;
            p.GapPixels = GapPixels;
            if (Slots != null)
            {
                for (int i = 0; i < Slots.Count; i++)
                {
                    p.Slots.Add(Slots[i].Clone());
                }
            }
            return p;
        }
    }

    public class PresetStoreData
    {
        public string LastPresetName { get; set; }
        public bool ShowDividersAfterApply { get; set; }
        public bool KeepGroupTogether { get; set; }
        public int MonitorIndex { get; set; }
        public List<SlotConfig> LastAppliedSlots { get; set; }
        public List<LayoutPreset> Presets { get; set; }

        public PresetStoreData()
        {
            LastPresetName = "AI Game Dev";
            ShowDividersAfterApply = true;
            KeepGroupTogether = true;
            MonitorIndex = 0;
            LastAppliedSlots = new List<SlotConfig>();
            Presets = new List<LayoutPreset>();
        }
    }

    public static class PresetStore
    {
        public static string GetStorePath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string parentDir = exeDir;
            DirectoryInfo di = new DirectoryInfo(exeDir);
            if (di.Name.Equals("bin", StringComparison.OrdinalIgnoreCase) && di.Parent != null)
            {
                parentDir = di.Parent.FullName;
            }
            return Path.Combine(parentDir, "presets.json");
        }

        public static PresetStoreData Load()
        {
            string path = GetStorePath();
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    PresetStoreData data = ser.Deserialize<PresetStoreData>(json);
                    if (data != null && data.Presets != null && data.Presets.Count > 0)
                    {
                        for (int i = 0; i < data.Presets.Count; i++)
                        {
                            data.Presets[i].EnsureSlotCount();
                        }
                        return data;
                    }
                }
                catch
                {
                    // Fall through to default preset if file is corrupt
                }
            }

            PresetStoreData defaults = CreateDefaults();
            Save(defaults);
            return defaults;
        }

        public static void Save(PresetStoreData data)
        {
            string path = GetStorePath();
            JavaScriptSerializer ser = new JavaScriptSerializer();
            string raw = ser.Serialize(data);
            string pretty = PrettyPrintJson(raw);
            File.WriteAllText(path, pretty);
        }

        public static PresetStoreData CreateDefaults()
        {
            PresetStoreData data = new PresetStoreData();
            data.LastPresetName = "AI Game Dev";
            data.ShowDividersAfterApply = true;
            data.MonitorIndex = 0;

            LayoutPreset gameDev = new LayoutPreset();
            gameDev.Name = "AI Game Dev";
            gameDev.Mode = LayoutMode.FourGrid;
            gameDev.SplitX = 0.5;
            gameDev.SplitY = 0.5;
            gameDev.AutoLaunchMissing = false;
            gameDev.GapPixels = 4;

            SlotConfig s1 = new SlotConfig();
            s1.Label = "Top-Left";
            s1.ProcessName = "blender";
            s1.ExecutablePath = @"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe";
            gameDev.Slots.Add(s1);

            SlotConfig s2 = new SlotConfig();
            s2.Label = "Top-Right";
            s2.ProcessName = "UnrealEditor";
            s2.ExecutablePath = @"E:\Unreal-Engine\UE_5.9\Engine\Binaries\Win64\UnrealEditor.exe";
            gameDev.Slots.Add(s2);

            SlotConfig s3 = new SlotConfig();
            s3.Label = "Bottom-Left";
            s3.ProcessName = "Antigravity";
            s3.ExecutablePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\Antigravity\Antigravity.exe");
            gameDev.Slots.Add(s3);

            SlotConfig s4 = new SlotConfig();
            s4.Label = "Bottom-Right";
            s4.ProcessName = "Code";
            s4.ExecutablePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\Microsoft VS Code\Code.exe");
            gameDev.Slots.Add(s4);

            data.Presets.Add(gameDev);

            LayoutPreset dual = new LayoutPreset();
            dual.Name = "Blender + Unreal (Dual)";
            dual.Mode = LayoutMode.TwoVertical;
            dual.SplitX = 0.5;
            dual.GapPixels = 4;
            dual.Slots.Add(s1.Clone());
            dual.Slots[0].Label = "Left";
            dual.Slots.Add(s2.Clone());
            dual.Slots[1].Label = "Right";
            data.Presets.Add(dual);

            return data;
        }

        private static string PrettyPrintJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(json.Length * 2);
            int indent = 0;
            bool inString = false;
            bool escaped = false;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\' && inString)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    inString = !inString;
                    sb.Append(ch);
                    continue;
                }
                if (inString)
                {
                    sb.Append(ch);
                    continue;
                }
                switch (ch)
                {
                    case '{':
                    case '[':
                        sb.Append(ch);
                        sb.Append(Environment.NewLine);
                        indent++;
                        AppendIndent(sb, indent);
                        break;
                    case '}':
                    case ']':
                        sb.Append(Environment.NewLine);
                        indent--;
                        if (indent < 0) indent = 0;
                        AppendIndent(sb, indent);
                        sb.Append(ch);
                        break;
                    case ',':
                        sb.Append(ch);
                        sb.Append(Environment.NewLine);
                        AppendIndent(sb, indent);
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        if (!char.IsWhiteSpace(ch)) sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }

        private static void AppendIndent(System.Text.StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++) sb.Append("  ");
        }
    }
}
