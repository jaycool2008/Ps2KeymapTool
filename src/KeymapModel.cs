using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Ps2KeymapTool
{
    public class KeymapModel
    {
        public const int Rows = ProtocolConstants.Rows;
        public const int Cols = ProtocolConstants.Columns;
        public const int Keys = ProtocolConstants.Keys;
        public const int Layers = ProtocolConstants.Layers;

        public byte[,] Bytes = new byte[Keys, Layers];

        public static KeymapModel FromReadBack(byte[] raw)
        {
            KeymapModel m = new KeymapModel();
            if (raw == null) return m;
            int count = Math.Min(Keys, raw.Length / Layers);
            for (int l = 0; l < Layers; l++)
            {
                for (int p = 0; p < count; p++)
                {
                    m.Bytes[p, l] = raw[l * Keys + p];
                }
            }
            return m;
        }

        public byte[] ToFlashBytes()
        {
            byte[] outb = new byte[Keys * Layers];
            for (int l = 0; l < Layers; l++)
            {
                for (int p = 0; p < Keys; p++)
                {
                    outb[l * Keys + p] = Bytes[p, l];
                }
            }
            return outb;
        }

        public byte[] ToReadBackBytes()
        {
            byte[] outb = new byte[Keys * Layers];
            for (int l = 0; l < Layers; l++)
            {
                for (int p = 0; p < Keys; p++) outb[l * Keys + p] = Bytes[p, l];
            }
            return outb;
        }

        public string SaveJson(string path)
        {
            List<object> layers = new List<object>();
            for (int l = 0; l < Layers; l++)
            {
                List<object> rows = new List<object>();
                for (int r = 0; r < Rows; r++)
                {
                    List<object> cols = new List<object>();
                    for (int c = 0; c < Cols; c++)
                    {
                        int idx = Bytes[r * Cols + c, l];
                        Dictionary<string, object> cell = new Dictionary<string, object>();
                        cell["index"] = idx;
                        cell["label"] = KeyCatalog.Label(idx);
                        cols.Add(cell);
                    }
                    rows.Add(cols);
                }
                layers.Add(rows);
            }
            JavaScriptSerializer ser = new JavaScriptSerializer();
            File.WriteAllText(path, ser.Serialize(layers), Encoding.UTF8);
            return path;
        }

        public static KeymapModel LoadJson(string path)
        {
            KeymapModel m = new KeymapModel();
            string json = File.ReadAllText(path, Encoding.UTF8);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            object rootObj = ser.DeserializeObject(json);
            System.Collections.IList layers = rootObj as System.Collections.IList;
            if (layers == null)
            {
                Dictionary<string, object> root = rootObj as Dictionary<string, object>;
                if (root == null || !root.ContainsKey("layers")) return m;
                layers = root["layers"] as System.Collections.IList;
            }
            if (layers == null) return m;
            for (int l = 0; l < Math.Min(Layers, layers.Count); l++)
            {
                System.Collections.IList rows = layers[l] as System.Collections.IList;
                if (rows == null) continue;
                for (int r = 0; r < Math.Min(Rows, rows.Count); r++)
                {
                    System.Collections.IList cols = rows[r] as System.Collections.IList;
                    if (cols == null) continue;
                    for (int c = 0; c < Math.Min(Cols, cols.Count); c++)
                    {
                        Dictionary<string, object> cell = cols[c] as Dictionary<string, object>;
                        if (cell == null) continue;
                        m.Bytes[r * Cols + c, l] = Convert.ToByte(cell["index"]);
                    }
                }
            }
            return m;
        }
    }

    public static class IntelHex
    {
        public static void WriteSegments(string path, params KeyValuePair<int, byte[]>[] segments)
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<int, byte[]> seg in segments)
            {
                int addr = seg.Key;
                byte[] data = seg.Value;
                int offset = 0;
                while (offset < data.Length)
                {
                    int len = Math.Min(16, data.Length - offset);
                    int recAddr = addr + offset;
                    List<byte> rec = new List<byte>();
                    rec.Add((byte)len);
                    rec.Add((byte)((recAddr >> 8) & 0xFF));
                    rec.Add((byte)(recAddr & 0xFF));
                    rec.Add(0x00);
                    for (int i = 0; i < len; i++) rec.Add(data[offset + i]);
                    byte chk = Checksum(rec);
                    sb.AppendLine(":" + ToHex(rec) + chk.ToString("X2"));
                    offset += len;
                }
            }
            sb.AppendLine(":00000001FF");
            File.WriteAllText(path, sb.ToString(), Encoding.ASCII);
        }

        private static byte Checksum(List<byte> rec)
        {
            int sum = 0;
            foreach (byte b in rec) sum += b;
            return (byte)((~(sum & 0xFF) + 1) & 0xFF);
        }

        private static string ToHex(List<byte> data)
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte b in data) sb.Append(b.ToString("X2"));
            return sb.ToString();
        }
    }
}
