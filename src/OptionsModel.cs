using System;
using System.Collections.Generic;

namespace Ps2KeymapTool
{
    /// <summary>
    /// 可写选项：索引来自固件 options.h 的 OPTION_INDEX_*，
    /// gbmgr 的 -option 参数是十进制，一次写 1 字节（实测：索引 136 写 3 → 读回 3）。
    /// </summary>
    public class OptionField
    {
        public string Name;
        public int Index;
        public int Min;
        public int Max;
        public int[] ChoiceValues;
        public string[] ChoiceNames;
        public string Note;
        public Func<OptionsModel, int> Get;

        public bool IsChoice { get { return ChoiceValues != null && ChoiceValues.Length > 0; } }
    }

    /// <summary>
    /// 固件 option_info_t：-info / -getLedInfo 返回 53 字节（首字节 = size）。
    /// 结构见固件 options.h，cRGB_t 内部顺序是 g,r,b。
    /// </summary>
    public class OptionsModel
    {
        public int Length { get { return 53; } }

        public byte Num;
        public byte Mode;
        public byte Brightness;
        public byte[] Color1 = new byte[3];
        public byte[] Color2 = new byte[3];
        public byte[] Color3 = new byte[3];
        public byte[] Rainbow = new byte[21];
        public byte KeyMode;
        public byte[] ColorKey1 = new byte[3];
        public byte FadeType;
        public byte TransitionDelay;
        public byte FullLedMode;
        public byte FullLedBrightness;
        public byte EnableOption;
        public byte FnLock;
        public byte VersionMajor;
        public byte VersionMinor;
        public byte VersionPatch;
        public byte Firmware;
        public byte LockNl;
        public byte LockCl;
        public byte LockSl;
        public byte NumlockLayer;
        public byte Debounce;

        /// <summary>
        /// 固件里 enableoption 是反相掩码：位上为 1 表示该选项「关」。
        /// 0xFF = 全关（实测出厂值）；写 -option 130 1 后变成 0xF7，说明 ESC 变 ~ 打开了。
        /// </summary>
        public int EscToTilde { get { return ((EnableOption >> 3) & 1) == 0 ? 1 : 0; } }

        /// <summary>开机熄灯：反相掩码 bit5 为 0 表示「开机不点灯」。</summary>
        public int LedOffAtBoot { get { return ((EnableOption >> 5) & 1) == 0 ? 1 : 0; } }

        public static OptionsModel FromBytes(byte[] raw)
        {
            OptionsModel m = new OptionsModel();
            if (raw == null || raw.Length < 53) return m;
            m.Num = raw[1];
            m.Mode = raw[2];
            m.Brightness = raw[3];
            Array.Copy(raw, 4, m.Color1, 0, 3);
            Array.Copy(raw, 7, m.Color2, 0, 3);
            Array.Copy(raw, 10, m.Color3, 0, 3);
            Array.Copy(raw, 13, m.Rainbow, 0, 21);
            m.KeyMode = raw[34];
            Array.Copy(raw, 35, m.ColorKey1, 0, 3);
            m.FadeType = raw[38];
            m.TransitionDelay = raw[39];
            m.FullLedMode = raw[40];
            m.FullLedBrightness = raw[41];
            m.EnableOption = raw[42];
            m.FnLock = raw[43];
            m.VersionMajor = raw[44];
            m.VersionMinor = raw[45];
            m.VersionPatch = raw[46];
            m.Firmware = raw[47];
            m.LockNl = raw[48];
            m.LockCl = raw[49];
            m.LockSl = raw[50];
            m.NumlockLayer = raw[51];
            m.Debounce = raw[52];
            return m;
        }

        public string VersionText { get { return VersionMajor + "." + VersionMinor + "." + VersionPatch; } }

        /// <summary>固件里是 g,r,b，显示按 R,G,B。</summary>
        public static string RgbText(byte[] c)
        {
            if (c == null || c.Length < 3) return "-";
            return "#" + c[1].ToString("X2") + c[0].ToString("X2") + c[2].ToString("X2");
        }

        public static byte[] RgbForPaint(byte[] c)
        {
            byte[] rgb = new byte[3];
            if (c == null || c.Length < 3) return rgb;
            rgb[0] = c[1]; rgb[1] = c[0]; rgb[2] = c[2];
            return rgb;
        }

        private static readonly string[] LockLedNames = { "跟随锁定", "常亮", "常灭", "反向", "FN2 切换", "FN3 切换", "FN2+FN3 切换" };
        private static readonly int[] LockLedValues = { 0, 1, 2, 3, 4, 5, 6 };

        public static List<OptionField> WritableFields()
        {
            List<OptionField> list = new List<OptionField>();

            OptionField f = new OptionField();
            f.Name = "全灯模式"; f.Index = 0x80; f.Min = 0; f.Max = 4;
            f.ChoiceValues = new[] { 0, 1, 2, 3, 4 };
            f.ChoiceNames = new[] { "关", "呼吸", "常亮", "按下变亮", "按下变暗" };
            f.Note = "整片背光（本机蓝色灯）的亮法";
            f.Get = delegate(OptionsModel m) { return m.FullLedMode; };
            list.Add(f);

            f = new OptionField();
            f.Name = "全灯亮度"; f.Index = 0x81; f.Min = 0; f.Max = 255;
            f.Note = "0-255，越大越亮";
            f.Get = delegate(OptionsModel m) { return m.FullLedBrightness; };
            list.Add(f);

            f = new OptionField();
            f.Name = "RGB 模式"; f.Index = 0x20; f.Min = 0; f.Max = 4;
            f.ChoiceValues = new[] { 0, 1, 2, 3, 4 };
            f.ChoiceNames = new[] { "关", "彩虹", "单色 1", "单色 2", "单色 3" };
            f.Note = "轴下 RGB 灯的运行模式";
            f.Get = delegate(OptionsModel m) { return m.Mode; };
            list.Add(f);

            f = new OptionField();
            f.Name = "RGB 亮度"; f.Index = 0x40; f.Min = 1; f.Max = 255;
            f.Note = "1-255，处理为 ×3 后再限流";
            f.Get = delegate(OptionsModel m) { return m.Brightness; };
            list.Add(f);

            f = new OptionField();
            f.Name = "渐变方式"; f.Index = 0x23; f.Min = 0; f.Max = 4;
            f.ChoiceValues = new[] { 0, 1, 2, 3, 4 };
            f.ChoiceNames = new[] { "淡入淡出", "立即切换", "逐个点亮", "静态", "流动" };
            f.Note = "多色之间的过渡方式";
            f.Get = delegate(OptionsModel m) { return m.FadeType; };
            list.Add(f);

            f = new OptionField();
            f.Name = "按键联动"; f.Index = 0x21; f.Min = 0; f.Max = 2;
            f.ChoiceValues = new[] { 0, 1, 2 };
            f.ChoiceNames = new[] { "关", "按下变色", "按下反色" };
            f.Note = "按键时 RGB 灯的反应";
            f.Get = delegate(OptionsModel m) { return m.KeyMode; };
            list.Add(f);

            f = new OptionField();
            f.Name = "灯珠数量"; f.Index = 0x30; f.Min = 2; f.Max = 24;
            f.ChoiceValues = new[] { 2, 4, 8, 10, 12, 16, 20, 24 };
            f.ChoiceNames = new[] { "2", "4", "8", "10", "12", "16", "20", "24" };
            f.Note = "参与 RGB 运算的灯珠数";
            f.Get = delegate(OptionsModel m) { return m.Num; };
            list.Add(f);

            f = new OptionField();
            f.Name = "过渡延迟"; f.Index = 0x84; f.Min = 0; f.Max = 250;
            f.Note = "0-250，越大渐变越慢";
            f.Get = delegate(OptionsModel m) { return m.TransitionDelay; };
            list.Add(f);

            f = new OptionField();
            f.Name = "防抖值"; f.Index = 0x89; f.Min = 0; f.Max = 255;
            f.Note = "越小越灵敏；手感连击时再加大";
            f.Get = delegate(OptionsModel m) { return m.Debounce; };
            list.Add(f);

            f = new OptionField();
            f.Name = "数字键层"; f.Index = 0x88; f.Min = 0; f.Max = 4;
            f.ChoiceValues = new[] { 0, 1, 2, 3, 4 };
            f.ChoiceNames = new[] { "不切换", "层 1", "层 2", "层 3", "层 4" };
            f.Note = "NumLock 打开时自动切到哪层";
            f.Get = delegate(OptionsModel m) { return m.NumlockLayer; };
            list.Add(f);

            f = new OptionField();
            f.Name = "ESC 变 ~"; f.Index = 0x82; f.Min = 0; f.Max = 1;
            f.ChoiceValues = new[] { 0, 1 };
            f.ChoiceNames = new[] { "关", "开" };
            f.Note = "开启后 Esc 直接出 ~（反引号键）";
            f.Get = delegate(OptionsModel m) { return m.EscToTilde; };
            list.Add(f);

            f = new OptionField();
            f.Name = "开机熄灯"; f.Index = 0x8B; f.Min = 0; f.Max = 1;
            f.ChoiceValues = new[] { 0, 1 };
            f.ChoiceNames = new[] { "否（开机点灯）", "是（开机熄灯）" };
            f.Note = "上电默认灯态，之后可用 RGB 模式键切换";
            f.Get = delegate(OptionsModel m) { return m.LedOffAtBoot; };
            list.Add(f);

            f = new OptionField();
            f.Name = "NumLock 灯"; f.Index = 0x85; f.Min = 0; f.Max = 6;
            f.ChoiceValues = LockLedValues; f.ChoiceNames = LockLedNames;
            f.Note = "指示灯行为";
            f.Get = delegate(OptionsModel m) { return m.LockNl; };
            list.Add(f);

            f = new OptionField();
            f.Name = "CapsLock 灯"; f.Index = 0x86; f.Min = 0; f.Max = 6;
            f.ChoiceValues = LockLedValues; f.ChoiceNames = LockLedNames;
            f.Note = "指示灯行为";
            f.Get = delegate(OptionsModel m) { return m.LockCl; };
            list.Add(f);

            f = new OptionField();
            f.Name = "ScrollLock 灯"; f.Index = 0x87; f.Min = 0; f.Max = 6;
            f.ChoiceValues = LockLedValues; f.ChoiceNames = LockLedNames;
            f.Note = "指示灯行为";
            f.Get = delegate(OptionsModel m) { return m.LockSl; };
            list.Add(f);

            return list;
        }
    }
}
