using System;
using System.Collections.Generic;

namespace Ps2KeymapTool
{
    public class MacroEvent
    {
        public int KeyCode;
        public bool IsDown;
        public int DelayTenths;
        /// <summary>控制字节的 bit7 原样保留。固件 custommacro.c 并不读这一位（按下/松开按出现顺序判定），回写时不破坏原数据。</summary>
        public bool DownBit;

        public MacroEvent() { }

        public MacroEvent(int keyCode, bool isDown, int delayTenths)
        {
            KeyCode = keyCode;
            IsDown = isDown;
            DownBit = isDown;
            DelayTenths = Math.Max(0, Math.Min(127, delayTenths));
        }

        public byte ControlByte
        {
            get
            {
                byte b = (byte)(DelayTenths & 0x7F);
                if (DownBit) b |= 0x80;
                return b;
            }
        }
    }

    public class CustomMacroModel
    {
        public List<MacroEvent>[] Macros;

        public CustomMacroModel()
        {
            Macros = new List<MacroEvent>[ProtocolConstants.CustomMacroCount];
            for (int i = 0; i < Macros.Length; i++) Macros[i] = new List<MacroEvent>();
        }

        public static CustomMacroModel FromBytes(byte[] raw)
        {
            CustomMacroModel m = new CustomMacroModel();
            if (raw == null) return m;

            for (int macro = 0; macro < ProtocolConstants.CustomMacroCount; macro++)
            {
                int start = macro * ProtocolConstants.CustomMacroLength;
                // 固件 custommacro.c → pushMacroKeyIndex()：同键首次出现=按下、再次=松开，bit7 不参与判定。
                List<int> pressed = new List<int>();
                for (int i = 0; i + 1 < ProtocolConstants.CustomMacroLength; i += 2)
                {
                    int key = raw[start + i];
                    if (key == 0 || key == 255) break;
                    byte control = raw[start + i + 1];
                    int idx = pressed.IndexOf(key);
                    bool down;
                    if (idx >= 0) { pressed.RemoveAt(idx); down = false; }
                    else { pressed.Add(key); down = true; }
                    MacroEvent ev = new MacroEvent(key, down, control & 0x7F);
                    ev.DownBit = (control & 0x80) != 0;
                    m.Macros[macro].Add(ev);
                }
            }
            return m;
        }

        public byte[] ToBytes()
        {
            byte[] outb = new byte[ProtocolConstants.CustomMacroBytes];
            for (int macro = 0; macro < ProtocolConstants.CustomMacroCount; macro++)
            {
                int start = macro * ProtocolConstants.CustomMacroLength;
                List<MacroEvent> events = Macros[macro];
                int offset = 0;
                foreach (MacroEvent ev in events)
                {
                    if (offset + 1 >= ProtocolConstants.CustomMacroLength) break;
                    outb[start + offset] = (byte)ev.KeyCode;
                    outb[start + offset + 1] = ev.ControlByte;
                    offset += 2;
                }
            }
            return outb;
        }
    }
}
