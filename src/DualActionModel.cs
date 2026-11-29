using System;
using System.Collections.Generic;

namespace Ps2KeymapTool
{
    /// <summary>
    /// 双动键：每项 2 字节 [组合键][单按]，共 24 项。
    /// 固件 dualaction.c：组合键在 DUALACTION_ADDRESS + i*2，单按在 +1；
    /// 键位里把某键写成 214..237（Dual Act1..24）即启用对应项。
    /// </summary>
    public class DualActionEntry
    {
        public byte Compound;
        public byte Alone;

        public DualActionEntry(byte compound, byte alone)
        {
            Compound = compound;
            Alone = alone;
        }

        /// <summary>板内空槽位是 0xFF（未写入）。</summary>
        public bool IsUnset { get { return Compound == 0xFF && Alone == 0xFF; } }

        public DualActionEntry Clone() { return new DualActionEntry(Compound, Alone); }
    }

    public class DualActionModel
    {
        public const int Count = ProtocolConstants.DualactionCount;

        public DualActionEntry[] Entries = new DualActionEntry[Count];

        /// <summary>组合键可选值，取自官方 dualaction.json 的 compoundKeys。</summary>
        public static readonly int[] CompoundValues = { 0, 254, 248, 246, 108, 104, 109, 105, 107, 103, 110, 106 };

        /// <summary>单按键常用值，取自官方 dualaction.json 的 aloneKeys。</summary>
        public static readonly int[] AloneValues = { 0, 43, 57, 44, 49, 142, 141 };

        public DualActionModel()
        {
            for (int i = 0; i < Count; i++) Entries[i] = new DualActionEntry(0xFF, 0xFF);
        }

        public static DualActionModel FromBytes(byte[] raw)
        {
            DualActionModel m = new DualActionModel();
            if (raw == null) return m;
            for (int i = 0; i < Count; i++)
            {
                int p = i * 2;
                if (p + 1 < raw.Length)
                {
                    m.Entries[i].Compound = raw[p];
                    m.Entries[i].Alone = raw[p + 1];
                }
            }
            return m;
        }

        /// <summary>整段 128 字节，未用到的尾部保持 0xFF（与出厂一致）。</summary>
        public byte[] ToBytes()
        {
            byte[] b = new byte[ProtocolConstants.DualactionBytes];
            for (int i = 0; i < b.Length; i++) b[i] = 0xFF;
            for (int i = 0; i < Count; i++)
            {
                b[i * 2] = Entries[i].Compound;
                b[i * 2 + 1] = Entries[i].Alone;
            }
            return b;
        }

        public static string CompoundName(int value)
        {
            switch (value)
            {
                case 0: return "无";
                case 254: return "FN";
                case 248: return "FN2";
                case 246: return "FN3";
                case 108: return "R Shift";
                case 104: return "L Shift";
                case 109: return "R Alt";
                case 105: return "L Alt";
                case 107: return "R Ctrl";
                case 103: return "L Ctrl";
                case 110: return "R GUI";
                case 106: return "L GUI";
                case 0xFF: return "未设置";
                default: return "组合键 " + value;
            }
        }

        public static string AloneName(int value)
        {
            if (value == 0xFF) return "未设置";
            return KeyCatalog.Label(value);
        }

        /// <summary>一句话说明：按住时配其它键走组合键，单按走单按键。</summary>
        public string Describe(int index)
        {
            DualActionEntry e = Entries[index];
            if (e.IsUnset) return "未设置";
            return "按住=" + CompoundName(e.Compound) + "，单按=" + AloneName(e.Alone);
        }
    }
}
