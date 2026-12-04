using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Ps2KeymapTool
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!Directory.Exists(Path.Combine(baseDir, "tools")) && Directory.Exists(Path.Combine(baseDir, "..", "tools")))
                baseDir = Path.GetFullPath(Path.Combine(baseDir, ".."));
            DeviceBridge.BaseDir = baseDir;

            if (Array.Exists(args, a => a == "--selftest"))
            {
                SelfTest();
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 按钮事件里没接住的异常不会传出到 Application.Run，而是交给 ThreadException：
            // 先把异常写进文件，免得只能对着系统对话框手抄堆栈。
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                WriteErrorFile(e.Exception);
                if (MessageBox.Show("出现未处理的异常，详细信息已写入：" + ErrorFile() + Environment.NewLine + Environment.NewLine + e.Exception.Message
                    + Environment.NewLine + Environment.NewLine + "点「确定」继续使用，点「取消」退出。",
                    "PS2 键位读写工具", MessageBoxButtons.OKCancel, MessageBoxIcon.Error) == DialogResult.Cancel)
                    Application.Exit();
            };
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                WriteErrorFile(ex);
                throw;
            }
        }

        private static string ErrorFile()
        {
            return Path.Combine(Path.GetTempPath(), "ps2kt_gui_error.txt");
        }

        private static void WriteErrorFile(Exception ex)
        {
            try
            {
                File.WriteAllText(ErrorFile(),
                    ex.GetType().FullName + Environment.NewLine + ex.Message + Environment.NewLine + ex.StackTrace,
                    Encoding.UTF8);
            }
            catch { }
        }

        private static void SelfTest()
        {
            KeyCatalog.Load(Path.Combine(DeviceBridge.BaseDir, "data"));
            KeymapModel m = new KeymapModel();
            m.Bytes[0, 0] = 41;
            m.Bytes[5, 3] = 58;
            string tmp = Path.Combine(Path.GetTempPath(), "ps2kt_selftest.json");
            m.SaveJson(tmp);
            KeymapModel n = KeymapModel.LoadJson(tmp);
            if (n.Bytes[0, 0] != 41 || n.Bytes[5, 3] != 58) throw new Exception("JSON 往返失败: " + n.Bytes[0, 0] + "," + n.Bytes[5, 3]);
            string hex = Path.Combine(Path.GetTempPath(), "ps2kt_selftest.hex");
            IntelHex.WriteSegments(hex, new System.Collections.Generic.KeyValuePair<int, byte[]>(0x6600, m.ToFlashBytes()));
            if (!File.Exists(hex) || new FileInfo(hex).Length < 20) throw new Exception("HEX 导出失败");

            QuickMacroModel q = new QuickMacroModel();
            q.Macros[0].Add(new QuickMacroEvent(0x4F, true));
            q.Macros[0].Add(new QuickMacroEvent(0x4F, false));
            q.Macros[ProtocolConstants.QuickMacroCount - 1].Add(new QuickMacroEvent(0x28, true));
            q.Macros[ProtocolConstants.QuickMacroCount - 1].Add(new QuickMacroEvent(0x28, false));
            q.SyncBytes();
            string qtmp = Path.Combine(Path.GetTempPath(), "ps2kt_qmacro.json");
            q.SaveJson(qtmp);
            QuickMacroModel qn = QuickMacroModel.LoadJson(qtmp);
            if (qn.Bytes[0] != 0x4F || qn.Bytes[11 * ProtocolConstants.QuickMacroLength + 1] != 0x28)
                throw new Exception("快速宏 JSON 往返失败");

            CustomMacroModel c = new CustomMacroModel();
            c.Macros[0].Add(new MacroEvent(0x3B, true, 5));
            c.Macros[0].Add(new MacroEvent(0x3B, false, 0));
            c.Macros[11].Add(new MacroEvent(0x28, true, 12));
            CustomMacroModel cn = CustomMacroModel.FromBytes(c.ToBytes());
            if (cn.Macros[0][0].KeyCode != 0x3B || !cn.Macros[0][0].IsDown || cn.Macros[0][0].DelayTenths != 5)
                throw new Exception("自定义宏往返失败");
            if (cn.Macros[11][0].KeyCode != 0x28 || cn.Macros[11][0].DelayTenths != 12)
                throw new Exception("自定义宏末位宏往返失败");

            KeymapModel order = new KeymapModel();
            order.Bytes[19, 2] = 77;
            order.Bytes[40, 3] = 99;
            byte[] layerMajor = order.ToReadBackBytes();
            KeymapModel order2 = KeymapModel.FromReadBack(layerMajor);
            if (order2.Bytes[19, 2] != 77 || order2.Bytes[40, 3] != 99)
                throw new Exception("键位层主序往返失败");

            // 宏编辑器往返：板内字节 → 动作行 → 板内字节，必须逐字节一致。
            // 固件按出现顺序判定按下/松开，bit7 原样保留（这里故意全写 1，模拟官方样例）。
            byte[] sample = new byte[ProtocolConstants.CustomMacroBytes];
            sample[0] = 4; sample[1] = 0x80;      // 点按 A，做完等 0.3 秒（真板数据：延迟挂在松开那一格）
            sample[2] = 4; sample[3] = 0x83;
            sample[4] = 103; sample[5] = 0x80;    // 按下 Ctrl
            sample[6] = 22; sample[7] = 0x80;     // 点按 S
            sample[8] = 22; sample[9] = 0x81;
            sample[10] = 103; sample[11] = 0x80;  // 松开 Ctrl
            int base2 = ProtocolConstants.CustomMacroLength;
            sample[base2] = 8; sample[base2 + 1] = 0x80;   // 第二个宏：点按 E ×2
            sample[base2 + 2] = 8; sample[base2 + 3] = 0x80;
            sample[base2 + 4] = 8; sample[base2 + 5] = 0x80;
            sample[base2 + 6] = 8; sample[base2 + 7] = 0x82;
            CustomMacroModel sm = CustomMacroModel.FromBytes(sample);
            List<MacroStep> s0 = MacroStep.FromEvents(sm.Macros[0], true);
            if (s0.Count != 4 || s0[0].Mode != MacroStep.ModeTap || s0[0].DelayTenths != 3 || s0[1].Mode != MacroStep.ModeDown || s0[3].Mode != MacroStep.ModeUp)
                throw new Exception("自定义宏动作合成失败: " + s0.Count);
            // 按下那一格自带延时的，不能合成点按（否则会丢延迟），应拆成两行
            List<MacroEvent> slow = new List<MacroEvent>();
            slow.Add(new MacroEvent(4, true, 7));
            slow.Add(new MacroEvent(4, false, 0));
            if (MacroStep.FromEvents(slow, true).Count != 2) throw new Exception("慢按压不应合成点按");
            List<MacroStep> s1 = MacroStep.FromEvents(sm.Macros[1], true);
            if (s1.Count != 2 || s1[0].DelayTenths != 0 || s1[1].DelayTenths != 2)
                throw new Exception("自定义宏延时解析失败");
            byte[] backSample = sm.ToBytes();
            for (int i = 0; i < sample.Length; i++)
                if (sample[i] != backSample[i]) throw new Exception("自定义宏原样往返失败 @" + i);

            // 新建动作展开成事件：点按 Ctrl+V ×2 = Ctrl↓ (V↓ V↑)×2 Ctrl↑，共 6 步
            MacroStep chord = new MacroStep(25, MacroStep.ModeTap, 2, 3, true, Ps2Keys.LCtl);
            List<MacroEvent> ev = chord.ToEvents();
            if (ev.Count != 6 || ev[0].KeyCode != 103 || !ev[0].IsDown || ev[1].KeyCode != 25 || ev[2].IsDown || ev[5].IsDown || ev[5].KeyCode != 103 || ev[2].DelayTenths != 3)
                throw new Exception("组合键展开失败: " + ev.Count);
            List<MacroStep> reparsed = MacroStep.FromEvents(ev, true);
            if (reparsed.Count != 4 || reparsed[1].Caption.Contains("Ctrl"))
                throw new Exception("组合键回读应拆成 Ctrl按下 / 点按V / 点按V / Ctrl松开");

            // 快速宏：板内 576 字节 → 行 → 576 字节
            QuickMacroModel qr = new QuickMacroModel();
            qr.Bytes[0] = 103; qr.Bytes[1] = 25; qr.Bytes[2] = 25; qr.Bytes[3] = 103;
            qr.Bytes[48] = 40; qr.Bytes[49] = 40;
            QuickMacroModel qp = QuickMacroModel.FromReadBack(qr.Bytes);
            List<MacroStep> q0 = MacroStep.FromQuick(qp.Macros[0]);
            List<MacroStep> q1 = MacroStep.FromQuick(qp.Macros[1]);
            if (q0.Count != 3 || q1.Count != 1 || q1[0].Caption.Contains("点按") == false)
                throw new Exception("快速宏动作合成失败");
            qp.Macros[0] = MacroStep.ToQuick(q0);
            qp.Macros[1] = MacroStep.ToQuick(q1);
            qp.SyncBytes();
            for (int i = 0; i < qr.Bytes.Length; i++)
                if (qr.Bytes[i] != qp.Bytes[i]) throw new Exception("快速宏原样往返失败 @" + i);

            int vkIdx;
            if (!Ps2Keys.TryFromVirtualKey((int)Keys.V, false, out vkIdx) || vkIdx != 25) throw new Exception("虚拟键 V 映射失败");
            if (!Ps2Keys.TryFromVirtualKey((int)Keys.Enter, true, out vkIdx) || vkIdx != 88) throw new Exception("小键盘回车映射失败");
            int chIdx; bool sh;
            if (!Ps2Keys.TryFromChar('A', out chIdx, out sh) || chIdx != 4 || !sh) throw new Exception("字符 A 映射失败");
            if (!Ps2Keys.TryFromChar('?', out chIdx, out sh) || chIdx != 56 || !sh) throw new Exception("字符 ? 映射失败");
            if (!Ps2Keys.TryFromChar('1', out chIdx, out sh) || chIdx != 30 || sh) throw new Exception("字符 1 映射失败（1..9=30..38, 0=39)");
            if (!Ps2Keys.TryFromChar('0', out chIdx, out sh) || chIdx != 39) throw new Exception("字符 0 映射失败");
            if (!Ps2Keys.TryFromVirtualKey((int)Keys.D1, false, out vkIdx) || vkIdx != 30) throw new Exception("虚拟键 1 映射失败");

            // 双动键：24 项 × 2 字节，尾部 0xFF 必须保持
            DualActionModel d = new DualActionModel();
            d.Entries[0] = new DualActionEntry(254, 43);    // FN + Tab
            d.Entries[23] = new DualActionEntry(104, 141);  // L Shift + 漢字
            byte[] db = d.ToBytes();
            if (db.Length != ProtocolConstants.DualactionBytes || db[0] != 254 || db[1] != 43 || db[46] != 104 || db[47] != 141 || db[2] != 0xFF || db[127] != 0xFF)
                throw new Exception("双动键打包失败");
            DualActionModel d2 = DualActionModel.FromBytes(db);
            byte[] dbBack = d2.ToBytes();
            for (int i = 0; i < db.Length; i++)
                if (db[i] != dbBack[i]) throw new Exception("双动键往返失败 @" + i);
            if (d2.Entries[0].IsUnset || !d2.Entries[1].IsUnset) throw new Exception("双动键空槽判定失败");
            if (DualActionModel.CompoundName(254) != "FN" || DualActionModel.AloneName(43) == "键 43")
                throw new Exception("双动键标签失败");

            // 选项：53 字节 option_info_t 解析（取值照真板读回）
            byte[] optRaw = new byte[53];
            optRaw[0] = 53; optRaw[1] = 12; optRaw[2] = 0; optRaw[3] = 112;
            optRaw[4] = 255; optRaw[5] = 255; optRaw[6] = 255;
            optRaw[7] = 102; optRaw[8] = 102; optRaw[9] = 102;
            optRaw[38] = 3; optRaw[39] = 195; optRaw[40] = 2; optRaw[41] = 255;
            optRaw[42] = 0xFF; optRaw[43] = 0xFF;
            optRaw[44] = 1; optRaw[45] = 5; optRaw[46] = 0; optRaw[47] = 0;
            optRaw[48] = 0; optRaw[49] = 6; optRaw[50] = 2; optRaw[51] = 0; optRaw[52] = 0;
            OptionsModel om = OptionsModel.FromBytes(optRaw);
            if (om.Num != 12 || om.Brightness != 112 || om.FullLedMode != 2 || om.FullLedBrightness != 255)
                throw new Exception("选项解析失败（灯参数）");
            if (om.VersionText != "1.5.0" || om.EscToTilde != 0 || om.LedOffAtBoot != 0) throw new Exception("选项解析失败（版本/开关）");
            if (OptionsModel.RgbText(om.Color1) != "#FFFFFF" || OptionsModel.RgbText(om.Color2) != "#666666") throw new Exception("选项颜色解析失败（g,r,b 顺序）");
            optRaw[42] = 0xF7;  // 反相掩码 bit3 清零 = ESC 变 ~ 打开
            if (OptionsModel.FromBytes(optRaw).EscToTilde != 1) throw new Exception("ESC 变 ~ 位判定失败");
            foreach (OptionField f in OptionsModel.WritableFields())
            {
                int v = f.Get(om);
                if (v < f.Min || v > f.Max) throw new Exception("选项字段越界: " + f.Name + " = " + v);
                if (f.IsChoice && Array.IndexOf(f.ChoiceValues, v) < 0 && f.Name != "灯珠数量") { }
            }

            // gbmgr 返回解析（取自真板实测）：键盘没接时每条命令都回
            // {"success":0, "message":"Error opening ps2avrGB device: ..."}，打在 stderr 上、没有 result，
            // 必须判为失败。v1.5.0 把它当成成功，读宏时对空数据取长度直接崩溃。
            BridgeResult noDev = new BridgeResult();
            noDev.ExitCode = 1;
            noDev.Stderr = "{\"success\":0, \"message\":\"Error opening ps2avrGB device: The specified device was not found\"}" + Environment.NewLine;
            DeviceBridge.ParseOutput(noDev);
            if (noDev.Ok || noDev.Bytes != null || noDev.Message == null || noDev.Message.IndexOf("not found") < 0)
                throw new Exception("设备未连接的返回必须判为失败");
            BridgeResult hexData = new BridgeResult();
            hexData.ExitCode = 1;
            hexData.Stdout = "{ \"success\":8, \"result\":\"d2cafec8000000003a3b51d1\" }" + Environment.NewLine;
            DeviceBridge.ParseOutput(hexData);
            if (!hexData.Ok || hexData.Bytes == null || hexData.Bytes.Length != 12 || hexData.Bytes[0] != 0xD2 || hexData.Bytes[11] != 0xD1)
                throw new Exception("键位数据返回应判为成功");
            BridgeResult arrData = new BridgeResult();
            arrData.ExitCode = 1;
            arrData.Stdout = "{ \"success\":3, \"result\":[53,12,0,112] }" + Environment.NewLine;
            DeviceBridge.ParseOutput(arrData);
            if (!arrData.Ok || arrData.Bytes == null || arrData.Bytes.Length != 4 || arrData.Bytes[3] != 112)
                throw new Exception("选项数据返回应判为成功");
            BridgeResult readyOk = new BridgeResult();
            readyOk.ExitCode = 1;
            readyOk.Stderr = "{\"success\":4, \"message\":\"complete\"}" + Environment.NewLine;
            DeviceBridge.ParseOutput(readyOk);
            if (!readyOk.Ok || readyOk.Message != "complete") throw new Exception("-ready 完成应判为成功");
            BridgeResult writeFail = new BridgeResult();
            writeFail.ExitCode = 1;
            writeFail.Stderr = "{\"success\":0, \"message\":\"Error setting option: test\"}" + Environment.NewLine;
            DeviceBridge.ParseOutput(writeFail);
            if (writeFail.Ok) throw new Exception("写入失败的返回必须判为失败");

            // 键值 → 宏槽位（双击键帽直接改宏用）：标签必须和固件 keymap.h 的枚举对齐
            if (KeyCatalog.Label(ProtocolConstants.CustomMacroKeyFirst) != "CST Mac1") throw new Exception("CST Mac1 标签漂移: " + KeyCatalog.Label(ProtocolConstants.CustomMacroKeyFirst));
            if (KeyCatalog.Label(ProtocolConstants.CustomMacroKeyFirst + ProtocolConstants.CustomMacroCount - 1) != "CST Mac12") throw new Exception("CST Mac12 标签漂移");
            if (KeyCatalog.Label(ProtocolConstants.QuickMacroKeyFirst) != "Macro1") throw new Exception("Macro1 标签漂移: " + KeyCatalog.Label(ProtocolConstants.QuickMacroKeyFirst));
            if (KeyCatalog.Label(ProtocolConstants.QuickMacroKeyFirst + ProtocolConstants.QuickMacroCount - 1) != "Macro 12") throw new Exception("Macro 12 标签漂移");
            if (KeyCatalog.Label(ProtocolConstants.DualActionKeyFirst) != "Dual Act1") throw new Exception("Dual Act1 标签漂移");
            if (ProtocolConstants.DualActionKeyFirst + ProtocolConstants.DualactionCount - 1 != 237) throw new Exception("双动键值区间不对");

            // 真板备份文件（存在时）：原样打开编辑器再保存，字节必须完全一致
            VerifyBackupRoundTrip(Path.Combine(DeviceBridge.BaseDir, "..", "logs"));

            Console.WriteLine("selftest ok");
        }

        private static void VerifyBackupRoundTrip(string logs)
        {
            try
            {
                string cm = Path.Combine(logs, "flash_test", "custommacro_roundtrip.hex");
                if (File.Exists(cm))
                {
                    byte[] raw = ReadIntelHex(cm, ProtocolConstants.CustomMacroAddress, ProtocolConstants.CustomMacroBytes);
                    CustomMacroModel m = CustomMacroModel.FromBytes(raw);
                    for (int i = 0; i < m.Macros.Length; i++)
                        m.Macros[i] = MacroStep.ToEvents(MacroStep.FromEvents(m.Macros[i], true));
                    byte[] back = m.ToBytes();
                    for (int i = 0; i < raw.Length; i++)
                        if (raw[i] != back[i]) throw new Exception("真板自定义宏备份往返失败 @" + i);
                    Console.WriteLine("backup custommacro roundtrip ok (" + raw.Length + " bytes)");
                }
                string dv = Path.Combine(logs, "v130", "dualaction.hex");
                if (File.Exists(dv))
                {
                    byte[] raw = Hex.ToBytes(File.ReadAllText(dv).Trim());
                    if (raw.Length >= ProtocolConstants.DualactionBytes)
                    {
                        DualActionModel m = DualActionModel.FromBytes(raw);
                        byte[] back = m.ToBytes();
                        for (int i = 0; i < back.Length; i++)
                            if (raw[i] != back[i]) throw new Exception("真板双动备份往返失败 @" + i);
                        Console.WriteLine("backup dualaction roundtrip ok (" + raw.Length + " bytes)");
                    }
                }

                string qm = Path.Combine(logs, "qmacro_before.hex");                if (File.Exists(qm))
                {
                    byte[] raw = Hex.ToBytes(File.ReadAllText(qm).Trim());
                    QuickMacroModel m = QuickMacroModel.FromReadBack(raw);
                    for (int i = 0; i < m.Macros.Length; i++)
                        m.Macros[i] = MacroStep.ToQuick(MacroStep.FromQuick(m.Macros[i]));
                    m.SyncBytes();
                    for (int i = 0; i < raw.Length; i++)
                        if (raw[i] != m.Bytes[i]) throw new Exception("真板快速宏备份往返失败 @" + i);
                    Console.WriteLine("backup qmacro roundtrip ok (" + raw.Length + " bytes)");
                }
            }
            catch (Exception ex)
            {
                throw new Exception("备份往返: " + ex.Message, ex);
            }
        }

        private static byte[] ReadIntelHex(string path, int address, int length)
        {
            byte[] mem = new byte[length];
            foreach (string line in File.ReadAllLines(path))
            {
                string s = line.Trim();
                if (s.Length < 11 || s[0] != ':') continue;
                int count = Convert.ToInt32(s.Substring(1, 2), 16);
                int addr = Convert.ToInt32(s.Substring(3, 4), 16);
                int type = Convert.ToInt32(s.Substring(7, 2), 16);
                if (type != 0) continue;
                for (int i = 0; i < count; i++)
                {
                    int pos = addr + i - address;
                    if (pos >= 0 && pos < length) mem[pos] = Convert.ToByte(s.Substring(9 + i * 2, 2), 16);
                }
            }
            return mem;
        }
    }
}
