using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Ps2KeymapTool
{
    public class MainForm : Form
    {
        public const string Version = "1.6.2";

        // 键值 → 宏槽位：CST Mac1..12 = 189..200，Macro1..12（快速宏）= 201..212，Dual Act1..24 = 214..237
        private const int CustomMacroFirst = ProtocolConstants.CustomMacroKeyFirst;
        private const int QuickMacroFirst = ProtocolConstants.QuickMacroKeyFirst;
        private const int DualActionFirst = ProtocolConstants.DualActionKeyFirst;

        private KeymapModel _model = new KeymapModel();
        private QuickMacroModel _qmacro = new QuickMacroModel();
        private CustomMacroModel _customMacros = new CustomMacroModel();
        private DualActionModel _dualModel = new DualActionModel();
        private OptionsModel _options;
        private int _layer;
        private int _selected = -1;
        private int _customIndex;
        private int _quickIndex;
        private int _dualIndex;
        private int _lastClickSlot = -1;
        private DateTime _lastClickTime = DateTime.MinValue;
        private bool _keymapLoaded;
        private bool _dualLoaded;
        private bool _customLoaded;
        private bool _quickLoaded;

        private Label _versionLabel;
        private Label _statusLabel;
        private ComboBox _layerCombo;
        private ComboBox _keyCombo;
        private Dictionary<int, Button> _buttons = new Dictionary<int, Button>();
        private TextBox _log;
        private Panel _keyPanel;
        private Panel _customPanel;
        private Panel _quickPanel;
        private Panel _dualPanel;
        private Panel _optionsPanel;
        private Button[] _tabButtons;

        private ListView _customLib;     // 宏库：12 个宏各一行，动作数 / 占用 / 挂在键 / 内容摘要
        private ListView _customList;
        private Label _customCountLabel;
        private Label _customSummary;

        private ListView _quickLib;
        private ListView _quickList;
        private Label _quickCountLabel;
        private Label _quickSummary;

        private ListView _dualList;
        private ComboBox _dualCompoundCombo;
        private ComboBox _dualAloneCombo;
        private Label _dualSummary;
        private Label _dualUsage;

        private List<OptionField> _optionFields;
        private List<KeyValuePair<OptionField, Control>> _optionControls = new List<KeyValuePair<OptionField, Control>>();
        private Label _optionVersionLabel;
        private TextBox[] _colorEdits;
        private Panel[] _optionSwatches;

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
            _dualPanel = CreateContentPanel();
            _optionsPanel = CreateContentPanel();
            Controls.Add(_keyPanel);
            Controls.Add(_customPanel);
            Controls.Add(_quickPanel);
            Controls.Add(_dualPanel);
            Controls.Add(_optionsPanel);

            BuildKeyTab(_keyPanel);
            BuildCustomTab(_customPanel);
            BuildQuickTab(_quickPanel);
            BuildDualTab(_dualPanel);
            BuildOptionsTab(_optionsPanel);

            // 日志条固定在主界面底部，所有页签下都实时可见（取代原来的「日志」页签）。
            // 先建好，最后加进 Controls（索引最高 = 最先布局，从窗口底边留出位置）。
            Panel logStrip = new Panel();
            logStrip.Dock = DockStyle.Bottom;
            logStrip.Height = 132;
            logStrip.BackColor = Surface;
            logStrip.Padding = new Padding(10, 8, 10, 10);
            logStrip.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Line))
                    e.Graphics.DrawLine(pen, 0, 0, logStrip.ClientSize.Width, 0);
            };

            _log = new TextBox();
            _log.Dock = DockStyle.Fill;
            _log.Multiline = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.ReadOnly = true;
            _log.BorderStyle = BorderStyle.None;
            _log.BackColor = Surface;
            _log.ForeColor = Ink2;
            _log.Font = new Font("Consolas", 9.5F);
            _log.Text = "日志：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine;
            logStrip.Controls.Add(_log);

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

            string[] tabNames = { "键位", "自定义宏", "快速宏", "选项", "双动键" };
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

            AddToolButton(flow, "读取全部", delegate { ReadAll(); }, true);
            AddToolButton(flow, "保存键位", delegate { SaveJson(); });
            AddToolButton(flow, "打开键位", delegate { LoadJson(); });
            AddToolButton(flow, "导出 Flash HEX", delegate { ExportHex(); });
            AddToolButton(flow, "刷写 Flash", delegate { FlashToDevice(); }, true);

            Controls.SetChildIndex(top, Controls.Count - 1);
            Controls.SetChildIndex(tabBar, Controls.Count - 2);
            Controls.Add(logStrip);

            FillKeyCombo(_keyCombo);
            RefreshGrid();
            RefreshCustom();
            RefreshQuick();
            RefreshDual();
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
                b.Click += delegate(object s, EventArgs e) { OnKeyClick((Button)s); };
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

            Label note = MakeLabel("点选键帽后右侧选键值，长键重复槽位自动同步。\n双击键帽：宏键直接打开它挂的那个宏编辑器；双动键跳到「双动键」页选中它。");
            note.Location = new Point(20, 164);
            note.Width = 360;
            note.Height = 70;
            note.AutoSize = false;
            note.ForeColor = Muted;
            side.Controls.Add(note);
        }

        private void BuildCustomTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 700);
            Panel left = panels[0];
            Panel right = panels[1];

            // 左：宏库。12 个宏各占一行，记录动作数、占用步数、挂在哪些键、完整内容；
            // 取代原来的「宏编号」下拉框。
            _customLib = MakeLibraryList();
            _customLib.Dock = DockStyle.Fill;
            _customLib.SelectedIndexChanged += delegate { LoadCustomSelection(); };
            _customLib.DoubleClick += delegate { EditCustomMacro(); };
            HookLibraryTip(_customLib);
            left.Controls.Add(_customLib);

            Panel libHead = new Panel();
            libHead.Dock = DockStyle.Top;
            libHead.Height = 36;
            libHead.BackColor = Surface;
            left.Controls.Add(libHead);

            Label libLabel = MakeLabel("自定义宏库 · CST Mac 1-12");
            libLabel.Location = new Point(16, 10);
            libHead.Controls.Add(libLabel);

            Label libNote = MakeLabel("双击一行直接编辑");
            libNote.ForeColor = Muted;
            libNote.Location = new Point(260, 10);
            libHead.Controls.Add(libNote);

            // 右：选中宏的动作明细（添加顺序：先 Fill 再上下条，保证 Fill 拿到中间剩余空间）
            Panel detail = new Panel();
            detail.Dock = DockStyle.Fill;
            detail.BackColor = Surface;
            detail.Padding = new Padding(16);
            right.Controls.Add(detail);

            _customList = MakeList(true);
            _customList.Dock = DockStyle.Fill;
            detail.Controls.Add(_customList);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 158;
            bottom.BackColor = Surface;
            detail.Controls.Add(bottom);

            _customCountLabel = MakeLabel("");
            _customCountLabel.AutoSize = false;
            _customCountLabel.ForeColor = Muted;
            _customCountLabel.TextAlign = ContentAlignment.MiddleLeft;
            _customCountLabel.Dock = DockStyle.Top;
            _customCountLabel.Height = 28;
            detail.Controls.Add(_customCountLabel);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(4, 6);
            actions.Size = new Size(520, 44);
            actions.WrapContents = true;
            bottom.Controls.Add(actions);

            Button edit = MakeButton("打开编辑器", delegate { EditCustomMacro(); }, true);
            edit.MinimumSize = new Size(120, 36);
            actions.Controls.Add(edit);

            _customSummary = MakeLabel("");
            _customSummary.AutoSize = false;
            _customSummary.ForeColor = Ink2;
            _customSummary.Location = new Point(4, 56);
            _customSummary.Size = new Size(520, 52);
            bottom.Controls.Add(_customSummary);

            Label note = MakeLabel("双击宏库一行直接打开编辑器。编辑完用上方工具条的「刷写 Flash」写进键盘（会连键位、双动一起写），或先「导出 Flash HEX」留个文件。");
            note.Location = new Point(4, 112);
            note.Size = new Size(520, 40);
            note.ForeColor = Muted;
            note.AutoSize = false;
            note.TextAlign = ContentAlignment.TopLeft;
            bottom.Controls.Add(note);
        }

        private void BuildQuickTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 700);
            Panel left = panels[0];
            Panel right = panels[1];

            // 左：快速宏库（EEPROM，12 个），同样取代下拉框。
            _quickLib = MakeLibraryList();
            _quickLib.Dock = DockStyle.Fill;
            _quickLib.SelectedIndexChanged += delegate { LoadQuickSelection(); };
            _quickLib.DoubleClick += delegate { EditQuickMacro(); };
            HookLibraryTip(_quickLib);
            left.Controls.Add(_quickLib);

            Panel libHead = new Panel();
            libHead.Dock = DockStyle.Top;
            libHead.Height = 36;
            libHead.BackColor = Surface;
            left.Controls.Add(libHead);

            Label libLabel = MakeLabel("快速宏库 · KEY MAC 1-12");
            libLabel.Location = new Point(16, 10);
            libHead.Controls.Add(libLabel);

            Label libNote = MakeLabel("双击一行直接编辑");
            libNote.ForeColor = Muted;
            libNote.Location = new Point(260, 10);
            libHead.Controls.Add(libNote);

            // 右：选中宏的动作明细
            Panel detail = new Panel();
            detail.Dock = DockStyle.Fill;
            detail.BackColor = Surface;
            detail.Padding = new Padding(16);
            right.Controls.Add(detail);

            _quickList = MakeList(false);
            _quickList.Dock = DockStyle.Fill;
            detail.Controls.Add(_quickList);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 158;
            bottom.BackColor = Surface;
            detail.Controls.Add(bottom);

            _quickCountLabel = MakeLabel("");
            _quickCountLabel.AutoSize = false;
            _quickCountLabel.ForeColor = Muted;
            _quickCountLabel.TextAlign = ContentAlignment.MiddleLeft;
            _quickCountLabel.Dock = DockStyle.Top;
            _quickCountLabel.Height = 28;
            detail.Controls.Add(_quickCountLabel);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(4, 6);
            actions.Size = new Size(520, 44);
            actions.WrapContents = true;
            bottom.Controls.Add(actions);

            Button edit = MakeButton("打开编辑器", delegate { EditQuickMacro(); }, true);
            edit.MinimumSize = new Size(120, 36);
            actions.Controls.Add(edit);
            actions.Controls.Add(MakeButton("写回快速宏", delegate { WriteQuickMacro(); }, true));
            actions.Controls.Add(MakeButton("保存 JSON", delegate { SaveQuickMacro(); }));
            actions.Controls.Add(MakeButton("打开 JSON", delegate { LoadQuickMacro(); }));

            _quickSummary = MakeLabel("");
            _quickSummary.AutoSize = false;
            _quickSummary.ForeColor = Ink2;
            _quickSummary.Location = new Point(4, 56);
            _quickSummary.Size = new Size(520, 52);
            bottom.Controls.Add(_quickSummary);

            Label note = MakeLabel("快速宏存在 EEPROM，改完点「写回快速宏」直接生效，不用刷 Flash；也可以回「键位」页双击这个键直接进来改。");
            note.Location = new Point(4, 112);
            note.Size = new Size(520, 40);
            note.ForeColor = Muted;
            note.AutoSize = false;
            note.TextAlign = ContentAlignment.TopLeft;
            bottom.Controls.Add(note);
        }

        private void BuildDualTab(Panel page)
        {
            Panel[] panels = NewSplit(page, 560);
            Panel left = panels[0];
            Panel right = panels[1];

            Panel listHead = new Panel();
            listHead.Dock = DockStyle.Top;
            listHead.Height = 42;
            listHead.BackColor = Surface;
            left.Controls.Add(listHead);

            Label headLabel = MakeLabel("Dual Act 1-24（24 项）");
            headLabel.Location = new Point(16, 12);
            listHead.Controls.Add(headLabel);

            Label headNote = MakeLabel("在「键位」页把某个键设成 Dual ActN 才会生效");
            headNote.ForeColor = Muted;
            headNote.Location = new Point(196, 12);
            listHead.Controls.Add(headNote);

            _dualList = new ListView();
            _dualList.View = View.Details;
            _dualList.FullRowSelect = true;
            _dualList.GridLines = false;
            _dualList.BorderStyle = BorderStyle.None;
            _dualList.BackColor = Surface;
            _dualList.ForeColor = Ink;
            _dualList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _dualList.HideSelection = false;
            _dualList.SmallImageList = new ImageList();
            _dualList.SmallImageList.ImageSize = new Size(1, 26);
            _dualList.Columns.Add("序号", 62);
            _dualList.Columns.Add("组合键", 130);
            _dualList.Columns.Add("单按", 150);
            _dualList.Columns.Add("被使用的键", 200);
            _dualList.Location = new Point(0, 42);
            _dualList.Size = new Size(left.ClientSize.Width, left.ClientSize.Height - 42);
            _dualList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _dualList.SelectedIndexChanged += delegate { LoadDualSelection(); };
            left.Controls.Add(_dualList);

            Panel editor = new Panel();
            editor.Dock = DockStyle.Fill;
            editor.BackColor = Surface;
            editor.Padding = new Padding(20);
            right.Controls.Add(editor);

            Label title = MakeLabel("双动键设置");
            title.Font = new Font(Font.FontFamily, 11F, FontStyle.Bold);
            title.Location = new Point(20, 20);
            editor.Controls.Add(title);

            Label compoundLabel = MakeLabel("组合键（按住时配其它键）");
            compoundLabel.Location = new Point(20, 68);
            editor.Controls.Add(compoundLabel);

            _dualCompoundCombo = MakeBorderedCombo(20, 92, 320, editor);

            Label aloneLabel = MakeLabel("单按键（单独按下时）");
            aloneLabel.Location = new Point(20, 136);
            editor.Controls.Add(aloneLabel);

            _dualAloneCombo = MakeBorderedCombo(20, 160, 320, editor);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(16, 204);
            actions.Size = new Size(420, 80);
            actions.WrapContents = true;
            editor.Controls.Add(actions);
            actions.Controls.Add(MakeButton("应用到这一项", delegate { ApplyDualSelection(); }, true));
            actions.Controls.Add(MakeButton("清空这一项", delegate { ClearDualSelection(); }));

            _dualSummary = MakeLabel("");
            _dualSummary.AutoSize = false;
            _dualSummary.ForeColor = Ink2;
            _dualSummary.Location = new Point(20, 292);
            _dualSummary.Size = new Size(360, 60);
            editor.Controls.Add(_dualSummary);

            _dualUsage = MakeLabel("");
            _dualUsage.AutoSize = false;
            _dualUsage.ForeColor = Muted;
            _dualUsage.Location = new Point(20, 356);
            _dualUsage.Size = new Size(360, 40);
            editor.Controls.Add(_dualUsage);

            Label note = MakeLabel("按住时若 0.5 秒内没配其它键，就按「单按」出字；配了就按「组合键」出字。改完要先「刷写 Flash」才写进键盘（双动和键位、自定义宏一起写）。");
            note.Location = new Point(20, 404);
            note.Size = new Size(360, 90);
            note.ForeColor = Muted;
            note.AutoSize = false;
            note.TextAlign = ContentAlignment.TopLeft;
            editor.Controls.Add(note);

            FillDualCombos();
        }

        private void FillDualCombos()
        {
            _dualCompoundCombo.BeginUpdate();
            _dualCompoundCombo.Items.Clear();
            _dualCompoundCombo.Items.Add(new ComboItem(0xFF, "未设置"));
            foreach (int v in DualActionModel.CompoundValues) _dualCompoundCombo.Items.Add(new ComboItem(v, DualActionModel.CompoundName(v)));
            _dualCompoundCombo.EndUpdate();
            _dualCompoundCombo.SelectedIndex = 0;

            _dualAloneCombo.BeginUpdate();
            _dualAloneCombo.Items.Clear();
            _dualAloneCombo.Items.Add(new ComboItem(0xFF, "未设置"));
            foreach (KeyValuePair<int, string> kv in KeyCatalog.All())
            {
                if (kv.Key < 1 || kv.Key > 212) continue;
                _dualAloneCombo.Items.Add(new ComboItem(kv.Key, kv.Value));
            }
            _dualAloneCombo.EndUpdate();
            _dualAloneCombo.SelectedIndex = 0;
        }

        private void BuildOptionsTab(Panel page)
        {
            Panel head = new Panel();
            head.Dock = DockStyle.Top;
            head.Height = 76;
            head.BackColor = Surface;
            page.Controls.Add(head);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(8, 10);
            actions.Size = new Size(900, 44);
            actions.WrapContents = false;
            head.Controls.Add(actions);
            actions.Controls.Add(MakeButton("写入修改项", delegate { WriteOptions(); }, true));

            _optionVersionLabel = MakeLabel("未读取");
            _optionVersionLabel.ForeColor = Muted;
            _optionVersionLabel.Location = new Point(16, 50);
            head.Controls.Add(_optionVersionLabel);

            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.BackColor = Surface;
            scroll.Padding = new Padding(6);
            page.Controls.Add(scroll);
            page.Controls.SetChildIndex(scroll, 0);

            // 颜色区：靠 -led color / -led keycolor 写（每个颜色必须一次写 3 字节）
            _optionSwatches = new Panel[4];
            _colorEdits = new TextBox[4];
            string[] colorNames = { "颜色 1", "颜色 2", "颜色 3", "按键色" };
            int y = 8;
            Label colorHead = MakeLabel("颜色（HEX，如 FFFFFF）");
            colorHead.ForeColor = Ink2;
            colorHead.Location = new Point(8, y);
            scroll.Controls.Add(colorHead);
            y += 26;
            for (int i = 0; i < 4; i++)
            {
                Panel row = new Panel();
                row.Location = new Point(8, y);
                row.Size = new Size(860, 30);
                scroll.Controls.Add(row);

                Label name = MakeLabel(colorNames[i]);
                name.AutoSize = false;
                name.Location = new Point(0, 5);
                name.Size = new Size(120, 20);
                row.Controls.Add(name);

                TextBox box = new TextBox();
                box.BorderStyle = BorderStyle.FixedSingle;
                box.BackColor = Surface;
                box.ForeColor = Ink;
                box.Font = new Font("Consolas", 9.5F);
                box.Location = new Point(124, 3);
                box.Width = 90;
                box.MaxLength = 7;
                row.Controls.Add(box);
                _colorEdits[i] = box;

                Panel sw = new Panel();
                sw.Size = new Size(18, 18);
                sw.Location = new Point(226, 4);
                sw.BackColor = Surface2;
                row.Controls.Add(sw);
                _optionSwatches[i] = sw;

                y += 32;
            }
            Button writeColor = MakeButton("写入颜色", delegate { WriteColors(); });
            writeColor.Location = new Point(124, y + 2);
            scroll.Controls.Add(writeColor);
            y += 44;

            _optionFields = OptionsModel.WritableFields();
            foreach (OptionField field in _optionFields)
            {
                Panel row = new Panel();
                row.Location = new Point(8, y);
                row.Size = new Size(860, 32);
                row.Tag = field;
                scroll.Controls.Add(row);

                Label name = MakeLabel(field.Name);
                name.AutoSize = false;
                name.Location = new Point(0, 6);
                name.Size = new Size(120, 20);
                row.Controls.Add(name);

                Control input;
                if (field.IsChoice)
                {
                    ComboBox combo = MakeBorderedCombo(124, 2, 190, row);
                    for (int i = 0; i < field.ChoiceNames.Length; i++) combo.Items.Add(field.ChoiceNames[i]);
                    combo.SelectedIndex = 0;
                    input = combo;
                }
                else
                {
                    NumericUpDown num = new NumericUpDown();
                    num.Minimum = field.Min;
                    num.Maximum = field.Max;
                    num.BorderStyle = BorderStyle.FixedSingle;
                    num.BackColor = Surface;
                    num.ForeColor = Ink;
                    num.Location = new Point(124, 2);
                    num.Width = 80;
                    input = num;
                }
                if (input is NumericUpDown) row.Controls.Add(input);

                Label note = MakeLabel(field.Note);
                note.AutoSize = false;
                note.ForeColor = Muted;
                note.Location = new Point(330, 6);
                note.Size = new Size(500, 20);
                row.Controls.Add(note);

                _optionControls.Add(new KeyValuePair<OptionField, Control>(field, input));
                y += 34;
            }

            Label tail = MakeLabel("提示：选项写入后立即生效并保存进 EEPROM；颜色是一次写 3 字节，所以单独一个「写入颜色」按钮。");
            tail.ForeColor = Muted;
            tail.AutoSize = false;
            tail.Location = new Point(8, y + 8);
            tail.Size = new Size(820, 40);
            scroll.Controls.Add(tail);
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
            list.Columns.Add("动作", hasDelay ? 260 : 360);
            if (hasDelay) list.Columns.Add("做完等", 96);
            return list;
        }

        /// <summary>宏库列表：每个宏一行，宏名 / 动作数 / 占用 / 挂在键 / 完整内容（列宽随内容自动撑开）。</summary>
        private ListView MakeLibraryList()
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
            list.Columns.Add("宏", 84);
            list.Columns.Add("动作", 48);
            list.Columns.Add("已用", 66);
            list.Columns.Add("挂在键", 132);
            list.Columns.Add("内容", 640);
            return list;
        }

        private ToolTip _libTip = new ToolTip();

        /// <summary>宏库「内容」太长放不下时，悬停浮提示显示全文。</summary>
        private void HookLibraryTip(ListView lib)
        {
            lib.MouseMove += delegate(object s, MouseEventArgs e)
            {
                ListViewHitTestInfo hit = lib.HitTest(e.Location);
                string text = "";
                if (hit.Item != null && hit.Item.SubItems.Count >= 5) text = hit.Item.SubItems[4].Text;
                if (text.Length > 500) text = text.Substring(0, 500) + "…";
                if (_libTip.GetToolTip(lib) != text) _libTip.SetToolTip(lib, text);
            };
            lib.MouseLeave += delegate { _libTip.SetToolTip(lib, null); };
        }

        /// <summary>把「内容」列撑到 12 行里最长的那条（240 到 1200 之间），放不下的靠横向滚动 + 悬停提示。</summary>
        private void SizeContentColumn(ListView lib)
        {
            if (lib.Columns.Count < 5 || lib.Items.Count == 0) return;
            using (Graphics g = lib.CreateGraphics())
            {
                int max = 0;
                foreach (ListViewItem it in lib.Items)
                {
                    if (it.SubItems.Count >= 5)
                        max = Math.Max(max, (int)g.MeasureString(it.SubItems[4].Text, lib.Font).Width);
                }
                lib.Columns[4].Width = Math.Max(240, Math.Min(1200, max + 24));
            }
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

        /// <summary>带 1px 描边的下拉框（WinForms 原生 ComboBox 画不出描边，套一层面板）。</summary>
        private ComboBox MakeBorderedCombo(int x, int y, int width, Panel parent)
        {
            Panel box = new Panel();
            box.Location = new Point(x, y);
            box.Size = new Size(width, 26);
            box.BackColor = Line;
            box.Padding = new Padding(1);
            parent.Controls.Add(box);

            ComboBox combo = new ComboBox();
            combo.FlatStyle = FlatStyle.Flat;
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.BackColor = Surface;
            combo.ForeColor = Ink;
            combo.Dock = DockStyle.Top;
            box.Controls.Add(combo);
            return combo;
        }

        private Button MakeKeyButton()
        {
            Button b = new KeyButton();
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
            Panel[] panels = { _keyPanel, _customPanel, _quickPanel, _optionsPanel, _dualPanel };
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
            if (index == 1 && !_customLoaded) ReadMacro();
            if (index == 2 && !_quickLoaded) ReadQuickMacro();
            if (index == 3 && _options == null) ReadOptions();
            if (index == 4 && !_dualLoaded) ReadDual();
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

        /// <summary>
        /// 键帽点击。WinForms 的 Button 收不到系统双击消息（即使开了 StandardDoubleClick 也不稳），
        /// 所以自己按「同一个槽位 + 双击时间内再点一次」判定双击，命中就直接进宏编辑器。
        /// </summary>
        private void OnKeyClick(Button b)
        {
            int slot = (int)b.Tag;
            bool dbl = slot == _lastClickSlot && (DateTime.Now - _lastClickTime).TotalMilliseconds <= SystemInformation.DoubleClickTime;
            _lastClickTime = DateTime.Now;
            _lastClickSlot = dbl ? -1 : slot;
            SelectCell(b);
            Trace("click slot=" + slot + " dbl=" + dbl);
            if (dbl) OpenKeyDirect(b);
        }

        /// <summary>
        /// 双击键帽：宏键直接打开它挂的那个宏编辑器（省掉切页 + 在列表里找编号），
        /// 双动键跳到「双动键」页并选中对应项，其它键只给提示。
        /// </summary>
        private void OpenKeyDirect(Button b)
        {
            int slot = (int)b.Tag;
            int idx = _model.Bytes[slot, _layer];
            string where = "层 " + (_layer + 1) + " 槽 " + slot;
            Log("双击键帽 " + where + "：" + KeyCatalog.Label(idx) + "（键值 " + idx + "）");
            Trace("OpenKeyDirect slot=" + slot + " idx=" + idx);
            if (idx >= CustomMacroFirst && idx < CustomMacroFirst + ProtocolConstants.CustomMacroCount)
            {
                OpenCustomMacroAt(idx - CustomMacroFirst, where);
                return;
            }
            if (idx >= QuickMacroFirst && idx < QuickMacroFirst + ProtocolConstants.QuickMacroCount)
            {
                OpenQuickMacroAt(idx - QuickMacroFirst, where);
                return;
            }
            if (idx >= DualActionFirst && idx < DualActionFirst + DualActionModel.Count)
            {
                SwitchTab(4);
                SelectDualRow(idx - DualActionFirst);
                _statusLabel.Text = "已跳到 Dual Act" + (idx - DualActionFirst + 1) + "，改完点「应用到这一项」再刷写 Flash";
                return;
            }
            _statusLabel.Text = "这个键现在是「" + KeyCatalog.Label(idx) + "」，没挂宏：先把右侧键值选成 CST Mac N 或 Macro N，再双击就能改宏。";
        }

        private void OpenCustomMacroAt(int index, string where)
        {
            if (!_customLoaded)
            {
                ReadMacro();
                if (!_customLoaded)
                {
                    _statusLabel.Text = "没读到板内自定义宏，先点工具条「读取全部」";
                    return;
                }
            }
            if (index < 0 || index >= _customMacros.Macros.Length) return;
            SwitchTab(1);
            SelectCustomRow(index);
            EditCustomMacroAt(index, where);
        }

        private void OpenQuickMacroAt(int index, string where)
        {
            if (!_quickLoaded)
            {
                ReadQuickMacro();
                if (!_quickLoaded)
                {
                    _statusLabel.Text = "没读到板内快速宏，先点工具条「读取全部」";
                    return;
                }
            }
            if (index < 0 || index >= _qmacro.Macros.Length) return;
            SwitchTab(2);
            SelectQuickRow(index);
            EditQuickMacroAt(index, where);
        }

        /// <summary>在宏库里选中第 index 个宏（0 起）。</summary>
        private void SelectCustomRow(int index)
        {
            if (_customLib == null || index < 0 || index >= _customLib.Items.Count) return;
            _customLib.Items[index].Selected = true;
            _customLib.EnsureVisible(index);
            LoadCustomSelection();
        }

        private void SelectQuickRow(int index)
        {
            if (_quickLib == null || index < 0 || index >= _quickLib.Items.Count) return;
            _quickLib.Items[index].Selected = true;
            _quickLib.EnsureVisible(index);
            LoadQuickSelection();
        }

        /// <summary>在双动列表里选中第 index 项（0 起）。</summary>
        private void SelectDualRow(int index)
        {
            if (_dualList == null || index < 0 || index >= _dualList.Items.Count) return;
            _dualList.Items[index].Selected = true;
            _dualList.EnsureVisible(index);
            LoadDualSelection();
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
            // 宏库的「挂在键」列跟着键位走；只重画列表，选中行保持不变
            if (_customLib != null) RefreshCustom();
            if (_quickLib != null) RefreshQuick();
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

        /// <summary>重画自定义宏库（12 行），并保持原来的选中行。</summary>
        private void RefreshCustom()
        {
            if (_customLib == null) return;
            int keep = _customLib.SelectedIndices.Count > 0 ? _customLib.SelectedIndices[0] : _customIndex;
            if (keep < 0 || keep >= ProtocolConstants.CustomMacroCount) keep = 0;
            _customLib.BeginUpdate();
            _customLib.Items.Clear();
            for (int i = 0; i < ProtocolConstants.CustomMacroCount; i++)
            {
                ListViewItem item = new ListViewItem("CST Mac " + (i + 1));
                if (_customLoaded)
                {
                    List<MacroStep> steps = MacroStep.FromEvents(_customMacros.Macros[i], true);
                    int used = MacroStep.UsedEvents(steps);
                    item.SubItems.Add(steps.Count.ToString());
                    item.SubItems.Add(used + "/" + (ProtocolConstants.CustomMacroLength / 2));
                    item.SubItems.Add(UsageText(MacroUsage(ProtocolConstants.CustomMacroKeyFirst + i)));
                    item.SubItems.Add(StepsDigest(steps));
                    item.ForeColor = used == 0 ? Muted : Ink;
                }
                else
                {
                    item.SubItems.Add("—");
                    item.SubItems.Add("未读取");
                    item.SubItems.Add(UsageText(MacroUsage(ProtocolConstants.CustomMacroKeyFirst + i)));
                    item.SubItems.Add("—");
                    item.ForeColor = Muted;
                }
                _customLib.Items.Add(item);
            }
            _customLib.EndUpdate();
            SizeContentColumn(_customLib);
            _customLib.Items[keep].Selected = true;
            _customLib.EnsureVisible(keep);
            LoadCustomSelection();
        }

        private void LoadCustomSelection()
        {
            if (_customLib == null || _customLib.SelectedIndices.Count == 0) return;
            _customIndex = _customLib.SelectedIndices[0];
            RefreshCustomDetail();
        }

        /// <summary>右侧动作明细：当前选中宏的逐行动作。</summary>
        private void RefreshCustomDetail()
        {
            if (_customList == null) return;
            List<MacroStep> steps = MacroStep.FromEvents(_customMacros.Macros[_customIndex], true);
            FillStepList(_customList, steps);
            int used = MacroStep.UsedEvents(steps);
            int cap = ProtocolConstants.CustomMacroLength / 2;
            if (_customCountLabel != null)
            {
                _customCountLabel.Text = "CST Mac " + (_customIndex + 1) + " · 已用 " + used + " / " + cap + " 步"
                    + (_customLoaded ? "" : " · 还没读取，点工具条「读取全部」");
                _customCountLabel.ForeColor = used >= cap ? Accent : Muted;
            }
            if (_customSummary != null)
            {
                _customSummary.Text = _customLoaded ? StepSummary(steps, cap, true) : "";
            }
        }

        /// <summary>重画快速宏库（12 行），并保持原来的选中行。</summary>
        private void RefreshQuick()
        {
            if (_quickLib == null) return;
            int keep = _quickLib.SelectedIndices.Count > 0 ? _quickLib.SelectedIndices[0] : _quickIndex;
            if (keep < 0 || keep >= ProtocolConstants.QuickMacroCount) keep = 0;
            _quickLib.BeginUpdate();
            _quickLib.Items.Clear();
            for (int i = 0; i < ProtocolConstants.QuickMacroCount; i++)
            {
                ListViewItem item = new ListViewItem("KEY MAC " + (i + 1));
                if (_quickLoaded)
                {
                    List<MacroStep> steps = MacroStep.FromQuick(_qmacro.Macros[i]);
                    int used = MacroStep.UsedEvents(steps);
                    item.SubItems.Add(steps.Count.ToString());
                    item.SubItems.Add(used + "/" + ProtocolConstants.QuickMacroLength);
                    item.SubItems.Add(UsageText(MacroUsage(ProtocolConstants.QuickMacroKeyFirst + i)));
                    item.SubItems.Add(StepsDigest(steps));
                    item.ForeColor = used == 0 ? Muted : Ink;
                }
                else
                {
                    item.SubItems.Add("—");
                    item.SubItems.Add("未读取");
                    item.SubItems.Add(UsageText(MacroUsage(ProtocolConstants.QuickMacroKeyFirst + i)));
                    item.SubItems.Add("—");
                    item.ForeColor = Muted;
                }
                _quickLib.Items.Add(item);
            }
            _quickLib.EndUpdate();
            SizeContentColumn(_quickLib);
            _quickLib.Items[keep].Selected = true;
            _quickLib.EnsureVisible(keep);
            LoadQuickSelection();
        }

        private void LoadQuickSelection()
        {
            if (_quickLib == null || _quickLib.SelectedIndices.Count == 0) return;
            _quickIndex = _quickLib.SelectedIndices[0];
            RefreshQuickDetail();
        }

        private void RefreshQuickDetail()
        {
            if (_quickList == null) return;
            List<MacroStep> steps = MacroStep.FromQuick(_qmacro.Macros[_quickIndex]);
            FillStepList(_quickList, steps);
            int used = MacroStep.UsedEvents(steps);
            int cap = ProtocolConstants.QuickMacroLength;
            if (_quickCountLabel != null)
            {
                _quickCountLabel.Text = "KEY MAC " + (_quickIndex + 1) + " · 已用 " + used + " / " + cap + " 步"
                    + (_quickLoaded ? "" : " · 还没读取，点工具条「读取全部」");
                _quickCountLabel.ForeColor = used >= cap ? Accent : Muted;
            }
            if (_quickSummary != null)
            {
                _quickSummary.Text = _quickLoaded ? StepSummary(steps, cap, false) : "";
            }
        }

        private void EditCustomMacro()
        {
            if (!_customLoaded)
            {
                _statusLabel.Text = "还没读到板内自定义宏，先点工具条「读取全部」";
                return;
            }
            EditCustomMacroAt(_customIndex, null);
        }

        private void EditCustomMacroAt(int index, string where)
        {
            if (index < 0 || index >= _customMacros.Macros.Length) return;
            _customIndex = index;
            List<MacroStep> steps = MacroStep.FromEvents(_customMacros.Macros[index], true);
            string title = "CST Mac " + (index + 1) + (where == null ? "" : " · " + where);
            using (MacroEditorDialog dlg = new MacroEditorDialog(title, "自定义宏", steps, true, ProtocolConstants.CustomMacroLength / 2, LayoutPath))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _customMacros.Macros[index] = MacroStep.ToEvents(dlg.Steps);
            }
            RefreshCustom();
            Log("已编辑 CST Mac " + (index + 1) + "：" + _customMacros.Macros[index].Count + " 步（尚未刷入，需「刷写 Flash」生效）");
            _statusLabel.Text = "已改 CST Mac " + (index + 1) + "，刷写 Flash 后生效";
        }

        private void EditQuickMacro()
        {
            if (!_quickLoaded)
            {
                _statusLabel.Text = "还没读到板内快速宏，先点工具条「读取全部」";
                return;
            }
            EditQuickMacroAt(_quickIndex, null);
        }

        private void EditQuickMacroAt(int index, string where)
        {
            if (index < 0 || index >= _qmacro.Macros.Length) return;
            _quickIndex = index;
            List<MacroStep> steps = MacroStep.FromQuick(_qmacro.Macros[index]);
            string title = "KEY MAC " + (index + 1) + (where == null ? "" : " · " + where);
            Trace("EditQuickMacroAt show " + title);
            using (MacroEditorDialog dlg = new MacroEditorDialog(title, "快速宏", steps, false, ProtocolConstants.QuickMacroLength, LayoutPath))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _qmacro.Macros[index] = MacroStep.ToQuick(dlg.Steps);
            }
            _qmacro.SyncBytes();
            RefreshQuick();
            Log("已编辑 KEY MAC " + (index + 1) + "：" + _qmacro.Macros[index].Count + " 步（尚未写入，需「写回快速宏」生效）");
            _statusLabel.Text = "已改 KEY MAC " + (index + 1) + "，写回快速宏后生效";
        }

        /// <summary>一键读取板内全部内容：键位、自定义宏、双动、快速宏、选项。</summary>
        private void ReadAll()
        {
            Cursor current = Cursor;
            Cursor = Cursors.WaitCursor;
            _statusLabel.Text = "正在读取全部…";
            List<string> failed = new List<string>();
            try
            {
                if (!ReadKeymap()) failed.Add("键位");
                if (!ReadMacro()) failed.Add("自定义宏");
                if (!ReadDual()) failed.Add("双动");
                if (!ReadQuickMacro()) failed.Add("快速宏");
                if (!ReadOptions()) failed.Add("选项");
            }
            catch (Exception ex)
            {
                // 万一哪一步抛了异常，也要把异常写进日志、把状态栏收尾，不能停在“正在读取”。
                failed.Add("（出现异常）");
                Log("读取全部时出现异常: " + ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                Cursor = current;
            }
            if (failed.Count == 0)
            {
                Log("读取全部完成：键位 / 自定义宏 / 双动 / 快速宏 / 选项");
                _statusLabel.Text = "已读取全部（键位 / 自定义宏 / 双动 / 快速宏 / 选项）";
            }
            else
            {
                _statusLabel.Text = "读取全部：" + string.Join("、", failed.ToArray()) + " 没读到（原因见日志），可点「读取全部」重试";
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 打开就自动读一遍，省得每次先点按钮。
            BridgeResult r = DeviceBridge.Ready();
            if (!r.Ok)
            {
                // 键盘没接时 gbmgr 回 {"success":0, "message":"Error opening ps2avrGB device: ..."}，同样算没检测到。
                Log("没检测到键盘（20A0:422D）" + (string.IsNullOrEmpty(r.Message) ? "" : "：" + r.Message) + "，接上后点「读取全部」");
                _statusLabel.Text = "未检测到键盘";
                return;
            }
            ReadAll();
        }

        /// <summary>读回完整数据才算成功；失败原因写进日志，返回 false。</summary>
        private bool ReadKeymap()
        {
            BridgeResult r = DeviceBridge.ReadKeymap();
            bool ok = r.Ok && r.Bytes != null && r.Bytes.Length >= ProtocolConstants.Keys * ProtocolConstants.Layers;
            Log("读取键位: " + (ok ? "成功" : "失败 " + FailureText(r)));
            if (!ok) return false;
            _model = KeymapModel.FromReadBack(r.Bytes);
            _keymapLoaded = true;
            RefreshGrid();
            _statusLabel.Text = "已读取";
            return true;
        }

        private bool ReadMacro()
        {
            BridgeResult r = DeviceBridge.ReadMacro();
            bool ok = r.Ok && r.Bytes != null && r.Bytes.Length >= ProtocolConstants.CustomMacroBytes;
            Log("读取自定义宏: " + (ok ? "成功 " + r.Bytes.Length + " 字节" : "失败 " + FailureText(r)));
            if (!ok) return false;
            _customMacros = CustomMacroModel.FromBytes(r.Bytes);
            _customLoaded = true;
            RefreshCustom();
            return true;
        }

        private bool ReadDual()
        {
            BridgeResult r = DeviceBridge.ReadDualaction();
            bool ok = r.Ok && r.Bytes != null && r.Bytes.Length >= ProtocolConstants.DualactionBytes;
            Log("读取双动: " + (ok ? "成功 " + r.Bytes.Length + " 字节" : "失败 " + FailureText(r)));
            if (!ok) return false;
            _dualModel = DualActionModel.FromBytes(r.Bytes);
            _dualLoaded = true;
            RefreshDual();
            return true;
        }

        /// <summary>读取失败的原因：优先用 gbmgr 的 message，没有就附一段原始输出方便排查。</summary>
        private static string FailureText(BridgeResult r)
        {
            if (!string.IsNullOrEmpty(r.Message)) return r.Message;
            string raw = (r.Stdout ?? "").Trim();
            if (raw.Length == 0) raw = (r.Stderr ?? "").Trim();
            if (raw.Length > 300) raw = raw.Substring(0, 300) + "…";
            return "gbmgr 没有返回数据" + (raw.Length > 0 ? "：" + raw : "");
        }

        private void RefreshDual()
        {
            if (_dualList == null) return;
            int keep = _dualList.SelectedIndices.Count > 0 ? _dualList.SelectedIndices[0] : -1;
            _dualList.BeginUpdate();
            _dualList.Items.Clear();
            for (int i = 0; i < DualActionModel.Count; i++)
            {
                DualActionEntry e = _dualModel.Entries[i];
                ListViewItem item = new ListViewItem("Act " + (i + 1));
                item.SubItems.Add(e.IsUnset ? "未设置" : DualActionModel.CompoundName(e.Compound));
                item.SubItems.Add(e.IsUnset ? "未设置" : DualActionModel.AloneName(e.Alone));
                string usage = DualUsage(i);
                item.SubItems.Add(usage);
                item.ForeColor = usage.Length > 0 ? Ink : (e.IsUnset ? Muted : Ink2);
                _dualList.Items.Add(item);
            }
            _dualList.EndUpdate();
            if (_dualList.Items.Count > 0)
                _dualList.Items[keep >= 0 ? keep : 0].Selected = true;
            LoadDualSelection();
        }

        /// <summary>哪些层、哪些键位槽用了这个键值（宏键 / 双动键通用）。</summary>
        private string MacroUsage(int keyIndex)
        {
            List<string> hits = new List<string>();
            for (int layer = 0; layer < KeymapModel.Layers; layer++)
            {
                for (int slot = 0; slot < ProtocolConstants.Keys; slot++)
                {
                    if (_model.Bytes[slot, layer] == keyIndex)
                        hits.Add("层" + (layer + 1) + "·槽" + slot);
                }
            }
            return hits.Count == 0 ? "" : string.Join(" ", hits.ToArray());
        }

        /// <summary>哪些键位槽引用了这一项双动键（键值 = 214 + 序号）。</summary>
        private string DualUsage(int index)
        {
            return MacroUsage(ProtocolConstants.DualActionKeyFirst + index);
        }

        /// <summary>宏库「挂在键」列：没挂就画个 —。</summary>
        private static string UsageText(string usage)
        {
            return usage.Length == 0 ? "—" : usage;
        }

        /// <summary>宏库「内容」列：把全部动作按顺序拼出来，不截断。</summary>
        private static string StepsDigest(List<MacroStep> steps)
        {
            if (steps.Count == 0) return "（空）";
            List<string> parts = new List<string>();
            for (int i = 0; i < steps.Count; i++) parts.Add(steps[i].Caption.Trim());
            return string.Join(" → ", parts.ToArray());
        }

        private void LoadDualSelection()
        {
            if (_dualList == null || _dualCompoundCombo == null) return;
            if (_dualList.SelectedIndices.Count == 0) return;
            _dualIndex = _dualList.SelectedIndices[0];
            DualActionEntry e = _dualModel.Entries[_dualIndex];
            SelectComboValue(_dualCompoundCombo, e.Compound);
            SelectComboValue(_dualAloneCombo, e.Alone);
            if (_dualSummary != null)
            {
                _dualSummary.Text = "Dual Act" + (_dualIndex + 1) + "\n槽位键值 " + (214 + _dualIndex) + "\n" + _dualModel.Describe(_dualIndex);
            }
            if (_dualUsage != null)
            {
                string usage = DualUsage(_dualIndex);
                _dualUsage.Text = usage.Length == 0 ? "还没有键指向这一项（去「键位」页把某键设成 Dual Act" + (_dualIndex + 1) + "）" : "被使用：" + usage;
            }
        }

        private void ApplyDualSelection()
        {
            if (_dualCompoundCombo.SelectedItem == null || _dualAloneCombo.SelectedItem == null) return;
            int compound = ((ComboItem)_dualCompoundCombo.SelectedItem).Value;
            int alone = ((ComboItem)_dualAloneCombo.SelectedItem).Value;
            if (compound == 0xFF && alone == 0xFF)
            {
                MessageBox.Show("组合键和单按键都是「未设置」，这一项会是空的。", "提示");
                return;
            }
            if (compound == 0)
            {
                MessageBox.Show("组合键不能是「无」：按住时它会直接打出单按键。", "提示");
                return;
            }
            _dualModel.Entries[_dualIndex] = new DualActionEntry((byte)compound, (byte)alone);
            RefreshDual();
            Log("Dual Act" + (_dualIndex + 1) + " 设为 " + _dualModel.Describe(_dualIndex) + "（尚未刷入，需「刷写 Flash」）");
        }

        private void ClearDualSelection()
        {
            _dualModel.Entries[_dualIndex] = new DualActionEntry(0xFF, 0xFF);
            RefreshDual();
            Log("已清空 Dual Act" + (_dualIndex + 1) + "（尚未刷入）");
        }

        private bool ReadOptions()
        {
            BridgeResult r = DeviceBridge.ReadOptions();
            bool ok = r.Ok && r.Bytes != null && r.Bytes.Length >= 53;
            Log("读取选项: " + (ok ? "成功 " + r.Bytes.Length + " 字节" : "失败 " + FailureText(r)));
            if (!ok) return false;
            _options = OptionsModel.FromBytes(r.Bytes);
            RefreshOptions();
            _statusLabel.Text = "选项已读取";
            return true;
        }

        private void RefreshOptions()
        {
            if (_options == null) return;
            foreach (KeyValuePair<OptionField, Control> pair in _optionControls)
            {
                int value = pair.Key.Get(_options);
                ComboBox combo = pair.Value as ComboBox;
                if (combo != null)
                {
                    int pos = -1;
                    for (int i = 0; i < pair.Key.ChoiceValues.Length; i++)
                        if (pair.Key.ChoiceValues[i] == value) { pos = i; break; }
                    combo.SelectedIndex = pos >= 0 ? pos : 0;
                }
                else
                {
                    NumericUpDown num = pair.Value as NumericUpDown;
                    if (num != null)
                    {
                        int v = value;
                        if (v < (int)num.Minimum) v = (int)num.Minimum;
                        if (v > (int)num.Maximum) v = (int)num.Maximum;
                        num.Value = v;
                    }
                }
            }
            if (_optionVersionLabel != null)
            {
                _optionVersionLabel.Text = "固件 " + _options.VersionText + " · 灯珠 " + _options.Num + " · 全灯 " + _options.FullLedMode
                    + " / 亮度 " + _options.FullLedBrightness + " · RGB " + _options.Mode + " / 亮度 " + _options.Brightness
                    + " · 防抖 " + _options.Debounce + " · 数字键层 " + _options.NumlockLayer;
            }
            byte[][] colors = { _options.Color1, _options.Color2, _options.Color3, _options.ColorKey1 };
            string[] hexes = new string[4];
            for (int i = 0; i < colors.Length; i++)
            {
                string hex = OptionsModel.RgbText(colors[i]);
                hexes[i] = hex.StartsWith("#") ? hex.Substring(1) : hex;
            }
            if (_optionSwatches != null)
            {
                for (int i = 0; i < _optionSwatches.Length && i < colors.Length; i++)
                {
                    byte[] rgb = OptionsModel.RgbForPaint(colors[i]);
                    _optionSwatches[i].BackColor = Color.FromArgb(rgb[0], rgb[1], rgb[2]);
                }
            }
            if (_colorEdits != null)
            {
                for (int i = 0; i < _colorEdits.Length && i < hexes.Length; i++)
                    if (_colorEdits[i] != null) _colorEdits[i].Text = hexes[i];
            }
        }

        /// <summary>解析 6 位 HEX；允许带 #。失败返回 null。</summary>
        private static int[] ParseColor(string text)
        {
            if (text == null) return null;
            string s = text.Trim().TrimStart('#');
            if (s.Length != 6) return null;
            int r, g, b;
            if (!int.TryParse(s.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out r)) return null;
            if (!int.TryParse(s.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out g)) return null;
            if (!int.TryParse(s.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out b)) return null;
            return new[] { r, g, b };
        }

        private void WriteColors()
        {
            if (_options == null)
            {
                MessageBox.Show("先点「读取选项」，拿到板内当前颜色再改。", "提示");
                return;
            }
            byte[][] current = { _options.Color1, _options.Color2, _options.Color3, _options.ColorKey1 };
            string[] names = { "颜色 1", "颜色 2", "颜色 3", "按键色" };
            List<int[]> targets = new List<int[]>();
            List<int> pending = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int[] rgb = ParseColor(_colorEdits[i].Text);
                if (rgb == null)
                {
                    MessageBox.Show(names[i] + " 不是 6 位 HEX 颜色，例如 FFFFFF。", "提示");
                    return;
                }
                byte[] now = OptionsModel.RgbForPaint(current[i]);
                bool changed = now[0] != rgb[0] || now[1] != rgb[1] || now[2] != rgb[2];
                targets.Add(rgb);
                if (changed) pending.Add(i);
            }
            if (pending.Count == 0)
            {
                Log("颜色没有改动");
                MessageBox.Show("颜色没有改动。", "提示");
                return;
            }
            if (MessageBox.Show("将写入 " + pending.Count + " 个颜色（直接存进键盘），继续？", "确认写入颜色", MessageBoxButtons.OKCancel) != DialogResult.OK) return;

            foreach (int i in pending)
            {
                int[] rgb = targets[i];
                BridgeResult r = i == 3
                    ? DeviceBridge.SetKeyColor(rgb[0], rgb[1], rgb[2])
                    : DeviceBridge.SetColor(i + 1, rgb[0], rgb[1], rgb[2]);
                Log("写 " + names[i] + " = " + _colorEdits[i].Text.Trim() + ": " + (r.Ok ? "成功" : "失败 " + r.Message));
            }
            System.Threading.Thread.Sleep(400);
            BridgeResult back = DeviceBridge.ReadOptions();
            if (back.Bytes != null && back.Bytes.Length >= 53)
            {
                OptionsModel fresh = OptionsModel.FromBytes(back.Bytes);
                byte[][] check = { fresh.Color1, fresh.Color2, fresh.Color3, fresh.ColorKey1 };
                int bad = 0;
                foreach (int i in pending)
                {
                    byte[] got = OptionsModel.RgbForPaint(check[i]);
                    if (got[0] != targets[i][0] || got[1] != targets[i][1] || got[2] != targets[i][2]) bad++;
                }
                Log("颜色回读: " + (bad == 0 ? "与写入一致" : bad + " 个不一致"));
                _statusLabel.Text = bad == 0 ? "颜色写入并核对一致" : "颜色回读有差异";
                _options = fresh;
                RefreshOptions();
            }
        }

        private int ControlValue(OptionField field, Control input)
        {
            ComboBox combo = input as ComboBox;
            if (combo != null) return field.ChoiceValues[combo.SelectedIndex];
            NumericUpDown num = input as NumericUpDown;
            return (int)num.Value;
        }

        private void WriteOptions()
        {
            if (_options == null)
            {
                MessageBox.Show("先点「读取选项」，拿到板内当前值再改。", "提示");
                return;
            }
            List<KeyValuePair<OptionField, int>> changes = new List<KeyValuePair<OptionField, int>>();
            foreach (KeyValuePair<OptionField, Control> pair in _optionControls)
            {
                int value = ControlValue(pair.Key, pair.Value);
                if (value != pair.Key.Get(_options)) changes.Add(new KeyValuePair<OptionField, int>(pair.Key, value));
            }
            if (changes.Count == 0)
            {
                Log("选项没有改动");
                MessageBox.Show("没有改动。", "提示");
                return;
            }
            if (MessageBox.Show("将写入 " + changes.Count + " 项选项（直接存进键盘 EEPROM），继续？", "确认写入选项", MessageBoxButtons.OKCancel) != DialogResult.OK) return;

            int okCount = 0;
            foreach (KeyValuePair<OptionField, int> change in changes)
            {
                BridgeResult r = DeviceBridge.SetOption(change.Key.Index, change.Value);
                bool ok = r.Ok;
                if (ok) okCount++;
                Log("写选项 " + change.Key.Name + " = " + change.Value + "（0x" + change.Key.Index.ToString("X2") + "）: "
                    + (ok ? "成功" : "失败 " + r.Message));
            }
            System.Threading.Thread.Sleep(400);
            BridgeResult back = DeviceBridge.ReadOptions();
            if (back.Bytes != null && back.Bytes.Length >= 53)
            {
                OptionsModel fresh = OptionsModel.FromBytes(back.Bytes);
                int mismatch = 0;
                foreach (KeyValuePair<OptionField, int> change in changes)
                    if (change.Key.Get(fresh) != change.Value) mismatch++;
                Log("选项回读比对: " + (mismatch == 0 ? "全部一致" : mismatch + " 项不一致"));
                _statusLabel.Text = mismatch == 0 ? "选项写入并核对一致" : "选项回读有差异";
                _options = fresh;
                RefreshOptions();
            }
        }

        private bool ReadQuickMacro()
        {
            BridgeResult r = DeviceBridge.ReadQuickMacro();
            bool ok = r.Ok && r.Bytes != null && r.Bytes.Length >= ProtocolConstants.QuickMacroBytes;
            Log("读取快速宏: " + (ok ? "成功 " + r.Bytes.Length + " 字节" : "失败 " + FailureText(r)));
            if (!ok) return false;
            _qmacro = QuickMacroModel.FromReadBack(r.Bytes);
            _quickLoaded = true;
            RefreshQuick();
            return true;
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
            Log("写回快速宏: " + (r.Ok ? "成功" : "失败 " + r.Message));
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
                    _keymapLoaded = true;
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
            if (!_dualLoaded)
            {
                BridgeResult r = DeviceBridge.ReadDualaction();
                if (r.Bytes != null && r.Bytes.Length >= ProtocolConstants.DualactionBytes)
                {
                    _dualModel = DualActionModel.FromBytes(r.Bytes);
                    _dualLoaded = true;
                }
            }
            // 没读到过双动就不写这一段：HEX 里缺的地址 Bootloader 不会动，避免把用户已有的双动清成空。
            if (_dualLoaded) segments.Add(new KeyValuePair<int, byte[]>(ProtocolConstants.DualactionAddress, _dualModel.ToBytes()));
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
            // 键位 / 自定义宏没读到过时界面上是整片空白，直接刷会把板内原有的一起清空，先单独提醒一句。
            string blank = (_keymapLoaded ? "" : "键位") + (!_customLoaded ? (_keymapLoaded ? "" : "和") + "自定义宏" : "");
            if (blank.Length > 0
                && MessageBox.Show(blank + "还没有成功读取过，现在显示的是空白内容；继续刷写会把键盘里原有的" + blank + "全部清空。仍要继续？",
                    "确认刷写", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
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

            if (_dualLoaded)
            {
                BridgeResult dv = DeviceBridge.ReadDualaction();
                if (dv.Bytes != null && dv.Bytes.Length >= ProtocolConstants.DualactionBytes)
                {
                    byte[] expect = _dualModel.ToBytes();
                    bool same = true;
                    for (int i = 0; i < expect.Length; i++) if (dv.Bytes[i] != expect[i]) { same = false; break; }
                    _dualModel = DualActionModel.FromBytes(dv.Bytes);
                    RefreshDual();
                    Log("刷写后回读双动: " + (same ? "与写入一致" : "不一致！"));
                    if (!same) _statusLabel.Text = "刷写完成，双动回读不一致";
                }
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

        /// <summary>调试用：设了环境变量 PS2KT_TRACE 才写文件（双击键帽链路排查）。</summary>
        private static void Trace(string text)
        {
            string path = Environment.GetEnvironmentVariable("PS2KT_TRACE");
            if (string.IsNullOrEmpty(path)) return;
            try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + Environment.NewLine); }
            catch { }
        }

        /// <summary>
        /// WinForms 的 Button 默认把双击吞掉（不置 StandardDoubleClick），键帽要用 DoubleClick
        /// 直接进宏编辑器，得自己把这两个样式打开。
        /// </summary>
        private class KeyButton : Button
        {
            public KeyButton()
            {
                SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            }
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