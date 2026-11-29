using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Ps2KeymapTool
{
    public class BridgeResult
    {
        public bool Ok;
        public string Stdout;
        public string Stderr;
        public int ExitCode;
        public byte[] Bytes;
        public string Message;
    }

    public static class DeviceBridge
    {
        public static string BaseDir { get; set; }
        public static string GbmgrPath { get { return Path.Combine(BaseDir, "tools", "gbmgr.exe"); } }

        public static BridgeResult Run(string args, int timeoutMs)
        {
            BridgeResult r = new BridgeResult();
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = GbmgrPath;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Path.GetDirectoryName(GbmgrPath);
            Process p = Process.Start(psi);
            StringBuilder outSb = new StringBuilder();
            StringBuilder errSb = new StringBuilder();
            p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) outSb.AppendLine(e.Data); };
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) errSb.AppendLine(e.Data); };
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(); } catch { }
                r.Ok = false;
                r.Stdout = outSb.ToString();
                r.Stderr = errSb.ToString();
                r.Message = "超时";
                return r;
            }
            p.WaitForExit();
            r.ExitCode = p.ExitCode;
            r.Stdout = outSb.ToString();
            r.Stderr = errSb.ToString();
            ParseJson(r);
            return r;
        }

        private static void ParseJson(BridgeResult r)
        {
            string text = r.Stdout.Trim();
            if (text.Length == 0) { r.Ok = r.ExitCode == 0; return; }
            JavaScriptSerializer ser = new JavaScriptSerializer();
            try
            {
                Dictionary<string, object> root = ser.DeserializeObject(text) as Dictionary<string, object>;
                if (root == null) return;
                if (root.ContainsKey("message")) r.Message = Convert.ToString(root["message"]);
                object res;
                if (!root.TryGetValue("result", out res) || res == null)
                {
                    r.Ok = true;
                    return;
                }
                string hex = res as string;
                if (hex != null)
                {
                    if (hex.Length % 2 == 1) hex = hex.Substring(0, hex.Length - 1);
                    r.Bytes = Hex.ToBytes(hex);
                }
                else
                {
                    System.Collections.IList arr = res as System.Collections.IList;
                    if (arr != null)
                    {
                        r.Bytes = new byte[arr.Count];
                        for (int i = 0; i < arr.Count; i++) r.Bytes[i] = Convert.ToByte(arr[i]);
                    }
                }
                r.Ok = true;
            }
            catch
            {
                r.Ok = false;
                r.Message = "返回解析失败";
            }
        }

        public static BridgeResult ReadKeymap() { return Run("-getKeymap", 4000); }
        public static BridgeResult ReadMacro() { return Run("-getMacro", 4000); }
        public static BridgeResult ReadDualaction() { return Run("-getDualaction", 4000); }
        public static BridgeResult ReadQuickMacro() { return Run("-qmacro", 4000); }
        public static BridgeResult ReadLedInfo() { return Run("-getLedInfo", 4000); }

        public static BridgeResult WriteQuickMacro(string hexData)
        {
            return Run("-uqmacro " + hexData, 8000);
        }

        public static BridgeResult SetOption(int index, int value)
        {
            return Run("-option " + index.ToString("X2") + " " + value.ToString("X2"), 4000);
        }

        public static BridgeResult ToggleBootmapper() { return Run("-bootmapper", 4000); }
        public static BridgeResult Ready() { return Run("-ready", 4000); }
        public static BridgeResult Action() { return Run("-action", 4000); }
        public static BridgeResult ClearEeprom() { return Run("-clearEeprom", 4000); }

        public static BridgeResult EnterBootloader() { return Run("-bootloader", 4000); }
        public static BridgeResult ExitApp() { return Run("-app", 4000); }

        public static BridgeResult FlashHex(string hexPath)
        {
            return Run("\"" + hexPath + "\"", 8000);
        }
    }

    public static class Hex
    {
        public static byte[] ToBytes(string hex)
        {
            List<byte> b = new List<byte>();
            for (int i = 0; i + 1 < hex.Length; i += 2)
            {
                b.Add(Convert.ToByte(hex.Substring(i, 2), 16));
            }
            return b.ToArray();
        }

        public static string ToHex(byte[] data)
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte x in data) sb.Append(x.ToString("X2"));
            return sb.ToString();
        }
    }
}
