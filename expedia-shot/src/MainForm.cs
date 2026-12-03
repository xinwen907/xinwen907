using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ExpediaShot
{
    internal sealed class MainForm : Form
    {
        private PictureBox preview;
        private Label dropHint, fileName, stateLabel, priceLabel, priceCaption, totalLabel, routeLabel, dateLabel, progressLabel, segmentSummary;
        private DetailTextBox detailBox;
        private NumericUpDown adultsInput, childrenInput;
        private ComboBox tripInput, cabinInput, currencyInput, bookingSegmentInput;
        private DateTimePicker departureInput, returnInput;
        private TextBox originInput, destinationInput;
        private RoundedButton chooseButton, pasteButton, retryButton, cancelButton, bookingButton, resultButton, segmentButton;
        private ProgressBar progressBar;
        private TableLayoutPanel bookingLayout, inputList;
        private Panel segmentPanel;
        private int segmentRow;
        private readonly List<Control> conditionControls = new List<Control>();
        private readonly List<string> ownedTemporaryFiles = new List<string>();
        private List<FlightSegmentInput> segments = new List<FlightSegmentInput>();
        private CancellationTokenSource activeCancellation;
        private QuoteResult currentResult;
        private string selectedImage;
        private bool closing, closeRequested, initializing = true;

        public MainForm()
        {
            Text = "截图查价助手 v2";
            Font = new Font("Microsoft YaHei UI", 9.5F);
            ForeColor = UiTheme.Forest;
            BackColor = UiTheme.Canvas;
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(1180, Math.Max(920, workingArea.Width - 60)), Math.Min(690, Math.Max(560, workingArea.Height - 80)));
            MinimumSize = new Size(Math.Min(980, workingArea.Width - 20), Math.Min(610, workingArea.Height - 20));
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 12), ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Canvas };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            Controls.Add(root);
            var header = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = UiTheme.Canvas };
            header.Controls.Add(new Label { Text = "EXPEDIA  /  FLIGHT MATCH", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), AutoSize = true, ForeColor = UiTheme.Muted, Location = new Point(2, 0) });
            header.Controls.Add(new Label { Text = "一张截图，找到对应航班", Font = new Font(Font.FontFamily, 22F, FontStyle.Bold), AutoSize = true, Location = new Point(0, 23) });
            var subtitle = new Label { Text = "通过已连接的 Expedia 查询", AutoSize = true, ForeColor = UiTheme.Muted, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(875, 39) };
            header.Controls.Add(subtitle);
            header.Resize += delegate { subtitle.Left = Math.Max(590, header.ClientSize.Width - subtitle.Width - 3); };
            root.Controls.Add(header, 0, 0);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Canvas };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 386));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(content, 0, 1);
            BuildInputs(content);
            BuildResults(content);
            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0, 8, 0, 0), BackColor = UiTheme.Canvas };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            footer.Controls.Add(new Label { Text = "使用本机已登录的 Codex · 截图交给模型识别，行程条件交给 Expedia 查询 · 不自动预订", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Font = new Font(Font.FontFamily, 8.2F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            progressBar = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 0, Visible = false, Margin = new Padding(8, 6, 0, 6) };
            footer.Controls.Add(progressBar, 1, 0);
            root.Controls.Add(footer, 0, 2);
            AttachDrop(this);
            FormClosing += OnClosing;
            initializing = false;
            UpdateTripControls();
        }

        private void BuildInputs(TableLayoutPanel content)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 12), Margin = new Padding(0, 0, 18, 0), SurfaceColor = UiTheme.Paper };
            var frame = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Paper, Margin = new Padding(0) };
            frame.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            frame.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
            frame.Controls.Add(Label("行程条件", 12F, true), 0, 0);
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UiTheme.Paper, Margin = new Padding(0) };
            inputList = new TableLayoutPanel { AutoSize = false, Dock = DockStyle.Top, ColumnCount = 1, RowCount = 0, Height = 0, Width = 284, BackColor = UiTheme.Paper, Margin = new Padding(0) };
            inputList.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            scroll.Controls.Add(inputList);
            scroll.Resize += delegate { inputList.Width = Math.Max(235, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2); };
            frame.Controls.Add(scroll, 0, 1);
            var imageBox = new RoundedPanel { Dock = DockStyle.Fill, SurfaceColor = UiTheme.Soft, BorderColor = UiTheme.Line, Radius = 14, Padding = new Padding(6), Margin = new Padding(0, 0, 0, 4) };
            preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = UiTheme.Soft };
            dropHint = new Label { Dock = DockStyle.Fill, Text = "拖入报价截图\n或按 Ctrl + V 粘贴", TextAlign = ContentAlignment.MiddleCenter, ForeColor = UiTheme.Muted, BackColor = UiTheme.Soft, Font = new Font(Font.FontFamily, 10F) };
            imageBox.Controls.Add(preview);
            imageBox.Controls.Add(dropHint);
            AddInput(imageBox, 90);
            fileName = Label("PNG / JPG · 放入后自动查询", 8.3F, false);
            fileName.ForeColor = UiTheme.Muted;
            fileName.AutoEllipsis = true;
            AddInput(fileName, 24);
            var imageButtons = Columns(2);
            chooseButton = Button("选择截图", false);
            pasteButton = Button("粘贴截图", false);
            imageButtons.Controls.Add(chooseButton, 0, 0);
            imageButtons.Controls.Add(pasteButton, 1, 0);
            AddInput(imageButtons, 40);

            tripInput = Combo(new[] { "按截图识别", "单程", "往返", "多程 · 分段查价" });
            AddInput(Field("行程类型", tripInput), 58);
            adultsInput = new NumericUpDown { Minimum = 1, Maximum = 9, Value = 1, Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            childrenInput = new NumericUpDown { Minimum = 0, Maximum = 8, Value = 0, Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            var party = Columns(2);
            party.Controls.Add(Field("成人", adultsInput), 0, 0);
            party.Controls.Add(Field("儿童", childrenInput), 1, 0);
            AddInput(party, 58);
            var childNote = Label("儿童统一按 8 岁查询，旅客合计最多 9 人。", 8.2F, false);
            childNote.ForeColor = UiTheme.Muted;
            AddInput(childNote, 24);
            cabinInput = Combo(new[] { "按截图识别", "经济舱", "超级经济舱", "商务舱" });
            AddInput(Field("舱位", cabinInput), 58);
            departureInput = DateInput();
            returnInput = DateInput();
            var dates = Columns(2);
            dates.Controls.Add(Field("出发日期", departureInput), 0, 0);
            dates.Controls.Add(Field("返回日期", returnInput), 1, 0);
            AddInput(dates, 62);
            var dateNote = Label("未勾选日期时，使用截图中的日期。", 8.2F, false);
            dateNote.ForeColor = UiTheme.Muted;
            AddInput(dateNote, 22);
            originInput = AirportInput();
            destinationInput = AirportInput();
            var airports = Columns(2);
            airports.Controls.Add(Field("出发机场（可留空）", originInput), 0, 0);
            airports.Controls.Add(Field("到达机场（可留空）", destinationInput), 1, 0);
            AddInput(airports, 60);
            currencyInput = Combo(new[] { "未知，按截图判断", "USD", "CNY", "TWD", "HKD", "EUR", "GBP", "JPY", "AUD", "CAD", "SGD" });
            AddInput(Field("截图价格币种", currencyInput), 58);
            segmentPanel = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Paper, Margin = new Padding(0) };
            segmentButton = Button("编辑多程航段", false);
            segmentButton.Dock = DockStyle.Top;
            segmentButton.Height = 36;
            segmentSummary = new Label { Dock = DockStyle.Bottom, Height = 52, Text = "填写 2–6 段机场和日期。\n各段分别查询单程价，不是联程总价。", ForeColor = UiTheme.Muted, Font = new Font(Font.FontFamily, 8.3F), AutoEllipsis = true };
            segmentPanel.Controls.Add(segmentButton);
            segmentPanel.Controls.Add(segmentSummary);
            segmentRow = inputList.RowCount;
            AddInput(segmentPanel, 94);

            var runButtons = Columns(2);
            retryButton = Button("重新查询", true);
            retryButton.Enabled = false;
            cancelButton = Button("取消", false);
            cancelButton.Enabled = false;
            runButtons.Controls.Add(retryButton, 0, 0);
            runButtons.Controls.Add(cancelButton, 1, 0);
            frame.Controls.Add(runButtons, 0, 2);
            card.Controls.Add(frame);
            content.Controls.Add(card, 0, 0);
            chooseButton.Click += delegate { ChooseImage(); };
            pasteButton.Click += delegate { PasteImage(); };
            retryButton.Click += async delegate { await StartQueryAsync(); };
            cancelButton.Click += delegate { CancelQuery(); };
            segmentButton.Click += delegate { EditSegments(); };
            tripInput.SelectedIndexChanged += delegate { UpdateTripControls(); ConditionsChanged(); };
            cabinInput.SelectedIndexChanged += delegate { ConditionsChanged(); };
            currencyInput.SelectedIndexChanged += delegate { ConditionsChanged(); };
            adultsInput.ValueChanged += delegate { ConditionsChanged(); };
            childrenInput.ValueChanged += delegate { ConditionsChanged(); };
            departureInput.ValueChanged += delegate { ConditionsChanged(); };
            returnInput.ValueChanged += delegate { ConditionsChanged(); };
            originInput.TextChanged += delegate { ConditionsChanged(); };
            destinationInput.TextChanged += delegate { ConditionsChanged(); };
            conditionControls.AddRange(new Control[] { tripInput, cabinInput, currencyInput, adultsInput, childrenInput, departureInput, returnInput, originInput, destinationInput, segmentButton });
            AttachDrop(imageBox);
            AttachDrop(preview);
            AttachDrop(dropHint);
        }

        private void BuildResults(TableLayoutPanel content)
        {
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 216));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            var quoteCard = new RoundedPanel { Dock = DockStyle.Fill, SurfaceColor = UiTheme.Lemon, BorderColor = UiTheme.Lemon, Padding = new Padding(24, 15, 24, 12), Margin = new Padding(0, 0, 0, 14), Radius = 22 };
            var quote = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = UiTheme.Lemon, Margin = new Padding(0) };
            quote.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            quote.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            quote.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            quote.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            quote.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            quote.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            stateLabel = Label("等待一张截图", 10F, true);
            priceLabel = Label("准备出发", 29F, true);
            priceLabel.Font = new Font("Microsoft YaHei UI", 27F, FontStyle.Bold);
            priceCaption = Label("Expedia 每人含税查询报价", 9F, false);
            totalLabel = Label("", 9F, false);
            routeLabel = Label("识别航班，匹配同样的行程", 12F, true);
            dateLabel = Label("", 8.5F, false);
            priceCaption.ForeColor = UiTheme.Muted;
            totalLabel.ForeColor = UiTheme.Muted;
            dateLabel.ForeColor = UiTheme.Muted;
            foreach (var label in new[] { stateLabel, priceLabel, priceCaption, totalLabel, routeLabel, dateLabel }) { label.BackColor = UiTheme.Lemon; label.AutoEllipsis = true; }
            quote.Controls.Add(stateLabel, 0, 0);
            quote.Controls.Add(priceLabel, 0, 1);
            quote.Controls.Add(priceCaption, 0, 2);
            quote.Controls.Add(totalLabel, 0, 3);
            quote.Controls.Add(routeLabel, 0, 4);
            quote.Controls.Add(dateLabel, 0, 5);
            quoteCard.Controls.Add(quote);
            right.Controls.Add(quoteCard, 0, 0);
            var detailCard = new RoundedPanel { Dock = DockStyle.Fill, SurfaceColor = UiTheme.Paper, Padding = new Padding(22, 16, 20, 14), Margin = new Padding(0), Radius = 20 };
            var detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Paper, Margin = new Padding(0) };
            detailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detailLayout.Controls.Add(Label("行程与匹配详情", 11F, true), 0, 0);
            detailBox = new DetailTextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = UiTheme.Paper, ForeColor = UiTheme.Forest, Font = new Font(Font.FontFamily, 9.5F), Margin = new Padding(0), Text = "先设置旅客人数、舱位和日期，再拖入截图。\n\n程序会识别航班，并核对 Expedia 返回的行程与报价。缺少的条件会在这里标明。\n\n多程支持逐段单程查价；各段价格不代表一张联程票的总价。" };
            detailLayout.Controls.Add(detailBox, 0, 1);
            detailCard.Controls.Add(detailLayout);
            right.Controls.Add(detailCard, 0, 1);
            progressLabel = Label("准备就绪", 8.5F, false);
            progressLabel.ForeColor = UiTheme.Muted;
            progressLabel.AutoEllipsis = true;
            progressLabel.Margin = new Padding(3, 7, 0, 0);
            right.Controls.Add(progressLabel, 0, 2);
            bookingLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Canvas };
            bookingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 0));
            bookingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            bookingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            bookingSegmentInput = Combo(new string[0]);
            bookingSegmentInput.Margin = new Padding(0, 9, 8, 0);
            bookingSegmentInput.Visible = false;
            bookingButton = Button("到 Expedia 核对价格", true);
            bookingButton.Enabled = false;
            resultButton = Button("查看结果文件", false);
            resultButton.Enabled = false;
            bookingLayout.Controls.Add(bookingSegmentInput, 0, 0);
            bookingLayout.Controls.Add(bookingButton, 1, 0);
            bookingLayout.Controls.Add(resultButton, 2, 0);
            right.Controls.Add(bookingLayout, 0, 3);
            content.Controls.Add(right, 1, 0);
            bookingButton.Click += delegate { OpenBooking(); };
            resultButton.Click += delegate { OpenResultFile(); };
            bookingSegmentInput.SelectedIndexChanged += delegate { UpdateBookingButton(); };
        }

        private Label Label(string text, float size, bool bold)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular), ForeColor = UiTheme.Forest, Margin = new Padding(0), BackColor = Color.Transparent };
        }
        private RoundedButton Button(string text, bool primary)
        {
            return new RoundedButton { Text = text, Primary = primary, Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 9F, FontStyle.Bold), Margin = new Padding(0, 3, 6, 3) };
        }
        private static TableLayoutPanel Columns(int count)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = count, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Paper };
            for (int i = 0; i < count; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / count));
            return panel;
        }
        private Control Field(string label, Control input)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 3, 6, 3), BackColor = UiTheme.Paper };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var caption = Label(label, 8.5F, false);
            caption.ForeColor = UiTheme.Muted;
            panel.Controls.Add(caption, 0, 0);
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0);
            input.Font = new Font(Font.FontFamily, 9F);
            panel.Controls.Add(input, 0, 1);
            return panel;
        }
        private static ComboBox Combo(string[] items)
        {
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = UiTheme.Soft, ForeColor = UiTheme.Forest };
            combo.Items.AddRange(items);
            if (items.Length > 0) combo.SelectedIndex = 0;
            return combo;
        }
        private static TextBox AirportInput() { return new TextBox { CharacterCasing = CharacterCasing.Upper, MaxLength = 3, BorderStyle = BorderStyle.FixedSingle, BackColor = UiTheme.Paper, ForeColor = UiTheme.Forest }; }
        private static DateTimePicker DateInput() { return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", ShowCheckBox = true, Value = UiTheme.Today.AddDays(1), MinDate = new DateTime(2020, 1, 1), MaxDate = new DateTime(2100, 12, 31), Checked = false }; }
        private void AddInput(Control control, int height)
        {
            int row = inputList.RowCount++;
            inputList.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            inputList.Controls.Add(control, 0, row);
            ResizeInputList();
        }
        private void ResizeInputList() { int height = 0; foreach (RowStyle row in inputList.RowStyles) height += (int)row.Height; inputList.Height = height; }
        private string TripType { get { return new[] { "Auto", "OneWay", "RoundTrip", "MultiCity" }[tripInput.SelectedIndex]; } }
        private void UpdateTripControls()
        {
            bool multi = TripType == "MultiCity";
            bool busy = activeCancellation != null;
            departureInput.Enabled = !busy && !multi;
            returnInput.Enabled = !busy && !multi && TripType != "OneWay";
            originInput.Enabled = !busy && !multi;
            destinationInput.Enabled = !busy && !multi;
            segmentPanel.Visible = multi;
            inputList.RowStyles[segmentRow].Height = multi ? 94 : 0;
            ResizeInputList();
            inputList.PerformLayout();
        }
        private void ConditionsChanged()
        {
            if (initializing || closing || closeRequested || activeCancellation != null) return;
            if (currentResult == null && String.IsNullOrEmpty(selectedImage)) return;
            ResetResult();
            stateLabel.Text = "条件已更改";
            priceLabel.Text = "待重新查询";
            routeLabel.Text = "按新条件重新匹配行程";
            progressLabel.Text = "条件已更改，请重新查询。";
            detailBox.Text = "当前条件已发生变化，上次查询结果已清除。\n\n点击“重新查询”，获取与新条件对应的报价。";
        }
        private void EditSegments()
        {
            using (var editor = new SegmentEditorForm(segments))
            {
                if (editor.ShowDialog(this) != DialogResult.OK) return;
                segments = editor.Value;
                var text = new StringBuilder();
                text.Append(segments.Count).Append(" 段：");
                for (int i = 0; i < segments.Count; i++) { if (i > 0) text.Append(" / "); text.Append(segments[i].Origin).Append("→").Append(segments[i].Destination); }
                text.Append("\n独立单程分别查询，不是联程总价。");
                segmentSummary.Text = text.ToString();
                ConditionsChanged();
            }
        }
        private SearchOptions SnapshotOptions()
        {
            int adults = Decimal.ToInt32(adultsInput.Value), children = Decimal.ToInt32(childrenInput.Value);
            if (adults + children > 9) throw new ArgumentException("成人与儿童合计最多 9 人，请调整人数。");
            var options = new SearchOptions {
                Adults = adults, Children = children, Cabin = new[] { "", "ECONOMY", "PREMIUMECONOMY", "BUSINESS" }[cabinInput.SelectedIndex], TripType = TripType,
                DepartureDate = TripType != "MultiCity" && departureInput.Checked ? departureInput.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "",
                ReturnDate = TripType != "MultiCity" && TripType != "OneWay" && returnInput.Checked ? returnInput.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "",
                Origin = TripType != "MultiCity" ? originInput.Text.Trim().ToUpperInvariant() : "", Destination = TripType != "MultiCity" ? destinationInput.Text.Trim().ToUpperInvariant() : "",
                ScreenshotCurrency = currencyInput.SelectedIndex == 0 ? "" : Convert.ToString(currencyInput.SelectedItem, CultureInfo.InvariantCulture), Segments = new List<FlightSegmentInput>()
            };
            if (options.Origin.Length > 0 && !Regex.IsMatch(options.Origin, "^[A-Z]{3}$")) throw new ArgumentException("出发机场请输入三字代码，例如 TPE；不确定可以留空。");
            if (options.Destination.Length > 0 && !Regex.IsMatch(options.Destination, "^[A-Z]{3}$")) throw new ArgumentException("到达机场请输入三字代码，例如 CGO；不确定可以留空。");
            if (departureInput.Checked && options.DepartureDate.Length > 0 && departureInput.Value.Date < UiTheme.Today) throw new ArgumentException("出发日期不能早于今天。");
            if (options.ReturnDate.Length > 0 && options.DepartureDate.Length > 0 && returnInput.Value.Date < departureInput.Value.Date) throw new ArgumentException("返回日期不能早于出发日期。");
            foreach (var segment in segments) options.Segments.Add(new FlightSegmentInput { Origin = segment.Origin, Destination = segment.Destination, DepartureDate = segment.DepartureDate });
            if (options.TripType == "MultiCity" && (options.Segments.Count < 2 || options.Segments.Count > 6)) throw new ArgumentException("请先点击“编辑多程航段”，填写 2–6 段机场和日期。");
            return options;
        }

        private void AttachDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += delegate(object sender, DragEventArgs e) { e.Effect = activeCancellation == null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; };
            control.DragDrop += async delegate(object sender, DragEventArgs e)
            {
                if (activeCancellation != null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths == null || paths.Length != 1) { ShowInputError("请每次放入一张 PNG 或 JPG 截图。"); return; }
                if (LoadImage(paths[0])) await StartQueryAsync();
            };
        }
        private async void ChooseImage()
        {
            if (activeCancellation != null) return;
            using (var dialog = new OpenFileDialog { Title = "选择报价截图", Filter = "截图 (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg", CheckFileExists = true, Multiselect = false })
                if (dialog.ShowDialog(this) == DialogResult.OK && LoadImage(dialog.FileName)) await StartQueryAsync();
        }
        private async void PasteImage()
        {
            if (activeCancellation != null) return;
            try
            {
                if (!Clipboard.ContainsImage()) { ShowInputError("剪贴板里没有图片，请先复制截图。"); return; }
                using (var image = Clipboard.GetImage())
                {
                    if (image == null) throw new InvalidOperationException("无法读取剪贴板中的图片。");
                    string folder = Path.Combine(Path.GetTempPath(), "ExpediaShot-input");
                    Directory.CreateDirectory(folder);
                    string path = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".png");
                    image.Save(path, ImageFormat.Png);
                    ownedTemporaryFiles.Add(path);
                    if (LoadImage(path)) { fileName.Text = "剪贴板截图"; await StartQueryAsync(); }
                }
            }
            catch (Exception ex) { ShowInputError("无法粘贴图片：" + ex.Message); }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.V) && !(ActiveControl is TextBoxBase)) { PasteImage(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        private bool LoadImage(string path)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) throw new ArgumentException("请选择图片文件，不能选择文件夹。");
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (extension != ".png" && extension != ".jpg" && extension != ".jpeg") throw new ArgumentException("目前支持 PNG 或 JPG 截图。");
                if (new FileInfo(path).Length > 20L * 1024 * 1024) throw new ArgumentException("图片不能超过 20 MB。");
                Image image;
                using (var original = Image.FromFile(path))
                {
                    if ((long)original.Width * original.Height > 40000000L) throw new ArgumentException("图片像素过大，请缩小后再试。");
                    image = new Bitmap(original);
                }
                var old = preview.Image;
                preview.Image = image;
                if (old != null) old.Dispose();
                selectedImage = Path.GetFullPath(path);
                fileName.Text = Path.GetFileName(path);
                dropHint.Visible = false;
                retryButton.Enabled = true;
                ResetResult();
                return true;
            }
            catch (Exception ex)
            {
                selectedImage = null;
                var old = preview.Image;
                preview.Image = null;
                if (old != null) old.Dispose();
                dropHint.Visible = true;
                fileName.Text = "PNG / JPG · 放入后自动查询";
                retryButton.Enabled = false;
                ResetResult();
                stateLabel.Text = "图片无法使用";
                detailBox.Text = ex.Message;
                ShowInputError("图片无法使用：" + ex.Message);
                return false;
            }
        }
        private async Task StartQueryAsync()
        {
            if (closing || closeRequested || activeCancellation != null || String.IsNullOrEmpty(selectedImage)) return;
            SearchOptions options;
            try { options = SnapshotOptions(); }
            catch (Exception ex) { ShowInputError(ex.Message); return; }
            string imagePath = selectedImage;
            ResetResult();
            activeCancellation = new CancellationTokenSource();
            var cancellation = activeCancellation;
            SetBusy(true);
            stateLabel.Text = options.TripType == "MultiCity" ? "正在逐段查询单程报价" : "正在识图并查询 Expedia";
            priceLabel.Text = "查询中…";
            progressLabel.Text = "正在启动查询，请保持联网…";
            detailBox.Text = "正在识别截图中的航班，并按左侧设置查询 Expedia。\n\n" + (options.TripType == "MultiCity" ? "各航段将分别查询。每段都是独立单程报价，不代表联程总价。" : "查询完成后，会核对日期、舱位、旅客人数及价格口径。") + "\n\n可以随时取消查询。";
            try
            {
                var result = await Task.Run(delegate { return QuoteBridge.Run(imagePath, options, delegate(string message) { SetProgress(message); }, cancellation.Token); }, cancellation.Token);
                if (!closing && !closeRequested && !IsDisposed && !cancellation.IsCancellationRequested) DisplayResult(result);
            }
            catch (OperationCanceledException)
            {
                if (!closing && !closeRequested && !IsDisposed) { ResetResult(); stateLabel.Text = "查询已取消"; progressLabel.Text = "可以重新查询或换一张截图。"; detailBox.Text = "本次查询已取消，未保留旧报价。"; }
            }
            catch (Exception ex)
            {
                if (!closing && !closeRequested && !IsDisposed) { ResetResult(); stateLabel.Text = "本次查询未完成"; priceLabel.Text = "未获得报价"; detailBox.Text = ex.Message + "\n\n请确认 Codex 已登录、Expedia 插件已启用，并保持联网后重试。"; progressLabel.Text = "没有显示未经验证的价格。"; }
            }
            finally
            {
                if (Object.ReferenceEquals(activeCancellation, cancellation)) activeCancellation = null;
                cancellation.Dispose();
                if (!IsDisposed) { if (closeRequested) Close(); else if (!closing) SetBusy(false); }
            }
        }
        private void SetProgress(string message)
        {
            if (closing || closeRequested || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((Action)delegate { if (!closing && !closeRequested && !IsDisposed) progressLabel.Text = message; }); }
            catch (InvalidOperationException) { }
        }
        private void SetBusy(bool busy)
        {
            chooseButton.Enabled = !busy;
            pasteButton.Enabled = !busy;
            retryButton.Enabled = !busy && !String.IsNullOrEmpty(selectedImage);
            cancelButton.Enabled = busy;
            foreach (var control in conditionControls) control.Enabled = !busy;
            progressBar.Visible = busy;
            progressBar.MarqueeAnimationSpeed = busy ? 25 : 0;
            if (!busy) UpdateTripControls();
        }
        private void ResetResult()
        {
            currentResult = null;
            bookingButton.Enabled = false;
            resultButton.Enabled = false;
            bookingSegmentInput.Items.Clear();
            SetBookingMode(false);
            stateLabel.Text = "等待查询";
            priceLabel.Text = "准备出发";
            priceCaption.Text = "Expedia 每人含税查询报价";
            totalLabel.Text = "";
            routeLabel.Text = "识别航班，匹配同样的行程";
            dateLabel.Text = "";
        }
        internal void DisplayResult(QuoteResult result)
        {
            if (result == null) throw new InvalidOperationException("没有收到查询结果。");
            currentResult = result;
            bool hasQuote = HasQuote(result);
            string party = result.Adults > 0 ? result.Adults + " 成人" + (result.Children > 0 ? " + " + result.Children + " 儿童（8岁）" : "") : result.Travelers + " 位旅客";
            dateLabel.Text = party + (String.IsNullOrWhiteSpace(result.CheckedAt) ? "" : "  ·  " + result.CheckedAt);
            var text = new StringBuilder();
            if (result.IsMultiCity)
            {
                priceLabel.Text = "分段报价";
                priceCaption.Text = "多程 · 各段分别查询独立单程价格";
                totalLabel.Text = "各段需单独确认，不是联程票总价。";
                stateLabel.Text = "多程查询结果";
                routeLabel.Text = String.IsNullOrWhiteSpace(result.Route) ? "多程 · 独立航段" : result.Route;
                var parts = result.Segments ?? new QuoteResult[0];
                bookingSegmentInput.Items.Clear();
                int firstAvailable = -1;
                for (int i = 0; i < parts.Length; i++)
                {
                    var part = parts[i];
                    bookingSegmentInput.Items.Add("第 " + (i + 1) + " 段 · " + (part == null || String.IsNullOrWhiteSpace(part.Route) ? "航段" : part.Route));
                    text.AppendLine("第 " + (i + 1) + " 段  " + (part == null ? "未取得结果" : part.Route));
                    if (part != null)
                    {
                        text.AppendLine(HasQuote(part) ? part.Currency + " " + part.PerPersonPrice + " / 人，含税" + (String.IsNullOrWhiteSpace(part.TotalPrice) ? "" : "  ·  全体 " + part.Currency + " " + part.TotalPrice) : "未取得可验证报价");
                        if (!String.IsNullOrWhiteSpace(part.Outbound)) text.AppendLine(part.Outbound);
                        if (part.Warnings != null) foreach (var warning in part.Warnings) if (!String.IsNullOrWhiteSpace(warning)) text.AppendLine("· " + warning);
                        if (firstAvailable < 0 && HasQuote(part) && SafeExpediaUrl(part.BookingUrl)) firstAvailable = i;
                    }
                    text.AppendLine();
                }
                SetBookingMode(true);
                if (parts.Length > 0) bookingSegmentInput.SelectedIndex = firstAvailable >= 0 ? firstAvailable : 0;
            }
            else
            {
                priceLabel.Text = hasQuote ? result.Currency + " " + result.PerPersonPrice : "未获得报价";
                stateLabel.Text = StatusText(result.Status, hasQuote);
                priceCaption.Text = hasQuote ? "平均每人含税查询报价 · 预订前需复核" : "没有可展示的 Expedia 已验证报价";
                totalLabel.Text = hasQuote && !String.IsNullOrWhiteSpace(result.TotalPrice) ? "全体旅客合计  " + result.Currency + " " + result.TotalPrice + "  ·  " + party : party;
                routeLabel.Text = String.IsNullOrWhiteSpace(result.Route) ? "行程信息待确认" : result.Route;
                SetBookingMode(false);
                if (!String.IsNullOrWhiteSpace(result.Outbound)) text.AppendLine("去程  " + result.Outbound).AppendLine();
                if (!String.IsNullOrWhiteSpace(result.Inbound)) text.AppendLine("回程  " + result.Inbound).AppendLine();
                if (!String.IsNullOrWhiteSpace(result.ScreenshotPrice))
                {
                    text.AppendLine("截图价格  " + (String.IsNullOrWhiteSpace(result.ScreenshotCurrency) ? "币种待确认 " : result.ScreenshotCurrency + " ") + result.ScreenshotPrice);
                    decimal screenshot, price;
                    string comparison = !String.IsNullOrWhiteSpace(result.TotalPrice) ? result.TotalPrice : result.Travelers == 1 ? result.PerPersonPrice : null;
                    if (result.ComparisonAllowed && hasQuote && String.Equals(result.Currency, result.ScreenshotCurrency, StringComparison.OrdinalIgnoreCase) && Decimal.TryParse(result.ScreenshotPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out screenshot) && Decimal.TryParse(comparison, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
                        text.AppendLine("与截图差额  " + result.Currency + " " + (price - screenshot).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + "（Expedia − 截图）");
                    text.AppendLine();
                }
            }
            if (!String.IsNullOrWhiteSpace(result.AppliedConditions)) text.AppendLine("本次查询条件\n" + result.AppliedConditions).AppendLine();
            AppendLines(text, "匹配详情", result.Details);
            AppendLines(text, "待确认事项", result.Warnings);
            text.AppendLine("价格可能随余位变化。请在 Expedia 预订页查看最终价格与费用。此程序不自动预订或支付。");
            detailBox.Text = text.ToString();
            resultButton.Enabled = !String.IsNullOrWhiteSpace(result.ResultPath) && File.Exists(result.ResultPath);
            UpdateBookingButton();
            progressLabel.Text = result.IsMultiCity ? "各段结果独立展示，可选择已成功的航段核对价格。" : hasQuote ? "已核对实际 Expedia 调用结果。" : "查询结束，请查看待确认事项。";
        }
        private static void AppendLines(StringBuilder text, string heading, string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            text.AppendLine(heading);
            foreach (string line in lines) if (!String.IsNullOrWhiteSpace(line)) text.AppendLine("· " + line);
            text.AppendLine();
        }
        private static bool HasQuote(QuoteResult result) { return result != null && result.Verified && !String.IsNullOrWhiteSpace(result.PerPersonPrice) && !String.IsNullOrWhiteSpace(result.Currency); }
        private static string StatusText(string status, bool quote)
        {
            if (status == "partial_match") return "找到对应航班 · 部分条件待确认";
            if (status == "matched" && quote) return "已匹配查询条件";
            if (status == "no_match") return "未找到符合条件的报价";
            if (status == "needs_input") return "需要补充行程信息";
            if (status == "unavailable") return "Expedia 查询暂不可用";
            return quote ? "已取得查询报价" : "本次查询未完成";
        }
        private void SetBookingMode(bool multi)
        {
            bookingSegmentInput.Visible = multi;
            bookingLayout.ColumnStyles[0].Width = multi ? 38 : 0;
            bookingLayout.ColumnStyles[1].Width = multi ? 40 : 65;
            bookingLayout.ColumnStyles[2].Width = multi ? 22 : 35;
            bookingButton.Text = multi ? "核对所选航段" : "到 Expedia 核对价格";
        }
        private QuoteResult SelectedBookingResult()
        {
            if (currentResult == null) return null;
            if (!currentResult.IsMultiCity) return currentResult;
            int index = bookingSegmentInput.SelectedIndex;
            return currentResult.Segments != null && index >= 0 && index < currentResult.Segments.Length ? currentResult.Segments[index] : null;
        }
        private void UpdateBookingButton() { var result = SelectedBookingResult(); bookingButton.Enabled = HasQuote(result) && SafeExpediaUrl(result.BookingUrl); }
        private static bool SafeExpediaUrl(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps && (String.Equals(uri.Host, "expedia.com", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".expedia.com", StringComparison.OrdinalIgnoreCase));
        }
        private void OpenBooking()
        {
            var result = SelectedBookingResult();
            if (!HasQuote(result) || !SafeExpediaUrl(result.BookingUrl)) return;
            try { Process.Start(new ProcessStartInfo(result.BookingUrl) { UseShellExecute = true }); }
            catch (Exception ex) { ShowInputError("无法打开浏览器：" + ex.Message); }
        }
        private void OpenResultFile()
        {
            if (currentResult == null || String.IsNullOrWhiteSpace(currentResult.ResultPath) || !File.Exists(currentResult.ResultPath)) return;
            try { Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + currentResult.ResultPath.Replace("\"", "") + "\"") { UseShellExecute = true }); }
            catch (Exception ex) { ShowInputError("无法打开结果位置：" + ex.Message); }
        }
        private void CancelQuery() { if (activeCancellation == null) return; cancelButton.Enabled = false; progressLabel.Text = "正在停止查询…"; activeCancellation.Cancel(); }
        private void ShowInputError(string message) { if (!closing && !closeRequested) MessageBox.Show(this, message, "截图查价助手", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (activeCancellation != null) { e.Cancel = true; closeRequested = true; CancelQuery(); progressLabel.Text = "正在停止查询，完成清理后关闭…"; return; }
            closing = true;
            var old = preview.Image;
            preview.Image = null;
            if (old != null) old.Dispose();
            foreach (string path in ownedTemporaryFiles) { try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }

    internal sealed class SegmentEditorForm : Form
    {
        private sealed class SegmentRow { internal TextBox Origin, Destination; internal DateTimePicker Date; internal Panel Panel; }
        private readonly List<SegmentRow> rows = new List<SegmentRow>();
        private readonly FlowLayoutPanel list;
        private readonly RoundedButton addButton;
        internal List<FlightSegmentInput> Value { get; private set; }
        internal SegmentEditorForm(List<FlightSegmentInput> existing)
        {
            Text = "多程 · 编辑独立航段";
            Font = new Font("Microsoft YaHei UI", 9.5F);
            ForeColor = UiTheme.Forest;
            BackColor = UiTheme.Canvas;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(680, 520);
            MinimumSize = new Size(680, 440);
            MaximizeBox = false;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 1, RowCount = 4 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.Controls.Add(new Label { Text = "每一段，都单独查清楚", Font = new Font(Font.FontFamily, 17F, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);
            root.Controls.Add(new Label { Text = "填写 2–6 段的三字机场代码和完整日期。\n每段是独立单程报价，不代表一张联程票的总价或联程保障。", ForeColor = UiTheme.Muted, Dock = DockStyle.Fill }, 0, 1);
            list = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0) };
            root.Controls.Add(list, 0, 2);
            var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            addButton = new RoundedButton { Text = "+ 添加一段", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 0) };
            var cancel = new RoundedButton { Text = "取消", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 0), DialogResult = DialogResult.Cancel };
            var save = new RoundedButton { Text = "使用这些航段", Primary = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            buttons.Controls.Add(addButton, 0, 0);
            buttons.Controls.Add(cancel, 1, 0);
            buttons.Controls.Add(save, 2, 0);
            root.Controls.Add(buttons, 0, 3);
            Controls.Add(root);
            CancelButton = cancel;
            addButton.Click += delegate { AddRow(null); };
            save.Click += delegate { SaveSegments(); };
            list.Resize += delegate { foreach (var row in rows) row.Panel.Width = Math.Max(560, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 5); };
            if (existing != null) foreach (var segment in existing) AddRow(segment);
            while (rows.Count < 2) AddRow(null);
        }
        private void AddRow(FlightSegmentInput input)
        {
            if (rows.Count >= 6) return;
            var row = new SegmentRow();
            row.Panel = new Panel { Width = Math.Max(560, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 5), Height = 70, BackColor = UiTheme.Paper, Margin = new Padding(0, 0, 0, 10) };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 8, 6), ColumnCount = 4, RowCount = 2, BackColor = UiTheme.Paper };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.Controls.Add(new Label { Text = "出发机场", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted }, 0, 0);
            grid.Controls.Add(new Label { Text = "到达机场", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted }, 1, 0);
            grid.Controls.Add(new Label { Text = "出发日期", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted }, 2, 0);
            row.Origin = new TextBox { Dock = DockStyle.Fill, MaxLength = 3, CharacterCasing = CharacterCasing.Upper, Text = input == null ? "" : input.Origin };
            row.Destination = new TextBox { Dock = DockStyle.Fill, MaxLength = 3, CharacterCasing = CharacterCasing.Upper, Text = input == null ? "" : input.Destination };
            row.Date = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", MinDate = new DateTime(2020, 1, 1), MaxDate = new DateTime(2100, 12, 31), Value = UiTheme.Today.AddDays(rows.Count + 1) };
            DateTime date;
            if (input != null && DateTime.TryParseExact(input.DepartureDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) row.Date.Value = date;
            var remove = new RoundedButton { Text = "删除", Dock = DockStyle.Fill, Margin = new Padding(7, 0, 0, 0) };
            remove.Click += delegate { if (rows.Count <= 2) { MessageBox.Show(this, "多程至少需要 2 段。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; } rows.Remove(row); list.Controls.Remove(row.Panel); row.Panel.Dispose(); addButton.Enabled = rows.Count < 6; };
            grid.Controls.Add(row.Origin, 0, 1);
            grid.Controls.Add(row.Destination, 1, 1);
            grid.Controls.Add(row.Date, 2, 1);
            grid.Controls.Add(remove, 3, 1);
            row.Panel.Controls.Add(grid);
            rows.Add(row);
            list.Controls.Add(row.Panel);
            addButton.Enabled = rows.Count < 6;
        }
        private void SaveSegments()
        {
            var value = new List<FlightSegmentInput>();
            DateTime? lastDate = null;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                string origin = row.Origin.Text.Trim().ToUpperInvariant(), destination = row.Destination.Text.Trim().ToUpperInvariant();
                string error = !Regex.IsMatch(origin, "^[A-Z]{3}$") || !Regex.IsMatch(destination, "^[A-Z]{3}$") ? "请填写三字机场代码，例如 TPE、CGO。" : origin == destination ? "出发和到达机场不能相同。" : row.Date.Value.Date < UiTheme.Today ? "日期不能早于今天。" : lastDate.HasValue && row.Date.Value.Date < lastDate.Value ? "日期不能早于前一航段。" : null;
                if (error != null) { MessageBox.Show(this, "第 " + (i + 1) + " 段：" + error, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                value.Add(new FlightSegmentInput { Origin = origin, Destination = destination, DepartureDate = row.Date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
                lastDate = row.Date.Value.Date;
            }
            Value = value;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
