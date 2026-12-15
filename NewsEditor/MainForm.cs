using System.Globalization;

namespace NewsEditor;

internal sealed class MainForm : Form
{
    private sealed record CategoryItem(string Value, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly CategoryItem[] Categories =
    {
        new("update", "更新"),
        new("event", "活动"),
        new("notice", "公告"),
        new("other", "其他")
    };

    private static readonly string[] LanguageLabels =
    {
        "简体中文 (zh-Hans)",
        "繁體中文 (zh-Hant)",
        "繁體中文·台灣 (zh-Hant-TW)",
        "日本語 (ja)",
        "English (en-US)"
    };

    private readonly Label _lblDb = new() { Text = "数据库：", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly TextBox _txtDb = new() { ReadOnly = true, Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
    private readonly Button _btnBrowse = new() { Text = "选择…", Width = 80, Height = 26 };

    private readonly ComboBox _cboCategory = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly DateTimePicker _dtpPublished = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy-MM-dd HH:mm",
        ShowUpDown = true,
        Width = 150
    };
    private readonly CheckBox _chkEnabled = new() { Text = "启用", Checked = true, AutoSize = true };
    private readonly Button _btnNew = new() { Text = "新建", Width = 72 };
    private readonly Button _btnSave = new() { Text = "保存", Width = 72 };
    private readonly Button _btnDelete = new() { Text = "删除", Width = 72 };
    private readonly Button _btnRefresh = new() { Text = "刷新", Width = 72 };

    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        Dock = DockStyle.Fill
    };

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly List<(TextBox Title, TextBox Body)> _editors = new();

    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusLabel = new() { Text = "就绪" };

    private string? _databasePath;
    private int _currentId;
    private bool _suppressSelection;

    public MainForm()
    {
        Text = "Server-Infinite 新闻编辑器";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1240, 820);
        MinimumSize = new Size(900, 620);
        Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

        BuildLayout();

        KeyPreview = true;
        KeyDown += OnFormKeyDown;

        Shown += (_, _) => InitializeDatabase();
    }

    private void BuildLayout()
    {
        // ---------- 顶部：数据库路径 ----------
        var dbPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 34,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(10, 8, 10, 0)
        };
        dbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        dbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        dbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));

        _lblDb.Dock = DockStyle.Fill;
        _btnBrowse.Dock = DockStyle.Fill;

        dbPanel.Controls.Add(_lblDb, 0, 0);
        dbPanel.Controls.Add(_txtDb, 1, 0);
        dbPanel.Controls.Add(_btnBrowse, 2, 0);

        // ---------- 编辑栏 ----------
        var toolPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(10, 8, 10, 0),
            WrapContents = false,
            AutoScroll = false
        };

        foreach (var category in Categories)
        {
            _cboCategory.Items.Add(category);
        }

        _cboCategory.SelectedIndex = 2;

        toolPanel.Controls.Add(new Label { Text = "分类", AutoSize = true, Margin = new Padding(0, 6, 6, 0) });
        toolPanel.Controls.Add(_cboCategory);
        toolPanel.Controls.Add(new Label { Text = "发布时间", AutoSize = true, Margin = new Padding(16, 6, 6, 0) });
        toolPanel.Controls.Add(_dtpPublished);
        toolPanel.Controls.Add(new Label { Text = "", AutoSize = true, Width = 12 });
        toolPanel.Controls.Add(_chkEnabled);

        _btnNew.Margin = new Padding(24, 0, 0, 0);
        _btnSave.Margin = new Padding(8, 0, 0, 0);
        _btnDelete.Margin = new Padding(8, 0, 0, 0);
        _btnRefresh.Margin = new Padding(8, 0, 0, 0);
        foreach (var button in new[] { _btnNew, _btnSave, _btnDelete, _btnRefresh })
        {
            button.Height = 28;
        }

        toolPanel.Controls.Add(_btnNew);
        toolPanel.Controls.Add(_btnSave);
        toolPanel.Controls.Add(_btnDelete);
        toolPanel.Controls.Add(_btnRefresh);

        // ---------- 主体：列表 + 多语言编辑 ----------
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1
        };
        // 最小尺寸与分隔位置都要等控件有实际宽度后再设，否则构造时会抛异常。
        Shown += (_, _) =>
        {
            if (split.Width < 600)
            {
                return;
            }

            split.Panel1MinSize = 240;
            split.Panel2MinSize = 360;
            split.SplitterDistance = Math.Max(240, (int) (split.Width * 0.36));
        };

        _list.Columns.Add("ID", 42);
        _list.Columns.Add("分类", 58);
        _list.Columns.Add("时间", 128);
        _list.Columns.Add("标题（简中）", 124);
        _list.Columns.Add("启用", 44);
        split.Panel1.Controls.Add(_list);

        for (var i = 0; i < LanguageLabels.Length; i++)
        {
            var page = new TabPage(LanguageLabels[i]);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(8)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var title = new TextBox { Dock = DockStyle.Fill };
            var body = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = true
            };

            layout.Controls.Add(new Label { Text = "标题", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            layout.Controls.Add(title, 0, 1);
            layout.Controls.Add(new Label { Text = "正文（回车即换行）", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
            layout.Controls.Add(body, 0, 3);

            page.Controls.Add(layout);
            _tabs.TabPages.Add(page);

            _editors.Add((title, body));
        }

        split.Panel2.Controls.Add(_tabs);

        // ---------- 状态栏 ----------
        _status.Items.Add(_statusLabel);
        _status.Dock = DockStyle.Bottom;
        Controls.Add(_status);

        // Dock 顺序：后添加的先占位
        Controls.Add(split);
        Controls.Add(toolPanel);
        Controls.Add(dbPanel);

        _btnBrowse.Click += (_, _) => ChooseDatabase();
        _btnNew.Click += (_, _) => StartNew();
        _btnSave.Click += (_, _) => SaveCurrent();
        _btnDelete.Click += (_, _) => DeleteCurrent();
        _btnRefresh.Click += (_, _) => RefreshList();
        _list.SelectedIndexChanged += (_, _) => OnSelectionChanged();
    }

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S)
        {
            SaveCurrent();
            e.Handled = true;
        }
    }

    private void InitializeDatabase()
    {
        var path = NewsStore.FindDatabase();

        if (path is null)
        {
            SetStatus("没有在程序目录找到 ServerInfinite.db，请手动选择。", isError: true);
            ChooseDatabase();
            return;
        }

        UseDatabase(path);
    }

    private void ChooseDatabase()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择 ServerInfinite.db",
            Filter = "SQLite 数据库 (*.db)|*.db|所有文件 (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        UseDatabase(dialog.FileName);
    }

    private void UseDatabase(string path)
    {
        try
        {
            if (!NewsStore.TableExists(path))
            {
                var answer = MessageBox.Show(this,
                    $"这个数据库里没有 {NewsStore.TableName} 表。\n是否现在创建？（结构与服务端自动迁移一致，不会动其它表）",
                    "表不存在", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (answer != DialogResult.Yes)
                {
                    return;
                }

                NewsStore.CreateTable(path);
            }

            _databasePath = path;
            _txtDb.Text = path;
            Text = $"Server-Infinite 新闻编辑器 — {Path.GetFileName(path)}";
            RefreshList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "打开数据库失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshList()
    {
        if (_databasePath is null)
        {
            return;
        }

        try
        {
            var rows = NewsStore.List(_databasePath);

            _suppressSelection = true;
            _list.BeginUpdate();
            _list.Items.Clear();

            foreach (var row in rows)
            {
                var item = new ListViewItem(row.Id.ToString(CultureInfo.InvariantCulture)) { Tag = row.Id };
                item.SubItems.Add(CategoryLabel(row.Category));
                item.SubItems.Add(NewsStore.FormatTime(row.PublishedAt));
                item.SubItems.Add(row.TitleZhHans);
                item.SubItems.Add(row.IsEnabled ? "是" : "否");
                _list.Items.Add(item);
            }

            _list.EndUpdate();
            _suppressSelection = false;

            SetStatus($"共 {rows.Count} 条新闻。");
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void OnSelectionChanged()
    {
        if (_suppressSelection || _databasePath is null || _list.SelectedItems.Count == 0)
        {
            return;
        }

        var id = (int) _list.SelectedItems[0].Tag!;

        try
        {
            var row = NewsStore.Get(_databasePath, id);
            if (row is null)
            {
                return;
            }

            LoadIntoForm(row);
            SetStatus($"已加载 #{row.Id}");
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void LoadIntoForm(NewsRow row)
    {
        _currentId = row.Id;
        _cboCategory.SelectedIndex = Array.FindIndex(Categories, c => c.Value == row.Category) is var index && index >= 0 ? index : 2;
        _dtpPublished.Value = row.PublishedAt == 0
            ? DateTime.Now
            : DateTimeOffset.FromUnixTimeSeconds((long) row.PublishedAt).ToLocalTime().LocalDateTime;
        _chkEnabled.Checked = row.IsEnabled;

        SetEditor(0, row.TitleZhHans, row.BodyZhHans);
        SetEditor(1, row.TitleZhHant, row.BodyZhHant);
        SetEditor(2, row.TitleZhHantTw, row.BodyZhHantTw);
        SetEditor(3, row.TitleJa, row.BodyJa);
        SetEditor(4, row.TitleEn, row.BodyEn);
    }

    private void SetEditor(int index, string title, string body)
    {
        _editors[index].Title.Text = title;
        _editors[index].Body.Text = body;
    }

    private void StartNew()
    {
        _currentId = 0;
        _cboCategory.SelectedIndex = 2;
        _dtpPublished.Value = DateTime.Now;
        _chkEnabled.Checked = true;

        for (var i = 0; i < _editors.Count; i++)
        {
            SetEditor(i, "", "");
        }

        _suppressSelection = true;
        _list.SelectedItems.Clear();
        _suppressSelection = false;

        _editors[0].Title.Focus();
        SetStatus("新建模式：填写后点保存。");
    }

    private void SaveCurrent()
    {
        if (_databasePath is null)
        {
            SetStatus("还没有打开数据库。", isError: true);
            return;
        }

        var row = CollectForm();

        if (string.IsNullOrWhiteSpace(row.TitleZhHans))
        {
            MessageBox.Show(this, "简体中文标题不能为空。", "校验失败",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _tabs.SelectedIndex = 0;
            _editors[0].Title.Focus();
            return;
        }

        try
        {
            if (_currentId == 0)
            {
                var newId = NewsStore.Insert(_databasePath, row);
                _currentId = newId;
                SetStatus($"已新增 #{newId}");
            }
            else
            {
                row.Id = _currentId;
                NewsStore.Update(_databasePath, row);
                SetStatus($"已保存 #{row.Id}");
            }

            RefreshList();
            SelectRow(_currentId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private NewsRow CollectForm()
    {
        var category = (CategoryItem) _cboCategory.SelectedItem!;

        return new NewsRow
        {
            Id = _currentId,
            Category = category.Value,
            PublishedAt = (ulong) new DateTimeOffset(_dtpPublished.Value).ToUnixTimeSeconds(),
            IsEnabled = _chkEnabled.Checked,
            TitleZhHans = _editors[0].Title.Text.Trim(),
            BodyZhHans = _editors[0].Body.Text,
            TitleZhHant = _editors[1].Title.Text.Trim(),
            BodyZhHant = _editors[1].Body.Text,
            TitleZhHantTw = _editors[2].Title.Text.Trim(),
            BodyZhHantTw = _editors[2].Body.Text,
            TitleJa = _editors[3].Title.Text.Trim(),
            BodyJa = _editors[3].Body.Text,
            TitleEn = _editors[4].Title.Text.Trim(),
            BodyEn = _editors[4].Body.Text
        };
    }

    private void DeleteCurrent()
    {
        if (_databasePath is null || _currentId == 0)
        {
            SetStatus("请先在左侧选择一条新闻。", isError: true);
            return;
        }

        var confirm = MessageBox.Show(this, $"确定删除 #{_currentId}？此操作不可恢复。", "删除确认",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            NewsStore.Delete(_databasePath, _currentId);
            SetStatus($"已删除 #{_currentId}");
            StartNew();
            RefreshList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "删除失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SelectRow(int id)
    {
        _suppressSelection = true;
        foreach (ListViewItem item in _list.Items)
        {
            if ((int) item.Tag! == id)
            {
                item.Selected = true;
                item.Focused = true;
                _list.EnsureVisible(item.Index);
                break;
            }
        }

        _suppressSelection = false;
    }

    private static string CategoryLabel(string value)
    {
        return value switch
        {
            "update" => "更新",
            "event" => "活动",
            "notice" => "公告",
            _ => "其他"
        };
    }

    private void SetStatus(string message, bool isError = false)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = isError ? Color.Firebrick : SystemColors.ControlText;
    }
}
