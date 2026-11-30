using System.Collections.Generic;

namespace Ps2KeymapTool
{
    /// <summary>
    /// 参数来自官方 json/bootMapper.json、固件 ps2avrU options.h 与板内实测读回长度。
    /// 目标板：ps2avrGB, VID 0x20A0, PID 0x422D。
    /// </summary>
    public static class ProtocolConstants
    {
        public const int VendorId = 0x20A0;
        public const int ProductId = 0x422D;

        public const int Layers = 4;
        public const int Columns = 8;
        public const int Rows = 15;
        public const int Keys = Rows * Columns;

        /// <summary>键位 Flash 段地址，官方 startAddress 6600。</summary>
        public const int KeymapAddress = 0x6600;

        /// <summary>双动键 Flash 段地址，官方 startAddress 6580，24 组，共 128 字节。</summary>
        public const int DualactionAddress = 0x6580;
        public const int DualactionCount = 24;
        public const int DualactionBytes = 128;

        /// <summary>自定义宏 Flash 段地址，官方 startAddress 6800，12 个，每个 168 字节。</summary>
        public const int CustomMacroAddress = 0x6800;
        public const int CustomMacroCount = 12;
        public const int CustomMacroLength = 168;
        public const int CustomMacroBytes = CustomMacroCount * CustomMacroLength;

        /// <summary>快速宏在 EEPROM 中，12 个，每个 48 字节；文件格式为 JSON：hexData + delays。</summary>
        public const int QuickMacroCount = 12;
        public const int QuickMacroLength = 48;
        public const int QuickMacroBytes = QuickMacroCount * QuickMacroLength;

        /// <summary>
        /// 键值 → 宏槽位的起点（固件 keymap.h）：
        /// KEY_CST_MAC1 = 189 … 200 对应自定义宏 1..12；
        /// KEY_MAC1 = 201 … 212 对应快速宏 1..12；
        /// KEY_dualAction = 213，214..237 对应 Dual Act1..24。
        /// </summary>
        public const int CustomMacroKeyFirst = 189;
        public const int QuickMacroKeyFirst = 201;
        public const int DualActionKeyFirst = 214;

        /// <summary>
        /// 本机 np21 实物占用的 8×15 固件矩阵槽位。
        /// 顺序：4 列 × 6 排；长键由重复槽位镜像，不单独生成按钮。
        /// </summary>
        public static readonly int[] PhysicalSlots = new[]
        {
            0, 1, 2, 3,
            8, 9, 10, 11,
            16, 17, 18, 19,
            24, 25, 26,
            32, 33, 34, 35,
            40, 42
        };

        /// <summary>长键重复扫描槽位 -> 主槽位。</summary>
        public static readonly Dictionary<int, int> DuplicateSlots = new Dictionary<int, int>
        {
            { 27, 19 },   // 加号重复槽
            { 41, 35 },   // 回车重复槽
            { 43, 35 }    // 另一款 24 键布局中的回车重复槽
        };
    }
}
