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
        public bool Parsed;      // 从输出里认出了 gbmgr 的 JSON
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
            ParseOutput(r);
            return r;
        }

        /// <summary>
        /// 先看 stdout；-ready / -option / -led / -uqmacro 的 JSON 打在 stderr 上、stdout 是空的，
        /// 所以 stdout 里没认出 JSON 时再看 stderr。
        /// </summary>
        internal static void ParseOutput(BridgeResult r)
        {
            ParseJson(r);
            if (!r.Parsed && (r.Stderr ?? "").Trim().StartsWith("{"))
            {
                r.Stdout = r.Stderr;
                ParseJson(r);
            }
        }

        private static void ParseJson(BridgeResult r)
        {
            string text = (r.Stdout ?? "").Trim();
            if (text.Length == 0) { r.Ok = r.ExitCode == 0; return; }
            JavaScriptSerializer ser = new JavaScriptSerializer();
            try
            {
                Dictionary<string, object> root = ser.DeserializeObject(text) as Dictionary<string, object>;
                if (root == null) return;
                r.Parsed = true;
                if (root.ContainsKey("message")) r.Message = Convert.ToString(root["message"]);
                // gbmgr 出错时同样回 JSON，只是 success 为 0、没有 result：
                // {"success":0, "message":"Error opening ps2avrGB device: The specified device was not found"}
                // 所以成败看 success，不能因为 JSON 解析出来了就当成功。
                object code;
                if (root.TryGetValue("success", out code)) r.Ok = Convert.ToInt32(code) != 0;
                object res;
                if (!root.TryGetValue("result", out res) || res == null) return;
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
                // 带着 result 数据回来的就是读到了：各读取命令的 success 码不同（键位 8、宏 9、双动 10 …），不逐个核对。
                if (r.Bytes != null) r.Ok = true;
            }
            catch
            {
                r.Ok = false;
                r.Parsed = false;
                r.Message = "返回解析失败";
            }
        }

        public static BridgeResult ReadKeymap() { return Run("-getKeymap", 4000); }
        public static BridgeResult ReadMacro() { return Run("-getMacro", 4000); }
        public static BridgeResult ReadDualaction() { return Run("-dualaction", 4000); }
        public static BridgeResult ReadQuickMacro() { return Run("-qmacro", 4000); }
        public static BridgeResult ReadLedInfo() { return Run("-getLedInfo", 4000); }

        /// <summary>option_info_t 整块（53 字节），-info 与 -getLedInfo 等价。</summary>
        public static BridgeResult ReadOptions() { return Run("-info", 4000); }

        public static BridgeResult WriteQuickMacro(string hexData)
        {
            return Run("-uqmacro " + hexData, 8000);
        }

        /// <summary>index/value 都是十进制（实测：-option 130 1 能把 ESC 变 ~ 打开）。</summary>
        public static BridgeResult SetOption(int index, int value)
        {
            return Run("-option " + index.ToString() + " " + value.ToString(), 4000);
        }

        /// <summary>
        /// 单个颜色。gbmgr 的 -led color 必须写 3 个字节，而固件字节顺序是 g,r,b，
        /// 所以这里按 R,G,B 传入、内部换成 G,R,B 发送（实测 color 3 10 20 30 → 字节 10,20,30）。
        /// </summary>
        public static BridgeResult SetColor(int index, int r, int g, int b)
        {
            return Run("-led color " + index.ToString() + " " + g.ToString() + " " + r.ToString() + " " + b.ToString(), 5000);
        }

        /// <summary>按键色（RGB 按键联动用），实测 -led keycolor 1 R G B 生效。</summary>
        public static BridgeResult SetKeyColor(int r, int g, int b)
        {
            return Run("-led keycolor 1 " + g.ToString() + " " + r.ToString() + " " + b.ToString(), 5000);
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
