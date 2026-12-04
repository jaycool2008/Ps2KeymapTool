using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace Ps2KeymapTool
{
    /// <summary>界面配色与基础控件（暖中性底 + 单一赭红强调），主窗和对话框共用。</summary>
    public static class Ui
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#F6F4EF");
        public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Surface2 = ColorTranslator.FromHtml("#EFEBE3");
        public static readonly Color Line = ColorTranslator.FromHtml("#DBD5C8");
        public static readonly Color Ink = ColorTranslator.FromHtml("#17150F");
        public static readonly Color Ink2 = ColorTranslator.FromHtml("#4A453C");
        public static readonly Color Muted = ColorTranslator.FromHtml("#7A746A");
        public static readonly Color Accent = ColorTranslator.FromHtml("#AD4E2A");
        public static readonly Color AccentDark = ColorTranslator.FromHtml("#963F20");
        public static readonly Color Warn = ColorTranslator.FromHtml("#B7791F");

        public static Button Button(string text, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(76, 32);
            b.Padding = new Padding(10, 4, 10, 4);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = primary ? Accent : Surface;
            b.ForeColor = primary ? Color.White : Ink;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = primary ? AccentDark : Surface2;
            b.FlatAppearance.MouseDownBackColor = primary ? AccentDark : Line;
            b.Cursor = Cursors.Hand;
            return b;
        }

        public static Button Button(string text)
        {
            return Button(text, false);
        }

        public static Button Danger(string text)
        {
            Button b = Button(text, false);
            b.ForeColor = Accent;
            return b;
        }

        public static Label Label(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Ink;
            return l;
        }

        public static Label MutedLabel(string text)
        {
            Label l = Label(text);
            l.ForeColor = Muted;
            return l;
        }

        /// <summary>1px 描边的白面板：边缘由面板画，里面的控件不带边框。</summary>
        public static Panel Card()
        {
            Panel p = new Panel();
            p.BackColor = Surface;
            p.Padding = new Padding(1);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Line))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.ClientSize.Width - 1, p.ClientSize.Height - 1);
            };
            p.Resize += delegate { p.Invalidate(); };
            return p;
        }

        public static void StyleNum(NumericUpDown n)
        {
            n.BorderStyle = BorderStyle.FixedSingle;
            n.BackColor = Surface;
            n.ForeColor = Ink;
        }
    }

    /// <summary>
    /// ps2avrU 键索引表：把 Windows 虚拟键码 / 字符翻译成板内 keyIndex。
    /// 索引值来自官方 json/keyindex.json（同 ps2avrU keymap.h）。
    /// </summary>
    public static class Ps2Keys
    {
        public const int LCtl = 103;
        public const int LShift = 104;
        public const int LAlt = 105;
        public const int LGui = 106;
        public const int RCtl = 107;
        public const int RShift = 108;
        public const int RAlt = 109;
        public const int RGui = 110;

        public static readonly int[] ModKeys = { LCtl, LShift, LAlt, LGui };

        private static readonly Dictionary<int, int> _vk = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> _vkExt = new Dictionary<int, int>();
        private static readonly Dictionary<char, int[]> _chars = new Dictionary<char, int[]>();

        static Ps2Keys()
        {
            for (int i = 0; i < 26; i++) _vk[0x41 + i] = 4 + i;          // A..Z
            // 数字行不是顺号：1..9 = 30..38，0 = 39（官方 keyindex.json）
            for (int i = 1; i < 10; i++) _vk[0x30 + i] = 29 + i;
            _vk[0x30] = 39;
            for (int i = 0; i < 12; i++) _vk[0x70 + i] = 58 + i;         // F1..F12
            _vk[0x60] = 98;   // Pad 0
            for (int i = 1; i < 10; i++) _vk[0x60 + i] = 89 + i - 1;    // Pad 1..9
            _vk[0x08] = 42;   // Backspace
            _vk[0x09] = 43;   // Tab
            _vk[0x0D] = 40;   // Enter
            _vk[0x10] = LShift;
            _vk[0x11] = LCtl;
            _vk[0x12] = LAlt;
            _vk[0x13] = 72;   // Pause
            _vk[0x14] = 57;   // CapsLock
            _vk[0x1B] = 41;   // Esc
            _vk[0x20] = 44;   // Space
            _vk[0x21] = 75;   // PgUp
            _vk[0x22] = 78;   // PgDn
            _vk[0x23] = 77;   // End
            _vk[0x24] = 74;   // Home
            _vk[0x25] = 80;   // Left
            _vk[0x26] = 82;   // Up
            _vk[0x27] = 79;   // Right
            _vk[0x28] = 81;   // Down
            _vk[0x2C] = 70;   // PrintScreen
            _vk[0x2D] = 73;   // Insert
            _vk[0x2E] = 76;   // Delete
            _vk[0x5B] = LGui;
            _vk[0x5C] = RGui;
            _vk[0x5D] = 101;  // Apps
            _vk[0x6A] = 85;   // Pad *
            _vk[0x6B] = 87;   // Pad +
            _vk[0x6D] = 86;   // Pad -
            _vk[0x6E] = 99;   // Pad .
            _vk[0x6F] = 84;   // Pad /
            _vk[0x90] = 83;   // NumLock
            _vk[0x91] = 71;   // ScrollLock
            _vk[0xBA] = 51;   // ;
            _vk[0xBB] = 46;   // =
            _vk[0xBC] = 54;   // ,
            _vk[0xBD] = 45;   // -
            _vk[0xBE] = 55;   // .
            _vk[0xBF] = 56;   // /
            _vk[0xC0] = 53;   // `
            _vk[0xDB] = 47;   // [
            _vk[0xDC] = 49;   // \
            _vk[0xDD] = 48;   // ]
            _vk[0xDE] = 52;   // '
            _vk[0xE2] = 100;  // Europe2 (< >)

            // 带扩展位的同一个虚拟键码：右侧修饰键、小键盘回车
            _vkExt[0x0D] = 88;    // Pad Enter
            _vkExt[0x10] = RShift;
            _vkExt[0x11] = RCtl;
            _vkExt[0x12] = RAlt;

            for (char c = 'A'; c <= 'Z'; c++) _chars[c] = new int[] { 4 + (c - 'A'), 1 };
            for (char c = 'a'; c <= 'z'; c++) _chars[c] = new int[] { 4 + (c - 'a'), 0 };
            for (char c = '1'; c <= '9'; c++) _chars[c] = new int[] { 29 + (c - '0'), 0 };
            _chars['0'] = new int[] { 39, 0 };
            _chars[' '] = new int[] { 44, 0 };
            _chars['\n'] = new int[] { 40, 0 };
            _chars['\t'] = new int[] { 43, 0 };
            _chars['`'] = new int[] { 53, 0 };
            _chars['~'] = new int[] { 53, 1 };
            _chars['-'] = new int[] { 45, 0 };
            _chars['_'] = new int[] { 45, 1 };
            _chars['='] = new int[] { 46, 0 };
            _chars['+'] = new int[] { 46, 1 };
            _chars['['] = new int[] { 47, 0 };
            _chars['{'] = new int[] { 47, 1 };
            _chars[']'] = new int[] { 48, 0 };
            _chars['}'] = new int[] { 48, 1 };
            _chars['\\'] = new int[] { 49, 0 };
            _chars['|'] = new int[] { 49, 1 };
            _chars[';'] = new int[] { 51, 0 };
            _chars[':'] = new int[] { 51, 1 };
            _chars['\''] = new int[] { 52, 0 };
            _chars['"'] = new int[] { 52, 1 };
            _chars[','] = new int[] { 54, 0 };
            _chars['<'] = new int[] { 54, 1 };
            _chars['.'] = new int[] { 55, 0 };
            _chars['>'] = new int[] { 55, 1 };
            _chars['/'] = new int[] { 56, 0 };
            _chars['?'] = new int[] { 56, 1 };
            _chars['!'] = new int[] { 30, 1 };
            _chars['@'] = new int[] { 31, 1 };
            _chars['#'] = new int[] { 32, 1 };
            _chars['$'] = new int[] { 33, 1 };
            _chars['%'] = new int[] { 34, 1 };
            _chars['^'] = new int[] { 35, 1 };
            _chars['&'] = new int[] { 36, 1 };
            _chars['*'] = new int[] { 37, 1 };
            _chars['('] = new int[] { 38, 1 };
            _chars[')'] = new int[] { 39, 1 };
        }

        public static bool IsModifierVk(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C;
        }

        public static bool TryFromVirtualKey(int vk, bool extended, out int keyIndex)
        {
            if (extended && _vkExt.TryGetValue(vk, out keyIndex)) return true;
            return _vk.TryGetValue(vk, out keyIndex);
        }

        public static bool TryFromChar(char c, out int keyIndex, out bool shift)
        {
            int[] r;
            if (_chars.TryGetValue(c, out r))
            {
                keyIndex = r[0];
                shift = r[1] == 1;
                return true;
            }
            keyIndex = 0;
            shift = false;
            return false;
        }

        public static bool IsMod(int keyIndex)
        {
            return keyIndex >= LCtl && keyIndex <= RGui;
        }

        public static string ModName(int keyIndex)
        {
            if (keyIndex == LCtl) return "Ctrl";
            if (keyIndex == RCtl) return "右Ctrl";
            if (keyIndex == LShift) return "Shift";
            if (keyIndex == RShift) return "右Shift";
            if (keyIndex == LAlt) return "Alt";
            if (keyIndex == RAlt) return "右Alt";
            if (keyIndex == LGui) return "Win";
            if (keyIndex == RGui) return "右Win";
            return KeyCatalog.Label(keyIndex);
        }
    }

    /// <summary>
    /// 宏里的一个"动作"：点按 / 只按下 / 只松开，可带修饰键和次数。
    /// 板内真正存的是一串"键索引"事件，固件按先后顺序判定按下/松开；
    /// 这里把连续的 按下+松开 合成一行"点按"，让列表读起来像 KeyMacroStudio。
    /// </summary>
    public class MacroStep
    {
        public const int ModeTap = 0;
        public const int ModeDown = 1;
        public const int ModeUp = 2;

        public List<int> Mods = new List<int>();
        public int Key;
        public int Mode = ModeTap;
        public int Repeat = 1;
        public int DelayTenths;      // 做完这一步等多久（0.1 秒），只有自定义宏用
        public bool HasDelay;        // 自定义宏 true；快速宏节奏由固件决定，没有延迟

        private List<MacroEvent> _raw;   // 从板内原样解析出来的事件，没改过就原样回写

        public MacroStep() { }

        public MacroStep(int key, int mode, int repeat, int delayTenths, bool hasDelay, params int[] mods)
        {
            Key = key;
            Mode = mode;
            Repeat = Math.Max(1, repeat);
            DelayTenths = Math.Max(0, Math.Min(127, delayTenths));
            HasDelay = hasDelay;
            if (mods != null) foreach (int m in mods) if (!Mods.Contains(m)) Mods.Add(m);
        }

        public int EventCount
        {
            get
            {
                if (_raw != null) return _raw.Count;
                if (Mode == ModeTap) return 2 * Mods.Count + 2 * Math.Max(1, Repeat);
                return Mods.Count + 1;
            }
        }

        public string ComboName
        {
            get
            {
                string s = "";
                foreach (int m in Mods) s += (s.Length > 0 ? " + " : "") + Ps2Keys.ModName(m);
                string k = Key > 0 ? KeyCatalog.Label(Key) : "（未选键）";
                return s.Length > 0 ? s + " + " + k : k;
            }
        }

        public string Caption
        {
            get
            {
                if (Mode == ModeDown) return "按下  " + ComboName;
                if (Mode == ModeUp) return "松开  " + ComboName;
                return (Repeat > 1 ? "点按 ×" + Repeat + "  " : "点按  ") + ComboName;
            }
        }

        public string DelayText
        {
            get
            {
                if (!HasDelay || DelayTenths == 0) return "—";
                return (DelayTenths / 10.0).ToString("0.#") + " 秒";
            }
        }

        public MacroStep Clone()
        {
            MacroStep s = new MacroStep(Key, Mode, Repeat, DelayTenths, HasDelay, Mods.ToArray());
            s._raw = (_raw == null) ? null : CloneEvents(_raw);
            return s;
        }

        public List<MacroEvent> ToEvents()
        {
            if (_raw != null) return CloneEvents(_raw);
            List<MacroEvent> list = new List<MacroEvent>();
            bool delay = HasDelay;
            if (Mode == ModeTap)
            {
                foreach (int m in Mods) list.Add(new MacroEvent(m, true, 0));
                int n = Math.Max(1, Repeat);
                for (int r = 0; r < n; r++)
                {
                    list.Add(new MacroEvent(Key, true, 0));
                    list.Add(new MacroEvent(Key, false, delay ? DelayTenths : 0));
                }
                for (int i = Mods.Count - 1; i >= 0; i--) list.Add(new MacroEvent(Mods[i], false, 0));
            }
            else if (Mode == ModeDown)
            {
                foreach (int m in Mods) list.Add(new MacroEvent(m, true, 0));
                list.Add(new MacroEvent(Key, true, delay ? DelayTenths : 0));
            }
            else
            {
                list.Add(new MacroEvent(Key, false, delay ? DelayTenths : 0));
                for (int i = Mods.Count - 1; i >= 0; i--) list.Add(new MacroEvent(Mods[i], false, 0));
            }
            return list;
        }

        private static List<MacroEvent> CloneEvents(List<MacroEvent> src)
        {
            List<MacroEvent> list = new List<MacroEvent>();
            foreach (MacroEvent e in src)
            {
                MacroEvent c = new MacroEvent(e.KeyCode, e.IsDown, e.DelayTenths);
                c.DownBit = e.DownBit;
                list.Add(c);
            }
            return list;
        }

        /// <summary>把板内事件序列合成动作：紧跟的"按下 X / 松开 X"合成一行点按，其余按原样。</summary>
        public static List<MacroStep> FromEvents(List<MacroEvent> events, bool hasDelay)
        {
            List<MacroStep> steps = new List<MacroStep>();
            int i = 0;
            while (i < events.Count)
            {
                MacroEvent ev = events[i];
                bool pair = ev.IsDown && i + 1 < events.Count
                    && !events[i + 1].IsDown && events[i + 1].KeyCode == ev.KeyCode
                    && (!hasDelay || ev.DelayTenths == 0);
                if (pair)
                {
                    MacroStep s = new MacroStep(ev.KeyCode, ModeTap, 1, events[i + 1].DelayTenths, hasDelay);
                    s._raw = new List<MacroEvent> { ev, events[i + 1] };
                    steps.Add(s);
                    i += 2;
                    continue;
                }
                MacroStep one = new MacroStep(ev.KeyCode, ev.IsDown ? ModeDown : ModeUp, 1, ev.DelayTenths, hasDelay);
                one._raw = new List<MacroEvent> { ev };
                steps.Add(one);
                i++;
            }
            return steps;
        }

        public static List<MacroEvent> ToEvents(List<MacroStep> steps)
        {
            List<MacroEvent> list = new List<MacroEvent>();
            foreach (MacroStep s in steps) list.AddRange(s.ToEvents());
            return list;
        }

        public static List<MacroStep> FromQuick(List<QuickMacroEvent> events)
        {
            List<MacroEvent> conv = new List<MacroEvent>();
            foreach (QuickMacroEvent q in events) conv.Add(new MacroEvent(q.KeyCode, q.IsDown, 0));
            return FromEvents(conv, false);
        }

        public static List<QuickMacroEvent> ToQuick(List<MacroStep> steps)
        {
            List<QuickMacroEvent> list = new List<QuickMacroEvent>();
            foreach (MacroStep s in steps)
                foreach (MacroEvent e in s.ToEvents()) list.Add(new QuickMacroEvent(e.KeyCode, e.IsDown));
            return list;
        }

        public static int UsedEvents(List<MacroStep> steps)
        {
            int n = 0;
            foreach (MacroStep s in steps) n += s.EventCount;
            return n;
        }

        public static int TotalTenths(List<MacroStep> steps)
        {
            int n = 0;
            foreach (MacroStep s in steps) if (s.HasDelay) n += s.DelayTenths * Math.Max(1, s.Repeat);
            return n;
        }

        public static bool SameMods(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            foreach (int m in a) if (!b.Contains(m)) return false;
            return true;
        }
    }

    /// <summary>选按键：键盘图点选，或直接按真键；可带修饰键、只按下/只松开、次数、做完等。</summary>
    public class KeyPickDialog : Form
    {
        public List<int> ResultMods = new List<int>();
        public int ResultKey;
        public int ResultMode = MacroStep.ModeTap;
        public int ResultRepeat = 1;
        public int ResultDelayTenths;

        private bool _hasDelay;
        private string _layoutPath;
        private CheckBox _ctrl;
        private CheckBox _shift;
        private CheckBox _alt;
        private CheckBox _win;
        private RadioButton _rTap;
        private RadioButton _rDown;
        private RadioButton _rUp;
        private NumericUpDown _repeat;
        private NumericUpDown _delay;
        private Label _show;
        private Label _tip;
        private Dictionary<int, Button> _keyButtons = new Dictionary<int, Button>();
        private int _selected = -1;
        private System.Windows.Forms.Timer _modTimer;

        public KeyPickDialog(MacroStep current, bool hasDelay, string layoutPath)
        {
            _hasDelay = hasDelay;
            _layoutPath = layoutPath;

            Text = "选按键";
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Ui.Bg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;

            Label head = Ui.Label("点一下要用的键，或直接在键盘上按");
            head.Font = new Font(Font, FontStyle.Bold);
            head.Location = new Point(20, 16);
            Controls.Add(head);

            Label modCap = Ui.MutedLabel("修饰键");
            modCap.Location = new Point(452, 20);
            Controls.Add(modCap);
            _ctrl = Chk("Ctrl", 508);
            _shift = Chk("Shift", 578);
            _alt = Chk("Alt", 650);
            _win = Chk("Win", 716);

            int mode = current == null ? MacroStep.ModeTap : current.Mode;
            _rTap = Radio("点按（按下再松开）", 20, MacroStep.ModeTap, mode == MacroStep.ModeTap);
            _rDown = Radio("只按下", 190, MacroStep.ModeDown, mode == MacroStep.ModeDown);
            _rUp = Radio("只松开", 270, MacroStep.ModeUp, mode == MacroStep.ModeUp);

            Label repCap = Ui.MutedLabel("次数");
            repCap.Location = new Point(360, 54);
            Controls.Add(repCap);
            _repeat = new NumericUpDown();
            _repeat.Minimum = 1;
            _repeat.Maximum = 99;
            _repeat.Width = 56;
            _repeat.Location = new Point(400, 51);
            Ui.StyleNum(_repeat);
            _repeat.Value = current == null ? 1 : Math.Max(1, current.Repeat);
            _repeat.ValueChanged += delegate { UpdateShow(); };
            Controls.Add(_repeat);

            if (_hasDelay)
            {
                Label dCap = Ui.MutedLabel("做完等");
                dCap.Location = new Point(476, 54);
                Controls.Add(dCap);
                _delay = new NumericUpDown();
                _delay.Minimum = 0;
                _delay.Maximum = 127;
                _delay.DecimalPlaces = 1;
                _delay.Increment = 0.1M;
                _delay.Width = 70;
                _delay.Location = new Point(532, 51);
                Ui.StyleNum(_delay);
                _delay.Value = current == null ? 0 : current.DelayTenths / 10.0M;
                Controls.Add(_delay);
                Label dUnit = Ui.MutedLabel("秒");
                dUnit.Location = new Point(608, 54);
                Controls.Add(dUnit);
            }

            _show = Ui.Label("将要写入：");
            _show.Font = new Font(Font, FontStyle.Bold);
            _show.ForeColor = Ui.Accent;
            _show.Location = new Point(20, 90);
            Controls.Add(_show);

            BuildKeyboard();

            Button ok = Ui.Button("确定", true);
            ok.SetBounds(ClientSize.Width - 196, ClientSize.Height - 46, 92, 34);
            ok.Click += delegate { TryOk(); };
            Controls.Add(ok);
            Button cancel = Ui.Button("取消");
            cancel.SetBounds(ClientSize.Width - 96, ClientSize.Height - 46, 80, 34);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            _tip = Ui.MutedLabel("点按 = 按下再松开；勾了修饰键就先按下修饰键，做完再松开。双击键可直接确定。");
            _tip.AutoSize = false;
            _tip.SetBounds(20, ClientSize.Height - 42, ClientSize.Width - 240, 36);
            Controls.Add(_tip);

            _modTimer = new System.Windows.Forms.Timer();
            _modTimer.Interval = 100;
            _modTimer.Tick += delegate { SyncHeldMods(); };
            _modTimer.Start();
            FormClosing += delegate { _modTimer.Stop(); };

            if (current != null)
            {
                _ctrl.Checked = current.Mods.Contains(Ps2Keys.LCtl);
                _shift.Checked = current.Mods.Contains(Ps2Keys.LShift);
                _alt.Checked = current.Mods.Contains(Ps2Keys.LAlt);
                _win.Checked = current.Mods.Contains(Ps2Keys.LGui);
                if (current.Key > 0) Select(current.Key);
            }
            UpdateShow();
        }

        private CheckBox Chk(string text, int x)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(x, 19);
            c.ForeColor = Ui.Ink;
            c.CheckedChanged += delegate { UpdateShow(); };
            Controls.Add(c);
            return c;
        }

        private RadioButton Radio(string text, int x, int mode, bool on)
        {
            RadioButton r = new RadioButton();
            r.Text = text;
            r.AutoSize = true;
            r.Location = new Point(x, 52);
            r.ForeColor = Ui.Ink;
            r.Tag = mode;
            r.Checked = on;
            r.CheckedChanged += delegate { UpdateShow(); };
            Controls.Add(r);
            return r;
        }

        /// <summary>按住的真实修饰键同步到勾选框；只勾上，不替用户取消。</summary>
        private void SyncHeldMods()
        {
            Keys m = Control.ModifierKeys;
            if ((m & Keys.Control) != 0) _ctrl.Checked = true;
            if ((m & Keys.Shift) != 0) _shift.Checked = true;
            if ((m & Keys.Alt) != 0) _alt.Checked = true;
            if ((m & (Keys.LWin | Keys.RWin)) != 0) _win.Checked = true;
        }

        private List<int> CurrentMods()
        {
            List<int> mods = new List<int>();
            if (_ctrl.Checked) mods.Add(Ps2Keys.LCtl);
            if (_shift.Checked) mods.Add(Ps2Keys.LShift);
            if (_alt.Checked) mods.Add(Ps2Keys.LAlt);
            if (_win.Checked) mods.Add(Ps2Keys.LGui);
            return mods;
        }

        private static double ReadDouble(Dictionary<string, object> d, string key, double def)
        {
            object o;
            if (!d.TryGetValue(key, out o) || o == null) return def;
            try { return Convert.ToDouble(o); }
            catch { return def; }
        }

        /// <summary>按官方 keyindexmacro.json 的行/宽高摆一张键盘图。</summary>
        private void BuildKeyboard()
        {
            Panel board = new Panel();
            board.BackColor = Ui.Surface;
            board.Location = new Point(20, 118);
            Controls.Add(board);

            const int Unit = 42;
            const int UnitH = 32;
            int y = 0;
            int maxW = 0;

            JavaScriptSerializer ser = new JavaScriptSerializer();
            System.Collections.IList rows = null;
            try
            {
                using (StreamReader sr = new StreamReader(_layoutPath, System.Text.Encoding.UTF8))
                    rows = ser.DeserializeObject(sr.ReadToEnd()) as System.Collections.IList;
            }
            catch { }

            if (rows != null)
            {
                foreach (object rowObj in rows)
                {
                    System.Collections.IList row = rowObj as System.Collections.IList;
                    if (row == null) continue;
                    int x = 0;
                    double rowH = 1;
                    double rowMb = 0;
                    foreach (object k in row)
                    {
                        Dictionary<string, object> d = k as Dictionary<string, object>;
                        if (d == null) continue;
                        int idx = Convert.ToInt32(d["keyIndex"]);
                        string label = Convert.ToString(d["label"]).Replace("\r", "").Replace("\n", " ");
                        double w = ReadDouble(d, "width", 1);
                        double mr = ReadDouble(d, "marginRight", 0);
                        double h = ReadDouble(d, "height", 1);
                        double mb = ReadDouble(d, "marginBottom", 0);
                        if (idx > 0 && label.Length > 0)
                        {
                            // 标签比格子长就把格子撑宽一点，免得文字被截成 ES / Pr / CapsLo
                            double need = (label.Length * 9.5 + 14) / Unit;
                            if (need > w) w = need;
                            Button b = Ui.Button(label);
                            b.Font = new Font("Microsoft YaHei UI", 8F);
                            b.MinimumSize = Size.Empty;
                            b.AutoSize = false;
                            b.Padding = new Padding(0, 0, 0, 0);
                            b.Margin = new Padding(0);
                            b.TextAlign = ContentAlignment.MiddleCenter;
                            b.FlatAppearance.BorderSize = 1;
                            b.Size = new Size(Math.Max(20, (int)(w * Unit) - 5), Math.Max(20, (int)(h * UnitH) - 5));
                            b.Location = new Point(x + 3, y + 3);
                            b.Tag = idx;
                            if (Ps2Keys.IsMod(idx)) b.BackColor = Ui.Surface2;
                            b.Click += delegate(object s, EventArgs e) { Select((int)((Button)s).Tag); };
                            b.DoubleClick += delegate { TryOk(); };
                            board.Controls.Add(b);
                            _keyButtons[idx] = b;
                        }
                        x += (int)((w + mr) * Unit);
                        if (h > rowH) rowH = h;
                        if (mb > rowMb) rowMb = mb;
                    }
                    y += (int)(rowH * UnitH) + (int)(rowMb * UnitH);
                    if (x > maxW) maxW = x;
                }
            }
            board.Size = new Size(maxW + 10, y + 10);
            int w2 = Math.Max(760, maxW + 50);
            int h2 = board.Bottom + 92;
            ClientSize = new Size(w2, h2);
        }

        private void Select(int idx)
        {
            _selected = idx;
            foreach (KeyValuePair<int, Button> kv in _keyButtons)
            {
                bool on = kv.Key == idx;
                kv.Value.BackColor = on ? Ui.Accent : (Ps2Keys.IsMod(kv.Key) ? Ui.Surface2 : Ui.Surface);
                kv.Value.ForeColor = on ? Color.White : Ui.Ink;
                kv.Value.FlatAppearance.BorderColor = on ? Ui.AccentDark : Ui.Line;
            }
            UpdateShow();
        }

        private int CurrentMode()
        {
            if (_rDown.Checked) return MacroStep.ModeDown;
            if (_rUp.Checked) return MacroStep.ModeUp;
            return MacroStep.ModeTap;
        }

        private void UpdateShow()
        {
            if (_repeat != null) _repeat.Enabled = CurrentMode() == MacroStep.ModeTap;
            if (_show == null) return;
            List<int> mods = CurrentMods();
            string s = "";
            foreach (int m in mods) s += (s.Length > 0 ? " + " : "") + Ps2Keys.ModName(m);
            string k = _selected > 0 ? KeyCatalog.Label(_selected) : "（还没选键）";
            if (s.Length > 0) s += " + ";
            s += k;
            string verb = CurrentMode() == MacroStep.ModeDown ? "按下 " : (CurrentMode() == MacroStep.ModeUp ? "松开 " : "点按 ");
            string rep = (CurrentMode() == MacroStep.ModeTap && _repeat != null && _repeat.Value > 1) ? "  ×" + _repeat.Value : "";
            _show.Text = "将要写入：" + verb + s + rep;
        }

        private void TryOk()
        {
            if (_selected <= 0)
            {
                _tip.ForeColor = Ui.Warn;
                _tip.Text = "还没选键：点一下键盘图，或直接在键盘上按。";
                return;
            }
            ResultKey = _selected;
            ResultMods = CurrentMods();
            ResultMode = CurrentMode();
            ResultRepeat = (int)_repeat.Value;
            ResultDelayTenths = _delay == null ? 0 : (int)Math.Round(_delay.Value * 10);
            DialogResult = DialogResult.OK;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TryOk();
                return;
            }
            if (Ps2Keys.IsModifierVk((int)e.KeyCode)) return;
            int idx;
            if (Ps2Keys.TryFromVirtualKey((int)e.KeyCode, false, out idx))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Select(idx);
                SyncHeldMods();
            }
        }
    }

    /// <summary>输入一串英文/数字/符号，自动拆成按键序列（中文无法发送）。</summary>
    public class TextStepsDialog : Form
    {
        public List<MacroStep> Steps = new List<MacroStep>();
        private TextBox _box;
        private Label _preview;
        private bool _hasDelay;

        public TextStepsDialog(bool hasDelay)
        {
            _hasDelay = hasDelay;
            Text = "文本生成按键";
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Ui.Bg;
            ClientSize = new Size(540, 236);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            Label t = Ui.Label("输入要自动打出的内容");
            t.Font = new Font(Font, FontStyle.Bold);
            t.Location = new Point(22, 16);
            Controls.Add(t);

            _box = new TextBox();
            _box.BackColor = Ui.Surface;
            _box.ForeColor = Ui.Ink;
            _box.BorderStyle = BorderStyle.FixedSingle;
            _box.Font = new Font("Consolas", 11F);
            _box.Location = new Point(22, 46);
            _box.Size = new Size(496, 26);
            _box.TextChanged += delegate { UpdatePreview(); };
            Controls.Add(_box);

            Label note = Ui.MutedLabel("只支持英文、数字和键盘上的符号；每个字符拆成一次点按。中文输入法打不出来，不支持。");
            note.MaximumSize = new Size(490, 40);
            note.Location = new Point(22, 80);
            Controls.Add(note);

            _preview = Ui.MutedLabel("");
            _preview.MaximumSize = new Size(490, 60);
            _preview.Location = new Point(22, 122);
            Controls.Add(_preview);

            Button ok = Ui.Button("加入宏", true);
            ok.SetBounds(322, 192, 96, 34);
            ok.Click += delegate { Build(); };
            Controls.Add(ok);

            Button cancel = Ui.Button("取消");
            cancel.SetBounds(428, 192, 90, 34);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            ActiveControl = _box;
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            Steps.Clear();
            int bad = 0;
            foreach (char c in _box.Text)
            {
                int idx;
                bool shift;
                if (Ps2Keys.TryFromChar(c, out idx, out shift))
                {
                    if (Ps2Keys.IsMod(idx)) { bad++; continue; }
                    Steps.Add(new MacroStep(idx, MacroStep.ModeTap, 1, 0, _hasDelay, shift ? new int[] { Ps2Keys.LShift } : new int[0]));
                }
                else bad++;
            }
            List<string> parts = new List<string>();
            for (int i = 0; i < Math.Min(12, Steps.Count); i++) parts.Add(Steps[i].ComboName);
            _preview.Text = "将拆成 " + Steps.Count + " 次点按" + (parts.Count > 0 ? "：" + string.Join(" ", parts) + (Steps.Count > parts.Count ? " …" : "") : "")
                + (bad > 0 ? "（" + bad + " 个字符无法发送，会被跳过）" : "");
        }

        private void Build()
        {
            UpdatePreview();
            if (Steps.Count == 0)
            {
                _preview.ForeColor = Ui.Warn;
                _preview.Text = "没有可以发送的字符。";
                return;
            }
            DialogResult = DialogResult.OK;
        }
    }

    /// <summary>改延时：以秒为单位输入，内部换算成 0.1 秒。</summary>
    public class DelayDialog : Form
    {
        public int Tenths;
        private NumericUpDown _sec;

        public DelayDialog(int tenths, string title, string note)
        {
            Text = title;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Ui.Bg;
            ClientSize = new Size(400, 176);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            Label t = Ui.Label(note);
            t.MaximumSize = new Size(360, 40);
            t.Location = new Point(22, 16);
            Controls.Add(t);

            Label cap = Ui.MutedLabel("做完等");
            cap.Location = new Point(22, 66);
            Controls.Add(cap);
            _sec = new NumericUpDown();
            _sec.Minimum = 0;
            _sec.Maximum = 127;
            _sec.DecimalPlaces = 1;
            _sec.Increment = 0.1M;
            _sec.Width = 90;
            _sec.Location = new Point(86, 62);
            Ui.StyleNum(_sec);
            _sec.Value = tenths / 10.0M;
            Controls.Add(_sec);
            Label unit = Ui.MutedLabel("秒（0 到 12.7 秒，步进 0.1 秒）");
            unit.Location = new Point(184, 66);
            Controls.Add(unit);

            Button ok = Ui.Button("确定", true);
            ok.SetBounds(196, 128, 86, 32);
            ok.Click += delegate { Tenths = (int)Math.Round(_sec.Value * 10); DialogResult = DialogResult.OK; };
            Controls.Add(ok);
            Button cancel = Ui.Button("取消");
            cancel.SetBounds(290, 128, 86, 32);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;
        }
    }

    /// <summary>录制宏：全局键盘钩子记录真实按键的先后，F10 停止。鼠标不录（固件不支持）。</summary>
    public class RecorderDialog : Form
    {
        public List<MacroStep> Steps = new List<MacroStep>();

        private bool _hasDelay;
        private Form[] _hidden;
        private Label _count;
        private System.Windows.Forms.Timer _poll;
        private HookProc _proc;
        private IntPtr _hook = IntPtr.Zero;
        private HashSet<int> _down = new HashSet<int>();
        private int _lastMs;
        private bool _lastReleased = true;

        private const int WhKeyboardLl = 13;
        private const int WmKeyDown = 0x100;
        private const int WmKeyUp = 0x101;
        private const int WmSysKeyDown = 0x104;
        private const int WmSysKeyUp = 0x105;
        private const int VkF10 = 0x79;

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public int vkCode;
            public int scanCode;
            public int flags;
            public int time;
            public IntPtr extra;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public RecorderDialog(bool hasDelay, params Form[] hide)
        {
            _hasDelay = hasDelay;
            _hidden = hide;

            Text = "录制宏";
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Ui.Surface;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(360, 118);

            Label dot = Ui.Label("● 录制中");
            dot.Font = new Font(Font.FontFamily, 11F, FontStyle.Bold);
            dot.ForeColor = Ui.Accent;
            dot.Location = new Point(20, 16);
            Controls.Add(dot);

            _count = Ui.MutedLabel("已录 0 个动作");
            _count.Location = new Point(20, 48);
            Controls.Add(_count);

            Label tip = Ui.MutedLabel("去按要录的键，按 F10 停止；鼠标不录。");
            tip.Location = new Point(20, 70);
            Controls.Add(tip);

            Button stop = Ui.Button("停止（F10）", true);
            stop.SetBounds(230, 72, 112, 32);
            stop.Click += delegate { Finish(); };
            Controls.Add(stop);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 24, wa.Top + 24);

            _poll = new System.Windows.Forms.Timer();
            _poll.Interval = 50;
            _poll.Tick += delegate
            {
                if ((GetAsyncKeyState(VkF10) & 0x8000) != 0) Finish();
            };
            Shown += delegate { Start(); };
            FormClosing += delegate { Stop(); RestoreHidden(); };
        }

        private void Start()
        {
            foreach (Form f in _hidden)
            {
                if (f != null && f != this && f.Visible)
                {
                    f.Hide();
                    f.Tag = "rec_hidden";
                }
            }
            _lastMs = Environment.TickCount;
            _proc = HookCallback;
            _hook = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(null), 0);
            _poll.Start();
        }

        private void Stop()
        {
            _poll.Stop();
            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        /// <summary>把录制期间隐藏的窗口（主界面、宏编辑器）显示回来，否则点取消后主界面不回来，看起来像程序退出了。</summary>
        private void RestoreHidden()
        {
            foreach (Form f in _hidden)
            {
                if (f != null && f != this && (f.Tag as string) == "rec_hidden")
                {
                    f.Tag = null;
                    f.Show();
                }
            }
        }

        private void Finish()
        {
            Stop();
            Close();
            DialogResult = Steps.Count > 0 ? DialogResult.OK : DialogResult.Cancel;
        }

        private static bool Held(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private void AddStep(int vk, bool extended)
        {
            int idx;
            if (!Ps2Keys.TryFromVirtualKey(vk, extended, out idx))
            {
                _count.Text = "键码 " + vk + " 板子不支持，已跳过 · 已录 " + Steps.Count + " 个动作";
                return;
            }
            List<int> mods = new List<int>();
            if (Held(0x11)) mods.Add(Ps2Keys.LCtl);
            if (Held(0x10)) mods.Add(Ps2Keys.LShift);
            if (Held(0x12)) mods.Add(Ps2Keys.LAlt);
            if (Held(0x5B) || Held(0x5C)) mods.Add(Ps2Keys.LGui);

            int now = Environment.TickCount;
            if (_hasDelay && Steps.Count > 0)
            {
                int dt = (now - _lastMs + 50) / 100;
                Steps[Steps.Count - 1].DelayTenths = Math.Max(0, Math.Min(127, dt));
            }
            _lastMs = now;

            MacroStep last = Steps.Count > 0 ? Steps[Steps.Count - 1] : null;
            if (last != null && last.Mode == MacroStep.ModeTap && last.Key == idx && last.Repeat < 99
                && _lastReleased && MacroStep.SameMods(last.Mods, mods))
            {
                last.Repeat++;
            }
            else
            {
                Steps.Add(new MacroStep(idx, MacroStep.ModeTap, 1, 0, _hasDelay, mods.ToArray()));
            }
            _lastReleased = false;
            _count.Text = "已录 " + Steps.Count + " 个动作";
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                bool isDown = msg == WmKeyDown || msg == WmSysKeyDown;
                bool isUp = msg == WmKeyUp || msg == WmSysKeyUp;
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT s = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    int vk = s.vkCode;
                    if (vk != VkF10 && (s.flags & 0x10) == 0 && !Ps2Keys.IsModifierVk(vk))
                    {
                        if (isDown && !_down.Contains(vk))
                        {
                            _down.Add(vk);
                            AddStep(vk, (s.flags & 0x01) != 0);
                        }
                        else if (isUp)
                        {
                            _down.Remove(vk);
                            _lastReleased = true;
                        }
                    }
                }
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }
    }

    /// <summary>
    /// 宏编辑器：交互移植自 KeyMacroStudio 的 MacroEditorDialog。
    /// 一行一个动作；新动作插在选中行前；双击改；Delete 删；拖序号排序；Ctrl+C/V 复制粘贴。
    /// 同时服务自定义宏（有延迟，84 步）和快速宏（无延迟，48 步）。
    /// </summary>
    public class MacroEditorDialog : Form
    {
        public List<MacroStep> Steps;

        private bool _hasDelay;
        private int _capacity;
        private string _name;
        private string _layoutPath;
        private ListView _list;
        private Label _cap;
        private Label _status;
        private Button _btnPaste;
        private Button _btnPreview;
        private System.Windows.Forms.Timer _previewTimer;
        private int _previewIndex = -1;
        private List<int> _dragIndices;

        // 动作剪贴板：只在本进程里用，复制出去的动作可以在另一个宏里继续粘贴。
        private static List<MacroStep> _clip = new List<MacroStep>();

        public MacroEditorDialog(string name, string kind, List<MacroStep> steps, bool hasDelay, int capacity, string layoutPath)
        {
            _name = name;
            Steps = steps;
            _hasDelay = hasDelay;
            _capacity = capacity;
            _layoutPath = layoutPath;

            Text = "宏编辑器 · " + name;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Ui.Bg;
            ClientSize = new Size(860, 640);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            Label title = Ui.Label(name + "  ·  " + kind);
            title.Font = new Font(Font.FontFamily, 11F, FontStyle.Bold);
            title.Location = new Point(20, 16);
            Controls.Add(title);

            _cap = Ui.MutedLabel("");
            _cap.AutoSize = false;
            _cap.TextAlign = ContentAlignment.MiddleRight;
            _cap.SetBounds(440, 18, 400, 22);
            Controls.Add(_cap);

            Panel card = Ui.Card();
            card.SetBounds(20, 52, 820, 396);
            Controls.Add(card);

            _list = new ListView();
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.HideSelection = false;
            _list.MultiSelect = true;
            _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _list.BorderStyle = BorderStyle.None;
            _list.BackColor = Ui.Surface;
            _list.ForeColor = Ui.Ink;
            _list.Font = Font;
            _list.GridLines = false;
            _list.Dock = DockStyle.Fill;
            _list.AllowDrop = true;
            _list.SmallImageList = new ImageList();
            _list.SmallImageList.ImageSize = new Size(1, 26);
            _list.Columns.Add("#", 56);
            _list.Columns.Add("动作", _hasDelay ? 620 : 740);
            if (_hasDelay) _list.Columns.Add("做完等", 120);
            _list.DoubleClick += delegate { EditSelected(); };
            _list.KeyDown += ListKeyDown;
            _list.ItemDrag += delegate(object s, ItemDragEventArgs e)
            {
                if (e.Button == MouseButtons.Left && _list.SelectedIndices.Count > 0)
                {
                    _dragIndices = SelectedIndices();
                    _list.DoDragDrop(e.Item, DragDropEffects.Move);
                }
            };
            _list.DragOver += delegate(object s, DragEventArgs e) { e.Effect = _dragIndices == null ? DragDropEffects.None : DragDropEffects.Move; };
            _list.DragDrop += delegate(object s, DragEventArgs e)
            {
                if (_dragIndices == null) return;
                Point p = _list.PointToClient(new Point(e.X, e.Y));
                ListViewItem target = _list.GetItemAt(p.X, p.Y);
                int to = target == null ? _list.Items.Count - 1 : target.Index;
                bool after = target == null ? true : p.Y > target.Bounds.Top + target.Bounds.Height / 2;
                List<int> from = _dragIndices;
                _dragIndices = null;
                MoveTo(from, to, after);
            };
            card.Controls.Add(_list);

            _status = Ui.MutedLabel("");
            _status.AutoSize = false;
            _status.SetBounds(20, 456, 820, 22);
            Controls.Add(_status);

            FlowLayoutPanel row1 = Row(20, 484);
            AddBtn(row1, "＋ 按键", delegate { AddKey(); }, true);
            AddBtn(row1, "＋ 文本生成", delegate { AddText(); });
            AddBtn(row1, "● 录制宏", delegate { Record(); });
            if (_hasDelay) AddBtn(row1, "批量改延时", delegate { BatchDelay(); });
            _btnPreview = AddBtn(row1, "▶ 预演", delegate { TogglePreview(); });

            FlowLayoutPanel row2 = Row(20, 530);
            AddBtn(row2, "删除动作", delegate { RemoveSelected(); }).ForeColor = Ui.Accent;
            AddBtn(row2, "上移", delegate { MoveSelected(-1); });
            AddBtn(row2, "下移", delegate { MoveSelected(1); });
            AddBtn(row2, "全选", delegate { SelectAll(); });
            AddBtn(row2, "复制", delegate { CopySelected(); });
            _btnPaste = AddBtn(row2, "粘贴", delegate { PasteClipboard(); });
            AddBtn(row2, "清空", delegate { ClearAll(); });

            string hint = "双击某行直接改；拖最左边的序号可上下排序；选中行后点「删除动作」或按 Delete；Ctrl+C/V 复制粘贴，Ctrl+↑↓ 上下移。"
                + (hasDelay ? "「做完等」= 这一步做完等多久再走下一步。" : "快速宏节奏由固件决定，不支持延时。");
            Label tip = Ui.MutedLabel(hint);
            tip.AutoSize = false;
            tip.SetBounds(20, 580, 600, 50);
            Controls.Add(tip);

            Button ok = Ui.Button("保存", true);
            ok.SetBounds(632, 592, 104, 34);
            ok.Click += delegate { Apply(); };
            Controls.Add(ok);

            Button cancel = Ui.Button("取消");
            cancel.SetBounds(748, 592, 92, 34);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            _previewTimer = new System.Windows.Forms.Timer();
            _previewTimer.Tick += delegate { PreviewTick(); };

            RefreshList();
            Shown += delegate { _list.Invalidate(); };
        }

        private FlowLayoutPanel Row(int x, int y)
        {
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.SetBounds(x, y, 820, 42);
            row.WrapContents = false;
            row.BackColor = Ui.Bg;
            Controls.Add(row);
            return row;
        }

        private Button AddBtn(FlowLayoutPanel row, string text, EventHandler onClick)
        {
            return AddBtn(row, text, onClick, false);
        }

        private Button AddBtn(FlowLayoutPanel row, string text, EventHandler onClick, bool primary)
        {
            Button b = Ui.Button(text, primary);
            b.Margin = new Padding(0, 2, 8, 2);
            b.Click += onClick;
            row.Controls.Add(b);
            return b;
        }

        // ─────────── 列表 ───────────

        private void RefreshList()
        {
            StopPreview();
            _list.BeginUpdate();
            _list.Items.Clear();
            for (int i = 0; i < Steps.Count; i++)
            {
                MacroStep s = Steps[i];
                ListViewItem it = new ListViewItem((i + 1).ToString("00"));
                it.SubItems.Add(s.Caption);
                if (_hasDelay) it.SubItems.Add(s.DelayText);
                it.ForeColor = s.Mode == MacroStep.ModeTap ? Ui.Ink : (s.Mode == MacroStep.ModeDown ? Ui.Accent : Ui.Muted);
                it.Tag = i;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            UpdateCaption();
            UpdatePasteButton();
        }

        private void UpdateCaption()
        {
            int used = MacroStep.UsedEvents(Steps);
            string text = used + "/" + _capacity + " 步 · " + Steps.Count + " 动作";
            if (_hasDelay) text += " · 等待合计 " + (MacroStep.TotalTenths(Steps) / 10.0).ToString("0.#") + " 秒";
            if (used > _capacity)
            {
                _cap.ForeColor = Ui.Warn;
                text = "超出：已用 " + text;
            }
            else
            {
                _cap.ForeColor = Ui.Muted;
                text = "已用 " + text;
            }
            _cap.Text = text;
        }

        private void SetStatus(string msg)
        {
            _status.Text = msg;
        }

        private int Selected()
        {
            return _list.SelectedIndices.Count > 0 ? _list.SelectedIndices[0] : -1;
        }

        private List<int> SelectedIndices()
        {
            List<int> list = new List<int>();
            foreach (int i in _list.SelectedIndices) list.Add(i);
            list.Sort();
            return list;
        }

        private void SelectOnly(int index)
        {
            _list.SelectedIndices.Clear();
            if (index >= 0 && index < _list.Items.Count)
            {
                _list.Items[index].Selected = true;
                _list.Items[index].Focused = true;
                _list.EnsureVisible(index);
            }
        }

        private void SelectRange(int from, int count)
        {
            _list.SelectedIndices.Clear();
            for (int i = from; i < from + count && i < _list.Items.Count; i++) _list.Items[i].Selected = true;
            if (from < _list.Items.Count) _list.EnsureVisible(from);
        }

        /// <summary>新增动作统一插到当前选中行的位置；没选中才追加到末尾。</summary>
        private int InsertSteps(List<MacroStep> items)
        {
            if (items == null || items.Count == 0) return -1;
            int at = Selected();
            if (at < 0) at = Steps.Count;
            Steps.InsertRange(at, items);
            RefreshList();
            SelectRange(at, items.Count);
            return at;
        }

        private void AfterInsert(string what, int at, int count)
        {
            SetStatus(what + "已插到第 " + (at + 1) + " 行前面" + (MacroStep.UsedEvents(Steps) > _capacity ? "（已超出 " + _capacity + " 步，保存前删几个）" : ""));
            if (count == 1) SelectOnly(at);
        }

        // ─────────── 增删改 ───────────

        private void AddKey()
        {
            KeyPickDialog dlg = new KeyPickDialog(null, _hasDelay, _layoutPath);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<MacroStep> one = new List<MacroStep>();
            one.Add(new MacroStep(dlg.ResultKey, dlg.ResultMode, dlg.ResultRepeat, dlg.ResultDelayTenths, _hasDelay, dlg.ResultMods.ToArray()));
            int at = InsertSteps(one);
            AfterInsert(dlg.ResultMode == MacroStep.ModeDown ? "按下" : (dlg.ResultMode == MacroStep.ModeUp ? "松开" : "点按"), at, 1);
        }

        private void AddText()
        {
            TextStepsDialog dlg = new TextStepsDialog(_hasDelay);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<MacroStep> items = new List<MacroStep>();
            foreach (MacroStep s in dlg.Steps) items.Add(s);
            int at = InsertSteps(items);
            AfterInsert("文本 " + items.Count + " 次点按", at, items.Count);
        }

        private void Record()
        {
            RecorderDialog dlg = new RecorderDialog(_hasDelay, this, Owner as Form);
            dlg.ShowDialog();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            if (Owner != null && !Owner.Visible) Owner.Show();   // 保险：录制窗口无论怎么关的，主界面都得回来
            Activate();
            BringToFront();
            if (dlg.DialogResult != DialogResult.OK || dlg.Steps.Count == 0)
            {
                SetStatus("这次没录到东西。");
                return;
            }
            List<MacroStep> items = new List<MacroStep>();
            foreach (MacroStep s in dlg.Steps) items.Add(s);
            int at = InsertSteps(items);
            AfterInsert("录到 " + items.Count + " 个动作", at, items.Count);
        }

        private void EditSelected()
        {
            int i = Selected();
            if (i < 0) return;
            MacroStep old = Steps[i];
            KeyPickDialog dlg = new KeyPickDialog(old, _hasDelay, _layoutPath);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            Steps[i] = new MacroStep(dlg.ResultKey, dlg.ResultMode, dlg.ResultRepeat, dlg.ResultDelayTenths, _hasDelay, dlg.ResultMods.ToArray());
            RefreshList();
            SelectOnly(i);
            SetStatus("第 " + (i + 1) + " 行已改成：" + Steps[i].Caption.Trim());
        }

        private void BatchDelay()
        {
            List<int> sel = SelectedIndices();
            if (sel.Count == 0)
            {
                SetStatus("先选中要改延时的行（可按住 Ctrl 多选）。");
                return;
            }
            DelayDialog dlg = new DelayDialog(Steps[sel[0]].DelayTenths, "批量改延时（" + sel.Count + " 个动作）", "这些动作做完都等这么久再走下一步。");
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            foreach (int i in sel)
            {
                Steps[i] = new MacroStep(Steps[i].Key, Steps[i].Mode, Steps[i].Repeat, dlg.Tenths, _hasDelay, Steps[i].Mods.ToArray());
            }
            RefreshList();
            SetStatus("已把 " + sel.Count + " 个动作的等待改成 " + (dlg.Tenths / 10.0).ToString("0.#") + " 秒");
        }

        private void RemoveSelected()
        {
            List<int> sel = SelectedIndices();
            if (sel.Count == 0) return;
            int first = sel[0];
            for (int i = sel.Count - 1; i >= 0; i--) Steps.RemoveAt(sel[i]);
            RefreshList();
            SelectOnly(Math.Min(first, Steps.Count - 1));
            SetStatus("已删除 " + sel.Count + " 个动作。");
        }

        private void MoveSelected(int delta)
        {
            List<int> sel = SelectedIndices();
            if (sel.Count == 0) return;
            if (sel.Count == 1)
            {
                int target = sel[0] + delta;
                if (target < 0 || target >= Steps.Count) return;
                MoveTo(sel, target, delta < 0);
                return;
            }
            // 多选：按连续块整体挪；不是连续块就只挪第一行
            bool contiguous = true;
            for (int i = 1; i < sel.Count; i++) if (sel[i] != sel[i - 1] + 1) { contiguous = false; break; }
            if (!contiguous) { MoveSelectedOne(sel[0], delta); return; }
            int to = delta < 0 ? sel[0] - 1 : sel[sel.Count - 1] + 1;
            if (to < 0 || to >= Steps.Count) return;
            MoveTo(sel, to, delta > 0);
        }

        private void MoveSelectedOne(int index, int delta)
        {
            int target = index + delta;
            if (target < 0 || target >= Steps.Count) return;
            MoveTo(new List<int> { index }, target, delta > 0);
        }

        /// <summary>把 indices 这些行挪到第 to 行之前（after=false）或之后（after=true）。</summary>
        private void MoveTo(List<int> indices, int to, bool after)
        {
            if (indices == null || indices.Count == 0 || Steps.Count == 0) return;
            int min = indices[0];
            int max = indices[indices.Count - 1];
            int raw = to + (after ? 1 : 0);
            if (raw == min || raw == max + 1) return;   // 原地不动

            List<MacroStep> moved = new List<MacroStep>();
            foreach (int i in indices) moved.Add(Steps[i]);
            int shift = 0;
            foreach (int i in indices) if (i < raw) shift++;
            int insertAt = raw - shift;
            for (int i = indices.Count - 1; i >= 0; i--) Steps.RemoveAt(indices[i]);
            if (insertAt < 0) insertAt = 0;
            if (insertAt > Steps.Count) insertAt = Steps.Count;
            Steps.InsertRange(insertAt, moved);
            RefreshList();
            SelectRange(insertAt, moved.Count);
            SetStatus("已把 " + moved.Count + " 个动作挪到第 " + (insertAt + 1) + " 行" + (after ? "起" : "前面") + "。");
        }

        private void SelectAll()
        {
            foreach (ListViewItem it in _list.Items) it.Selected = true;
        }

        private void CopySelected()
        {
            List<int> sel = SelectedIndices();
            if (sel.Count == 0) return;
            _clip.Clear();
            foreach (int i in sel) _clip.Add(Steps[i].Clone());
            UpdatePasteButton();
            SetStatus("已复制 " + sel.Count + " 个动作，可以在别的宏里粘贴。");
        }

        private void PasteClipboard()
        {
            if (_clip.Count == 0) return;
            List<MacroStep> items = new List<MacroStep>();
            foreach (MacroStep s in _clip)
            {
                MacroStep c = new MacroStep(s.Key, s.Mode, s.Repeat, _hasDelay ? s.DelayTenths : 0, _hasDelay, s.Mods.ToArray());
                items.Add(c);
            }
            int at = InsertSteps(items);
            AfterInsert("粘贴", at, items.Count);
        }

        private void UpdatePasteButton()
        {
            if (_btnPaste != null) _btnPaste.Enabled = _clip.Count > 0;
        }

        private void ClearAll()
        {
            if (Steps.Count == 0) return;
            if (MessageBox.Show(this, "清空这个宏的全部 " + Steps.Count + " 个动作？（保存前可以点「取消」放弃）", "清空", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            Steps.Clear();
            RefreshList();
            SetStatus("已清空，点「取消」可以放弃这次修改。");
        }

        private void ListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                RemoveSelected();
                e.SuppressKeyPress = true;
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                EditSelected();
                e.SuppressKeyPress = true;
                return;
            }
            if (!e.Control) return;
            if (e.KeyCode == Keys.C) { CopySelected(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.V) { PasteClipboard(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.A) { SelectAll(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Up) { MoveSelected(-1); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Down) { MoveSelected(1); e.SuppressKeyPress = true; }
        }

        // ─────────── 预演（只高亮，不发真实按键） ───────────

        private void TogglePreview()
        {
            if (_previewTimer.Enabled) { StopPreview(); return; }
            if (Steps.Count == 0) return;
            _previewIndex = 0;
            _btnPreview.Text = "■ 停止";
            SetStatus("预演中：只是模拟走一遍并高亮，不会真的按键。");
            PreviewTick();
        }

        private void PreviewTick()
        {
            if (_previewIndex >= Steps.Count) { StopPreview(); return; }
            foreach (ListViewItem it in _list.Items) it.BackColor = Ui.Surface;
            ListViewItem cur = _list.Items[_previewIndex];
            cur.BackColor = Ui.Surface2;
            cur.EnsureVisible();
            int ms = 160 + (_hasDelay ? Steps[_previewIndex].DelayTenths * 100 : 0) + Math.Max(0, Steps[_previewIndex].Repeat - 1) * 120;
            _previewIndex++;
            _previewTimer.Interval = ms;
            _previewTimer.Start();
        }

        private void StopPreview()
        {
            if (_previewTimer == null) return;
            _previewTimer.Stop();
            _previewIndex = -1;
            if (_btnPreview != null) _btnPreview.Text = "▶ 预演";
            if (_list != null) foreach (ListViewItem it in _list.Items) it.BackColor = Ui.Surface;
        }

        private void Apply()
        {
            int used = MacroStep.UsedEvents(Steps);
            if (used > _capacity)
            {
                MessageBox.Show(this, "放不下：已用 " + used + " 步，这个宏上限 " + _capacity + " 步。先删几个动作再保存。", "超出容量", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            foreach (MacroStep s in Steps)
            {
                if (s.Key <= 0)
                {
                    MessageBox.Show(this, "有一个动作还没选键。", "还没选键", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            StopPreview();
            DialogResult = DialogResult.OK;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopPreview();
            base.OnFormClosing(e);
        }
    }
}
