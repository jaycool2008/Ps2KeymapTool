using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Ps2KeymapTool
{
    public class MainForm : Form
    {
        public const string Version = "1.2.0";

        private KeymapModel _model = new KeymapModel();
        private QuickMacroModel _qmacro = new QuickMacroModel();
        private CustomMacroModel _customMacros = new CustomMacroModel();
        private byte[] _dual;
        private int _layer;
        private int _selected = -1;
        private int _customIndex;
        private int _quickIndex;

        private Label _versionLabel;
        private Label _statusLabel;
        private ComboBox _layerCombo;
        private ComboBox _keyCombo;
        private Dictionary<int, Button> _buttons = new Dictionary<int, Button>();
        private TextBox _log;
        private Panel _keyPanel;
        private Panel _customPanel;
        private Panel _quickPanel;
        private Panel _logPanel;
        private Button[] _tabButtons;

        private ComboBox _customMacroCombo;
        private ListView _customList;
        private Label _customCountLabel;
        private Label _customSummary;

        private ComboBox _quickMacroCombo;
        private ListView _quickList;
        private Label _quickCountLabel;
        private Label _quickSummary;

        private static readonly Color Bg = ColorTranslator.FromHtml("#F6F4EF");
        private static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
        private static readonly Color Surface2 = ColorTranslator.FromHtml("#EFEBE3");
        private static readonly Color Line = ColorTranslator.FromHtml("#DBD5C8");
        private static readonly Color Ink = ColorTranslator.FromHtml("#17150F");
        private static readonly Color Ink2 = ColorTranslator.FromHtml("#4A453C");
        private static readonly Color Muted = ColorTranslator.FromHtml("#7A746A");
        private static readonly Color Accent = ColorTranslator.FromHtml("#AD4E2A");
        private static readonly Color AccentDark = ColorTranslator.FromHtml("#963F20");

        public MainForm()
        {
            Text = "PS2 键位读写工具";
            Width = 1180;
            Height = 768;
            MinimumSize = new Size(960, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Bg;
            KeyCatalog.Load(Path.Combine(DeviceBridge.BaseDir, "data"));
            BuildUi();
        }

        private void BuildUi()
        {
            _keyPanel = CreateContentPanel();
            _customPanel = CreateContentPanel();
            _quickPanel = CreateContentPanel();
            _logPanel = CreateContentPanel();
            Controls.Add(_keyPanel);
            Controls.Add(_customPanel);
            Controls.Add(_quickPanel);
            Controls.Add(_logPanel);

            BuildKeyTab(_keyPanel);
            BuildCustomTab(_customPanel);
            BuildQuickTab(_quickPanel);

            _log = new TextBox();
            _log.Dock = DockStyle.Fill;
            _log.Multiline = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.ReadOnly = true;
            _log.BackColor = Surface;
            _log.Font = new Font("Consolas", 9.5F);
            _log.Margin = new Padding(12);
            _logPanel.Padding = new Padding(12);
            _logPanel.Controls.Add(_log);

            Panel tabBar = new Panel();
            tabBar.Dock = DockStyle.Top;
            tabBar.Height = 40;
            tabBar.BackColor = Bg;
            Controls.Add(tabBar);

            FlowLayoutPanel tabFlow = new FlowLayoutPanel();
            tabFlow.Dock = DockStyle.Fill;
            tabFlow.Padding = new Padding(12, 6, 12, 6);
            tabFlow.WrapContents = false;
            tabBar.Controls.Add(tabFlow);

            string[] tabNames = { "键位", "自定义宏", "快速宏", "日志" };
            _tabButtons = new Button[tabNames.Length];
            for (int i = 0; i < tabNames.Length; i++)
            {
                int index = i;
                Button tab = MakeTabButton(tabNames[i], delegate { SwitchTab(index); });
                _tabButtons[i] = tab;
                tabFlow.Controls.Add(tab);
            }

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 116;
            top.BackColor = Surface;
            top.Padding = new Padding(0, 0, 0, 8);
            Controls.Add(top);

            _versionLabel = new Label();
            _versionLabel.Text = "版本 v" + Version;
            _versionLabel.AutoSize = true;
            _versionLabel.ForeColor = Muted;
            _versionLabel.Location = new Point(16, 14);
            top.Controls.Add(_versionLabel);

            Label title = new Label();
            title.Text = "ps2avrGB 中文读写工具";
            title.AutoSize = true;
            title.Font = new Font(Font, FontStyle.Bold);
            title.ForeColor = Ink;
            title.Location = new Point(112, 13);
            top.Controls.Add(title);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Location = new Point(0, 42);
            flow.Size = new Size(top.Width, 70);
            flow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            flow.Padding = new Padding(12, 6, 12, 6);
            flow.WrapContents = true;
            flow.AutoScroll = false;
            top.Controls.Add(flow);

            AddToolButton(flow, "读取键位", delegate { ReadKeymap(); });
            AddToolButton(flow, "读取自定义宏", delegate { ReadMacro(); });
            AddToolButton(flow, "读取双动", delegate { ReadDual(); });
            AddToolButton(flow, "读取快速宏", delegate { ReadQuickMacro(); });
            AddToolButton(flow, "保存键位", delegate { SaveJson(); });
            AddToolButton(flow, "打开键位", delegate { LoadJson(); });
            AddToolButton(flow, "导出 Flash HEX", delegate { ExportHex(); });
            AddToolButton(flow, "刷写 Flash", delegate { FlashToDevice(); }, true);

            Controls.SetChildIndex(top, Controls.Count - 1);
            Controls.SetChildIndex(tabBar, Controls.Count - 2);

            FillKeyCombo(_keyCombo);
            RefreshGrid();
            RefreshCustom();
            RefreshQuick();
            SwitchTab(0);
        }

        private Panel CreateContentPanel()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.BackColor = Bg;
            panel.Padding = new Padding(12);
            panel.Visible = false;
            return panel;
        }

        private Panel[] NewSplit(Panel page, int leftWidth)
        {
            Panel left = new Panel();
            left.Dock = DockStyle.Left;
            left.Width = leftWidth;
            left.BackColor = Bg;
            left.Padding = new Padding(4);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Surface;

            page.Controls.Add(right);
            page.Controls.Add(left);
            return new[] { left, right };
        }

        private void BuildKeyTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 500);
            Panel left = panels[0];
            Panel right = panels[1];

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.RowCount = 6;
            table.ColumnCount = 4;
            table.Padding = new Padding(8);
            for (int r = 0; r < 6; r++) table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 6));
            for (int c = 0; c < 4; c++) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 4));

            int[,] layout = BuildPhysicalLayout();
            for (int i = 0; i < layout.GetLength(0); i++)
            {
                int slot = layout[i, 0];
                Button b = MakeKeyButton();
                b.Tag = slot;
                b.Click += delegate(object s, EventArgs e) { SelectCell((Button)s); };
                _buttons[slot] = b;
                table.Controls.Add(b, layout[i, 2], layout[i, 1]);
                if (layout[i, 3] > 1) table.SetRowSpan(b, layout[i, 3]);
                if (layout[i, 4] > 1) table.SetColumnSpan(b, layout[i, 4]);
            }
            left.Controls.Add(table);

            Panel side = new Panel();
            side.Dock = DockStyle.Fill;
            side.BackColor = Surface;
            side.Padding = new Padding(20);
            right.Controls.Add(side);

            Label layerLabel = MakeLabel("层");
            layerLabel.Location = new Point(20, 24);
            side.Controls.Add(layerLabel);

            _layerCombo = new ComboBox();
            StyleCombo(_layerCombo);
            _layerCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _layerCombo.Location = new Point(96, 21);
            _layerCombo.Width = 140;
            for (int i = 0; i < KeymapModel.Layers; i++) _layerCombo.Items.Add("层 " + (i + 1));
            _layerCombo.SelectedIndex = 0;
            _layerCombo.SelectedIndexChanged += delegate { _layer = _layerCombo.SelectedIndex; RefreshGrid(); };
            side.Controls.Add(_layerCombo);

            Label keyLabel = MakeLabel("键值");
            keyLabel.Location = new Point(20, 72);
            side.Controls.Add(keyLabel);

            _keyCombo = new ComboBox();
            StyleCombo(_keyCombo);
            _keyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _keyCombo.Location = new Point(96, 69);
            _keyCombo.Width = 280;
            _keyCombo.SelectedIndexChanged += delegate { ApplySelectedKey(); };
            side.Controls.Add(_keyCombo);

            _statusLabel = MakeLabel("就绪");
            _statusLabel.Location = new Point(20, 124);
            _statusLabel.ForeColor = Muted;
            side.Controls.Add(_statusLabel);

            Label note = MakeLabel("先在左侧点选键帽，再在右侧选择键值；长键重复槽位会自动同步。");
            note.Location = new Point(20, 164);
            note.Width = 360;
            note.ForeColor = Muted;
            side.Controls.Add(note);
        }

        private void BuildCustomTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 560);
            Panel left = panels[0];
            Panel right = panels[1];

            Panel listHead = new Panel();
            listHead.Dock = DockStyle.Top;
            listHead.Height = 42;
            listHead.BackColor = Surface;
            left.Controls.Add(listHead);

            _customList = MakeList(true);
            _customList.Location = new Point(0, 42);
            _customList.Size = new Size(left.ClientSize.Width, left.ClientSize.Height - 42);
            _customList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _customList.DoubleClick += delegate { EditCustomMacro(); };
            left.Controls.Add(_customList);

            Label macroLabel = MakeLabel("宏编号");
            macroLabel.Location = new Point(16, 12);
            listHead.Controls.Add(macroLabel);

            _customMacroCombo = new ComboBox();
            StyleCombo(_customMacroCombo);
            _customMacroCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _customMacroCombo.Location = new Point(92, 9);
            _customMacroCombo.Width = 150;
            for (int i = 1; i <= ProtocolConstants.CustomMacroCount; i++) _customMacroCombo.Items.Add("CST Mac " + i);
            _customMacroCombo.SelectedIndex = 0;
            _customMacroCombo.SelectedIndexChanged += delegate { _customIndex = _customMacroCombo.SelectedIndex; RefreshCustom(); };
            listHead.Controls.Add(_customMacroCombo);

            _customCountLabel = MakeLabel("");
            _customCountLabel.ForeColor = Muted;
            _customCountLabel.Location = new Point(270, 12);
            listHead.Controls.Add(_customCountLabel);

            Panel editor = new Panel();
            editor.Dock = DockStyle.Fill;
            editor.BackColor = Surface;
            editor.Padding = new Padding(20);
            right.Controls.Add(editor);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(20, 20);
            actions.Size = new Size(500, 110);
            actions.WrapContents = true;
            actions.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            editor.Controls.Add(actions);

            Button edit = MakeButton("打开编辑器", delegate { EditCustomMacro(); }, true);
            edit.MinimumSize = new Size(120, 36);
            actions.Controls.Add(edit);
            actions.Controls.Add(MakeButton("导出 Flash HEX", delegate { ExportHex(); }));
            actions.Controls.Add(MakeButton("刷写 Flash", delegate { FlashToDevice(); }, true));

            _customSummary = MakeLabel("");
            _customSummary.AutoSize = false;
            _customSummary.ForeColor = Ink2;
            _customSummary.Location = new Point(20, 140);
            _customSummary.Size = new Size(500, 70);
            editor.Controls.Add(_customSummary);

            Label note = MakeLabel("左边双击某个动作也能直接打开编辑器。编辑完先「导出 Flash HEX」保存文件，或直接「刷写 Flash」写进键盘（会连键位、双动一起写）。");
            note.Location = new Point(20, 220);
            note.Size = new Size(500, 90);
            note.ForeColor = Muted;
            note.AutoSize = false;
            note.TextAlign = ContentAlignment.TopLeft;
            editor.Controls.Add(note);
        }

        private void BuildQuickTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 560);
            Panel left = panels[0];
            Panel right = panels[1];

            Panel listHead = new Panel();
            listHead.Dock = DockStyle.Top;
            listHead.Height = 42;
            listHead.BackColor = Surface;
            left.Controls.Add(listHead);

            _quickList = MakeList(false);
            _quickList.Location = new Point(0, 42);
            _quickList.Size = new Size(left.ClientSize.Width, left.ClientSize.Height - 42);
            _quickList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _quickList.DoubleClick += delegate { EditQuickMacro(); };
            left.Controls.Add(_quickList);

            Label macroLabel = MakeLabel("宏编号");
            macroLabel.Location = new Point(16, 12);
            listHead.Controls.Add(macroLabel);

            _quickMacroCombo = new ComboBox();
            StyleCombo(_quickMacroCombo);
            _quickMacroCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _quickMacroCombo.Location = new Point(92, 9);
            _quickMacroCombo.Width = 150;
            for (int i = 1; i <= ProtocolConstants.QuickMacroCount; i++) _quickMacroCombo.Items.Add("KEY MAC " + i);
            _quickMacroCombo.SelectedIndex = 0;
            _quickMacroCombo.SelectedIndexChanged += delegate { _quickIndex = _quickMacroCombo.SelectedIndex; RefreshQuick(); };
            listHead.Controls.Add(_quickMacroCombo);

            _quickCountLabel = MakeLabel("");
            _quickCountLabel.ForeColor = Muted;
            _quickCountLabel.Location = new Point(270, 12);
            listHead.Controls.Add(_quickCountLabel);

            Panel editor = new Panel();
            editor.Dock = DockStyle.Fill;
            editor.BackColor = Surface;
            editor.Padding = new Padding(20);
            right.Controls.Add(editor);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(20, 20);
            actions.Size = new Size(500, 110);
            actions.WrapContents = true;
            actions.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            editor.Controls.Add(actions);

            Button edit = MakeButton("打开编辑器", delegate { EditQuickMacro(); }, true);
            edit.MinimumSize = new Size(120, 36);
            actions.Controls.Add(edit);
            actions.Controls.Add(MakeButton("写回快速宏", delegate { WriteQuickMacro(); }, true));
            actions.Controls.Add(MakeButton("保存 JSON", delegate { SaveQuickMacro(); }));
            actions.Controls.Add(MakeButton("打开 JSON", delegate { LoadQuickMacro(); }));

            _quickSummary = MakeLabel("");
            _quickSummary.AutoSize = false;
            _quickSummary.ForeColor = Ink2;
            _quickSummary.Location = new Point(20, 140);
            _quickSummary.Size = new Size(500, 70);
            editor.Controls.Add(_quickSummary);

            Label note = MakeLabel("快速宏存在 EEPROM，改完点「写回快速宏」直接生效，不用刷 Flash。双击左边某个动作也能打开编辑器。");
            note.Location = new Point(20, 220);
            note.Size = new Size(500, 90);
            note.ForeColor = Muted;
            note.AutoSize = false;
            note.TextAlign = ContentAlignment.TopLeft;
            editor.Controls.Add(note);
        }

        private ListView MakeList(bool hasDelay)
        {
            ListView list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = false;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Surface;
            list.ForeColor = Ink;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.HideSelection = false;
            list.SmallImageList = new ImageList();
            list.SmallImageList.ImageSize = new Size(1, 26);
            list.Columns.Add("#", 56);
            list.Columns.Add("动作", hasDelay ? 380 : 480);
            if (hasDelay) list.Columns.Add("做完等", 100);
            return list;
        }

        private Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Ink;
            return l;
        }

        private static void StyleCombo(ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = Surface;
            combo.ForeColor = Ink;
        }

        private Button MakeKeyButton()
        {
            Button b = new Button();
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(3);
            b.BackColor = Surface;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Surface2;
            b.FlatAppearance.MouseDownBackColor = Line;
            b.ForeColor = Ink;
            b.Font = new Font("Microsoft YaHei UI", 9.5F);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void AddToolButton(FlowLayoutPanel parent, string text, EventHandler onClick, bool primary)
        {
            parent.Controls.Add(MakeButton(text, onClick, primary));
        }

        private void AddToolButton(FlowLayoutPanel parent, string text, EventHandler onClick)
        {
            AddToolButton(parent, text, onClick, false);
        }

        private Button MakeButton(string text, EventHandler onClick, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(82, 30);
            b.Padding = new Padding(10, 4, 10, 4);
            b.Margin = new Padding(0, 2, 8, 2);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = primary ? Accent : Surface;
            b.ForeColor = primary ? Color.White : Ink;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = primary ? AccentDark : Surface2;
            b.FlatAppearance.MouseDownBackColor = primary ? AccentDark : Line;
            b.Cursor = Cursors.Hand;
            b.Click += onClick;
            return b;
        }

        private Button MakeButton(string text, EventHandler onClick)
        {
            return MakeButton(text, onClick, false);
        }

        private Button MakeTabButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(96, 28);
            b.Padding = new Padding(12, 3, 12, 3);
            b.Margin = new Padding(0, 0, 8, 0);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Surface;
            b.ForeColor = Ink;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Surface2;
            b.FlatAppearance.MouseDownBackColor = Line;
            b.Cursor = Cursors.Hand;
            b.Click += onClick;
            return b;
        }

        private void SwitchTab(int index)
        {
            Panel[] panels = { _keyPanel, _customPanel, _quickPanel, _logPanel };
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].Visible = i == index;
                if (_tabButtons != null && i < _tabButtons.Length)
                {
                    _tabButtons[i].BackColor = i == index ? Accent : Surface;
                    _tabButtons[i].ForeColor = i == index ? Color.White : Ink;
                    _tabButtons[i].FlatAppearance.MouseOverBackColor = i == index ? AccentDark : Surface2;
                }
            }
        }

        private static int[,] BuildPhysicalLayout()
        {
            return new[,]
            {
                { 0,  0, 0, 1, 1 },
                { 1,  0, 1, 1, 1 },
                { 2,  0, 2, 1, 1 },
                { 3,  0, 3, 1, 1 },
                { 8,  1, 0, 1, 1 },
                { 9,  1, 1, 1, 1 },
                { 10, 1, 2, 1, 1 },
                { 11, 1, 3, 1, 1 },
                { 16, 2, 0, 1, 1 },
                { 17, 2, 1, 1, 1 },
                { 18, 2, 2, 1, 1 },
                { 19, 2, 3, 2, 1 },
                { 24, 3, 0, 1, 1 },
                { 25, 3, 1, 1, 1 },
                { 26, 3, 2, 1, 1 },
                { 32, 4, 0, 1, 1 },
                { 33, 4, 1, 1, 1 },
                { 34, 4, 2, 1, 1 },
                { 35, 4, 3, 2, 1 },
                { 40, 5, 0, 1, 2 },
                { 42, 5, 2, 1, 1 }
            };
        }

        private void FillKeyCombo(ComboBox combo)
        {
            combo.BeginUpdate();
            combo.Items.Clear();
            foreach (KeyValuePair<int, string> kv in KeyCatalog.All())
            {
                combo.Items.Add(new ComboItem(kv.Key, kv.Value));
            }
            combo.EndUpdate();
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private void SelectCell(Button b)
        {
            _selected = (int)b.Tag;
            int idx = _model.Bytes[_selected, _layer];
            SelectComboValue(_keyCombo, idx);
            RefreshGrid();
        }

        private void ApplySelectedKey()
        {
            if (_selected < 0 || _keyCombo.SelectedItem == null) return;
            ComboItem item = (ComboItem)_keyCombo.SelectedItem;
            _model.Bytes[_selected, _layer] = (byte)item.Value;
            foreach (KeyValuePair<int, int> dup in ProtocolConstants.DuplicateSlots)
            {
                if (dup.Value == _selected) _model.Bytes[dup.Key, _layer] = (byte)item.Value;
            }
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            foreach (KeyValuePair<int, Button> pair in _buttons)
            {
                int slot = pair.Key;
                int idx = _model.Bytes[slot, _layer];
                Button b = pair.Value;
                b.Text = KeyCatalog.Label(idx);
                b.BackColor = slot == _selected ? Accent : Surface;
                b.ForeColor = slot == _selected ? Color.White : Ink;
            }
        }

        private string LayoutPath
        {
            get { return Path.Combine(DeviceBridge.BaseDir, "data", "keyindexmacro.json"); }
        }

        private void FillStepList(ListView list, List<MacroStep> steps)
        {
            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < steps.Count; i++)
            {
                ListViewItem item = new ListViewItem((i + 1).ToString("00"));
                item.SubItems.Add(steps[i].Caption);
                if (HasDelayColumn(list)) item.SubItems.Add(steps[i].DelayText);
                item.ForeColor = steps[i].Mode == MacroStep.ModeTap ? Ink : (steps[i].Mode == MacroStep.ModeDown ? Accent : Muted);
                list.Items.Add(item);
            }
            list.EndUpdate();
        }

        private static bool HasDelayColumn(ListView list)
        {
            return list.Columns.Count >= 3;
        }

        private string StepSummary(List<MacroStep> steps, int capacity, bool hasDelay)
        {
            int used = MacroStep.UsedEvents(steps);
            int taps = 0;
            foreach (MacroStep s in steps) if (s.Mode == MacroStep.ModeTap) taps += s.Repeat;
            string text = steps.Count + " 个动作 · " + taps + " 次点按\n已用 " + used + " / " + capacity + " 步";
            if (hasDelay) text += "\n等待合计 " + (MacroStep.TotalTenths(steps) / 10.0).ToString("0.#") + " 秒";
            if (used >= capacity) text += "\n已经放满，再加动作要先删。";
            return text;
        }

        private void RefreshCustom()
        {
            List<MacroStep> steps = MacroStep.FromEvents(_customMacros.Macros[_customIndex], true);
            FillStepList(_customList, steps);
            int used = MacroStep.UsedEvents(steps);
            int cap = ProtocolConstants.CustomMacroLength / 2;
            if (_customCountLabel != null)
            {
                _customCountLabel.Text = "已用 " + used + " / " + cap + " 步";
                _customCountLabel.ForeColor = used >= cap ? Accent : Muted;
            }
            if (_customSummary != null)
            {
                _customSummary.Text = "CST Mac " + (_customIndex + 1) + "\n" + StepSummary(steps, cap, true);
            }
        }

        private void RefreshQuick()
        {
            List<MacroStep> steps = MacroStep.FromQuick(_qmacro.Macros[_quickIndex]);
            FillStepList(_quickList, steps);
            int used = MacroStep.UsedEvents(steps);
            int cap = ProtocolConstants.QuickMacroLength;
            if (_quickCountLabel != null)
            {
                _quickCountLabel.Text = "已用 " + used + " / " + cap + " 步";
                _quickCountLabel.ForeColor = used >= cap ? Accent : Muted;
            }
            if (_quickSummary != null)
            {
                _quickSummary.Text = "KEY MAC " + (_quickIndex + 1) + "\n" + StepSummary(steps, cap, false);
            }
        }

        private void EditCustomMacro()
        {
            List<MacroStep> steps = MacroStep.FromEvents(_customMacros.Macros[_customIndex], true);
            using (MacroEditorDialog dlg = new MacroEditorDialog("CST Mac " + (_customIndex + 1), "自定义宏", steps, true, ProtocolConstants.CustomMacroLength / 2, LayoutPath))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _customMacros.Macros[_customIndex] = MacroStep.ToEvents(dlg.Steps);
            }
            RefreshCustom();
            Log("已编辑 CST Mac " + (_customIndex + 1) + "：" + _customMacros.Macros[_customIndex].Count + " 步（尚未刷入，需「刷写 Flash」生效）");
        }

        private void EditQuickMacro()
        {
            List<MacroStep> steps = MacroStep.FromQuick(_qmacro.Macros[_quickIndex]);
            using (MacroEditorDialog dlg = new MacroEditorDialog("KEY MAC " + (_quickIndex + 1), "快速宏", steps, false, ProtocolConstants.QuickMacroLength, LayoutPath))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _qmacro.Macros[_quickIndex] = MacroStep.ToQuick(dlg.Steps);
            }
            _qmacro.SyncBytes();
            RefreshQuick();
            Log("已编辑 KEY MAC " + (_quickIndex + 1) + "：" + _qmacro.Macros[_quickIndex].Count + " 步（尚未写入，需「写回快速宏」生效）");
        }

        private void ReadKeymap()
        {
            BridgeResult r = DeviceBridge.ReadKeymap();
            Log("读取键位: " + (r.Ok ? "成功" : "失败") + " " + r.Message);
            if (r.Bytes != null)
            {
                _model = KeymapModel.FromReadBack(r.Bytes);
                RefreshGrid();
                _statusLabel.Text = "已读取";
            }
        }

        private void ReadMacro()
        {
            BridgeResult r = DeviceBridge.ReadMacro();
            Log("读取自定义宏: " + (r.Ok ? "成功 " + r.Bytes.Length + " 字节" : "失败"));
            if (r.Bytes != null)
            {
                _customMacros = CustomMacroModel.FromBytes(r.Bytes);
                RefreshCustom();
            }
        }

        private void ReadDual()
        {
            BridgeResult r = DeviceBridge.ReadDualaction();
            Log("读取双动: " + (r.Ok ? "成功 " + r.Bytes.Length + " 字节" : "失败"));
            if (r.Bytes != null) _dual = r.Bytes;
        }

        private void ReadQuickMacro()
        {
            BridgeResult r = DeviceBridge.ReadQuickMacro();
            Log("读取快速宏: " + (r.Ok ? "成功 " + r.Bytes.Length + " 字节" : "失败"));
            if (r.Bytes != null)
            {
                _qmacro = QuickMacroModel.FromReadBack(r.Bytes);
                RefreshQuick();
            }
        }

        private void SaveQuickMacro()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "快速宏 JSON|*.json";
                dlg.FileName = "quick_macro.json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _qmacro.SaveJson(dlg.FileName);
                    Log("已保存快速宏 " + dlg.FileName);
                }
            }
        }

        private void LoadQuickMacro()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "快速宏 JSON|*.json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _qmacro = QuickMacroModel.LoadJson(dlg.FileName);
                    RefreshQuick();
                    Log("已打开快速宏 " + dlg.FileName);
                }
            }
        }

        private void WriteQuickMacro()
        {
            if (MessageBox.Show("将把当前 12 个快速宏写入键盘 EEPROM，继续？", "确认写回快速宏", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            _qmacro.SyncBytes();
            string written = _qmacro.HexData;
            BridgeResult r = DeviceBridge.WriteQuickMacro(written);
            Log("写回快速宏: " + (r.Ok ? "成功" : "失败") + " " + r.Message + " " + r.Stdout.Trim());
            if (!r.Ok) return;

            BridgeResult back = DeviceBridge.ReadQuickMacro();
            if (back.Ok && back.Bytes != null)
            {
                string readback = Hex.ToHex(back.Bytes);
                bool same = readback == written;
                Log("回读比对: " + (same ? "与写入一致" : "不一致！请检查"));
                _statusLabel.Text = same ? "快速宏写回并核对一致" : "快速宏回读不一致";
                _qmacro = QuickMacroModel.FromReadBack(back.Bytes);
                RefreshQuick();
            }
            else
            {
                Log("回读失败: " + back.Message);
            }
        }

        private void SaveJson()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "JSON|*.json";
                dlg.FileName = "keymap.json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _model.SaveJson(dlg.FileName);
                    Log("已保存 " + dlg.FileName);
                }
            }
        }

        private void LoadJson()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "JSON|*.json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _model = KeymapModel.LoadJson(dlg.FileName);
                    RefreshGrid();
                    Log("已打开 " + dlg.FileName);
                }
            }
        }

        private string BuildHex()
        {
            string path = Path.Combine(DeviceBridge.BaseDir, "logs", "keymap_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".hex");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var segments = new List<KeyValuePair<int, byte[]>>();
            segments.Add(new KeyValuePair<int, byte[]>(ProtocolConstants.KeymapAddress, _model.ToFlashBytes()));
            if (_dual != null && _dual.Length > 0) segments.Add(new KeyValuePair<int, byte[]>(ProtocolConstants.DualactionAddress, _dual));
            segments.Add(new KeyValuePair<int, byte[]>(ProtocolConstants.CustomMacroAddress, _customMacros.ToBytes()));
            IntelHex.WriteSegments(path, segments.ToArray());
            return path;
        }

        private void ExportHex()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Intel HEX|*.hex";
                dlg.FileName = "keymap.hex";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string tmp = BuildHex();
                    File.Copy(tmp, dlg.FileName, true);
                    Log("已导出 " + dlg.FileName);
                }
            }
        }

        private void FlashToDevice()
        {
            if (MessageBox.Show("将把当前键位、双动和自定义宏写入键盘 Flash，过程中不要拔线。继续？", "确认刷写", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            string hex = BuildHex();
            Log("进入 Bootloader...");
            BridgeResult bl = DeviceBridge.EnterBootloader();
            Log("Bootloader: " + bl.Stdout.Trim() + " " + bl.Stderr.Trim());
            System.Threading.Thread.Sleep(1500);
            BridgeResult flash = DeviceBridge.FlashHex(hex);
            Log("刷写: " + flash.Stdout.Trim() + " " + flash.Stderr.Trim());
            System.Threading.Thread.Sleep(500);
            BridgeResult app = DeviceBridge.ExitApp();
            Log("返回固件: " + app.Stdout.Trim());
            System.Threading.Thread.Sleep(1500);

            BridgeResult back = DeviceBridge.ReadMacro();
            if (back.Ok && back.Bytes != null)
            {
                byte[] expect = _customMacros.ToBytes();
                bool same = back.Bytes.Length == expect.Length;
                for (int i = 0; same && i < expect.Length; i++) if (back.Bytes[i] != expect[i]) same = false;
                Log("刷写后回读自定义宏: " + (same ? "与写入一致" : "不一致！"));
                _statusLabel.Text = same ? "刷写完成，回读一致" : "刷写完成，回读不一致";
            }
            else
            {
                _statusLabel.Text = "刷写完成（回读失败）";
            }
        }

        private void SelectComboValue(ComboBox combo, int value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                ComboItem item = (ComboItem)combo.Items[i];
                if (item.Value == value) { combo.SelectedIndex = i; return; }
            }
        }

        private void Log(string text)
        {
            if (_log != null) _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + text + Environment.NewLine);
        }

        private class ComboItem
        {
            public int Value;
            public string Text;
            public ComboItem(int v, string t) { Value = v; Text = t; }
            public override string ToString() { return Text; }
        }
    }
}