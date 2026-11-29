using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Ps2KeymapTool
{
    public class QuickMacroEvent
    {
        public int KeyCode;
        public bool IsDown;
        public QuickMacroEvent() { }
        public QuickMacroEvent(int keyCode, bool isDown) { KeyCode = keyCode; IsDown = isDown; }
    }

    public class QuickMacroModel
    {
        public byte[] Bytes = new byte[ProtocolConstants.QuickMacroBytes];
        public List<object> Delays = new List<object>();
        public List<QuickMacroEvent>[] Macros;

        public QuickMacroModel()
        {
            Macros = new List<QuickMacroEvent>[ProtocolConstants.QuickMacroCount];
            for (int i = 0; i < Macros.Length; i++) Macros[i] = new List<QuickMacroEvent>();
        }

        public static QuickMacroModel FromReadBack(byte[] raw)
        {
            QuickMacroModel m = new QuickMacroModel();
            if (raw == null) return m;
            Array.Copy(raw, m.Bytes, Math.Min(raw.Length, m.Bytes.Length));
            m.ParseBytes();
            return m;
        }

        public string HexData { get { return Hex.ToHex(Bytes); } }

        private void ParseBytes()
        {
            for (int macro = 0; macro < ProtocolConstants.QuickMacroCount; macro++)
            {
                Macros[macro].Clear();
                List<int> pressed = new List<int>();
                int start = macro * ProtocolConstants.QuickMacroLength;
                for (int i = 0; i < ProtocolConstants.QuickMacroLength; i++)
                {
                    int code = Bytes[start + i];
                    if (code == 0) break;
                    int idx = pressed.IndexOf(code);
                    if (idx >= 0)
                    {
                        pressed.RemoveAt(idx);
                        Macros[macro].Add(new QuickMacroEvent(code, false));
                    }
                    else
                    {
                        pressed.Add(code);
                        Macros[macro].Add(new QuickMacroEvent(code, true));
                    }
                }
            }
        }

        public void SyncBytes()
        {
            Bytes = new byte[ProtocolConstants.QuickMacroBytes];
            for (int macro = 0; macro < ProtocolConstants.QuickMacroCount; macro++)
            {
                int start = macro * ProtocolConstants.QuickMacroLength;
                int offset = 0;
                foreach (QuickMacroEvent ev in Macros[macro])
                {
                    if (offset >= ProtocolConstants.QuickMacroLength) break;
                    Bytes[start + offset++] = (byte)ev.KeyCode;
                }
            }
        }

        public void SaveJson(string path)
        {
            SyncBytes();
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["hexData"] = HexData;
            root["delays"] = Delays;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            File.WriteAllText(path, ser.Serialize(root), Encoding.UTF8);
        }

        public static QuickMacroModel LoadJson(string path)
        {
            QuickMacroModel m = new QuickMacroModel();
            string json = File.ReadAllText(path, Encoding.UTF8);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> root = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return m;
            object hex;
            if (root.TryGetValue("hexData", out hex) && hex is string)
            {
                byte[] data = Hex.ToBytes((string)hex);
                Array.Copy(data, m.Bytes, Math.Min(data.Length, m.Bytes.Length));
            }
            object delays;
            if (root.TryGetValue("delays", out delays))
            {
                System.Collections.IList list = delays as System.Collections.IList;
                if (list != null) foreach (object d in list) m.Delays.Add(d);
            }
            m.ParseBytes();
            return m;
        }
    }
}
