using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ExpediaShot
{
    internal sealed class MainForm : Form
    {
        private static readonly Color Ink = Color.FromArgb(23, 39, 64);
        private static readonly Color Muted = Color.FromArgb(97, 112, 136);
        private static readonly Color Blue = Color.FromArgb(37, 99, 235);
        private static readonly Color Canvas = Color.FromArgb(244, 246, 251);
        private readonly PictureBox preview;
        private readonly Label dropHint;
        private readonly Label fileName;
        private readonly Label stateLabel;
        private readonly Label priceLabel;
        private readonly Label priceCaption;
        private readonly Label routeLabel;
        private readonly Label dateLabel;
        private readonly TextBox detailBox;
        private readonly NumericUpDown yearInput;
        private readonly ComboBox currencyInput;
        private readonly Button chooseButton;
        private readonly Button pasteButton;
        private readonly Button retryButton;
        private readonly Button cancelButton;
        private readonly Button bookingButton;
        private readonly Button resultButton;
        private readonly ProgressBar progressBar;
        private readonly Label progressLabel;
        private readonly List<string> ownedTemporaryFiles = new List<string>();
        private CancellationTokenSource activeCancellation;
        private string selectedImage;
        private QuoteResult currentResult;
        private bool closing;
        private bool closeRequested;

        public MainForm()
        {
            Text = "截图查价助手";
            Font = new Font("Microsoft YaHei UI", 10F);
            ForeColor = Ink;
            BackColor = Canvas;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1120, 760);
            MinimumSize = new Size(1000, 690);
            AutoScaleMode = AutoScaleMode.Dpi;
            AllowDrop = true;
            KeyPreview = true;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 18), ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
            Controls.Add(root);

            var heading = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            heading.Controls.Add(new Label { Text = "截图查价助手", Font = new Font(Font.FontFamily, 23F, FontStyle.Bold), AutoSize = true, Location = new Point(0, 0), ForeColor = Ink });
            heading.Controls.Add(new Label { Text = "通过已连接的 Expedia 查询 · 拖入截图即可开始", AutoSize = true, Location = new Point(2, 48), ForeColor = Muted, Font = new Font(Font.FontFamily, 10F) });
            root.Controls.Add(heading, 0, 0);

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 345));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(content, 0, 1);

            var left = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18), Margin = new Padding(0, 0, 18, 0), ColumnCount = 1, RowCount = 8 };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
            left.Controls.Add(new Label { Text = "1  放入报价截图", Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 11F, FontStyle.Bold), Margin = new Padding(0) }, 0, 0);

            var imagePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(246, 248, 253), Margin = new Padding(0, 6, 0, 0), BorderStyle = BorderStyle.FixedSingle, AllowDrop = true };
            preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(246, 248, 253), AllowDrop = true, Padding = new Padding(8) };
            dropHint = new Label { Text = "将截图拖到这里\n\n或按 Ctrl + V 粘贴\n支持 PNG / JPG", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, BackColor = Color.FromArgb(246, 248, 253), AllowDrop = true, Font = new Font(Font.FontFamily, 11F) };
            imagePanel.Controls.Add(preview);
            imagePanel.Controls.Add(dropHint);
            left.Controls.Add(imagePanel, 0, 1);
            fileName = new Label { Text = "尚未选择图片", Dock = DockStyle.Fill, ForeColor = Muted, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0) };
            left.Controls.Add(fileName, 0, 2);

            var inputButtons = TwoColumns();
            chooseButton = MakeButton("选择截图", false);
            pasteButton = MakeButton("粘贴截图", false);
            inputButtons.Controls.Add(chooseButton, 0, 0);
            inputButtons.Controls.Add(pasteButton, 1, 0);
            left.Controls.Add(inputButtons, 0, 3);

            var optionLabels = TwoColumns();
            optionLabels.Controls.Add(new Label { Text = "出行年份", Dock = DockStyle.Fill, ForeColor = Muted, TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(0, 0, 0, 4) }, 0, 0);
            optionLabels.Controls.Add(new Label { Text = "截图价格币种", Dock = DockStyle.Fill, ForeColor = Muted, TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(6, 0, 0, 4) }, 1, 0);
            left.Controls.Add(optionLabels, 0, 4);
            var options = TwoColumns();
            yearInput = new NumericUpDown { Minimum = 0, Maximum = 2100, Value = 0, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), ThousandsSeparator = false };
            currencyInput = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
            currencyInput.Items.AddRange(new object[] { "未知", "USD", "CNY", "TWD", "HKD", "EUR", "GBP", "JPY", "AUD", "CAD", "SGD" });
            currencyInput.SelectedIndex = 0;
            options.Controls.Add(yearInput, 0, 0);
            options.Controls.Add(currencyInput, 1, 0);
            left.Controls.Add(options, 0, 5);
            left.Controls.Add(new Label { Text = "年份填 0：按截图或最近未来日期。\n币种不明确时保留“未知”。", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font(Font.FontFamily, 8.8F), Margin = new Padding(0, 1, 0, 0) }, 0, 6);

            var runButtons = TwoColumns();
            retryButton = MakeButton("重新查询", true);
            retryButton.Enabled = false;
            cancelButton = MakeButton("取消", false);
            cancelButton.Enabled = false;
            runButtons.Controls.Add(retryButton, 0, 0);
            runButtons.Controls.Add(cancelButton, 1, 0);
            left.Controls.Add(runButtons, 0, 7);
            content.Controls.Add(left, 0, 0);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(24, 18, 24, 18), Margin = new Padding(0), ColumnCount = 1, RowCount = 8 };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            stateLabel = new Label { Text = "2  查看匹配结果", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font(Font.FontFamily, 11F, FontStyle.Bold), Margin = new Padding(0) };
            priceLabel = new Label { Text = "待查询", Dock = DockStyle.Fill, ForeColor = Ink, Font = new Font("Segoe UI", 30F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0) };
            priceCaption = new Label { Text = "Expedia 每人含税查询报价", Dock = DockStyle.Fill, ForeColor = Muted, Margin = new Padding(0) };
            routeLabel = new Label { Text = "行程信息将在识别后显示", Dock = DockStyle.Fill, ForeColor = Ink, Font = new Font(Font.FontFamily, 13F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0) };
            dateLabel = new Label { Text = "", Dock = DockStyle.Fill, ForeColor = Muted, AutoEllipsis = true, Margin = new Padding(0) };
            detailBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = Ink, Font = new Font(Font.FontFamily, 10F), ScrollBars = ScrollBars.Vertical, Margin = new Padding(0, 6, 0, 10), Text = "拖入截图后，程序会识别航班并查询 Expedia。\r\n\r\n会核对日期、航班、起降时间、舱等与人数。信息不完整的项目会单独标出。\r\n\r\n这里只展示查询报价，最终价格和费用请在预订页确认。" };
            progressLabel = new Label { Text = "准备就绪", Dock = DockStyle.Fill, ForeColor = Muted, AutoEllipsis = true, Margin = new Padding(0) };
            var resultButtons = TwoColumns();
            bookingButton = MakeButton("到 Expedia 核对价格", true);
            bookingButton.Enabled = false;
            resultButton = MakeButton("查看结果文件", false);
            resultButton.Enabled = false;
            resultButtons.Controls.Add(bookingButton, 0, 0);
            resultButtons.Controls.Add(resultButton, 1, 0);
            right.Controls.Add(stateLabel, 0, 0);
            right.Controls.Add(priceLabel, 0, 1);
            right.Controls.Add(priceCaption, 0, 2);
            right.Controls.Add(routeLabel, 0, 3);
            right.Controls.Add(dateLabel, 0, 4);
            right.Controls.Add(detailBox, 0, 5);
            right.Controls.Add(progressLabel, 0, 6);
            right.Controls.Add(resultButtons, 0, 7);
            content.Controls.Add(right, 1, 0);

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0), ColumnCount = 2, RowCount = 1 };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            footer.Controls.Add(new Label { Text = "使用本机已登录的 Codex · 图片将交给模型识别，行程条件交给 Expedia 查询 · 不自动预订", ForeColor = Muted, Font = new Font(Font.FontFamily, 8.5F), Dock = DockStyle.Fill, Margin = new Padding(0), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            progressBar = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 0, Visible = false, Margin = new Padding(10, 8, 0, 8) };
            footer.Controls.Add(progressBar, 1, 0);
            root.Controls.Add(footer, 0, 2);

            chooseButton.Click += delegate { ChooseImage(); };
            pasteButton.Click += delegate { PasteImage(); };
            retryButton.Click += async delegate { await StartQueryAsync(); };
            cancelButton.Click += delegate { CancelQuery(); };
            bookingButton.Click += delegate { OpenBooking(); };
            resultButton.Click += delegate { OpenResultFile(); };
            AttachDrop(this);
            AttachDrop(imagePanel);
            AttachDrop(preview);
            AttachDrop(dropHint);
            FormClosing += OnClosing;
        }

        private static TableLayoutPanel TwoColumns()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            return panel;
        }

        private Button MakeButton(string text, bool primary)
        {
            var button = new Button { Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = primary ? Blue : Color.White, ForeColor = primary ? Color.White : Ink, Cursor = Cursors.Hand, Margin = new Padding(0, 4, 6, 4), Font = new Font(Font.FontFamily, 9.5F), UseVisualStyleBackColor = false };
            button.FlatAppearance.BorderColor = primary ? Blue : Color.FromArgb(212, 221, 235);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(30, 80, 210) : Color.FromArgb(239, 244, 253);
            return button;
        }

        private void AttachDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += delegate(object sender, DragEventArgs e)
            {
                e.Effect = activeCancellation == null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            control.DragDrop += async delegate(object sender, DragEventArgs e)
            {
                if (activeCancellation != null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths == null || paths.Length != 1)
                {
                    ShowInputError("请每次放入一张 PNG 或 JPG 截图。");
                    return;
                }
                if (LoadImage(paths[0])) await StartQueryAsync();
            };
        }

        private async void ChooseImage()
        {
            if (activeCancellation != null) return;
            using (var dialog = new OpenFileDialog { Title = "选择报价截图", Filter = "截图 (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg", CheckFileExists = true, Multiselect = false })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && LoadImage(dialog.FileName)) await StartQueryAsync();
            }
        }

        private async void PasteImage()
        {
            if (activeCancellation != null) return;
            try
            {
                if (!Clipboard.ContainsImage())
                {
                    ShowInputError("剪贴板里没有图片，请先复制截图。");
                    return;
                }
                using (var image = Clipboard.GetImage())
                {
                    if (image == null) throw new InvalidOperationException("无法读取剪贴板中的图片。");
                    string folder = Path.Combine(Path.GetTempPath(), "ExpediaShot-input");
                    Directory.CreateDirectory(folder);
                    string path = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".png");
                    image.Save(path, ImageFormat.Png);
                    ownedTemporaryFiles.Add(path);
                    if (LoadImage(path))
                    {
                        fileName.Text = "剪贴板截图";
                        await StartQueryAsync();
                    }
                }
            }
            catch (Exception ex) { ShowInputError("无法粘贴图片：" + ex.Message); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.V)) { PasteImage(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool LoadImage(string path)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) throw new ArgumentException("请选择存在的图片文件，不能选择文件夹。");
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (extension != ".png" && extension != ".jpg" && extension != ".jpeg") throw new ArgumentException("目前支持 PNG 或 JPG 截图。");
                if (new FileInfo(path).Length > 20L * 1024 * 1024) throw new ArgumentException("图片不能超过 20 MB。");
                Image newPreview;
                using (var fileImage = Image.FromFile(path))
                {
                    if ((long)fileImage.Width * fileImage.Height > 40000000L) throw new ArgumentException("图片像素过大，请缩小后再试。");
                    newPreview = new Bitmap(fileImage);
                }
                var previous = preview.Image;
                preview.Image = newPreview;
                if (previous != null) previous.Dispose();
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
                var previous = preview.Image;
                preview.Image = null;
                if (previous != null) previous.Dispose();
                dropHint.Visible = true;
                fileName.Text = "尚未选择图片";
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
            int year = Decimal.ToInt32(yearInput.Value);
            if (year != 0 && year < 2020) { ShowInputError("年份请填 0（自动）或 2020 至 2100 之间的年份。"); return; }
            string currency = currencyInput.SelectedIndex == 0 ? "" : Convert.ToString(currencyInput.SelectedItem, CultureInfo.InvariantCulture);
            string imagePath = selectedImage;
            ResetResult();
            activeCancellation = new CancellationTokenSource();
            var cancellation = activeCancellation;
            SetBusy(true);
            stateLabel.Text = "正在识别截图并查询 Expedia";
            priceLabel.Text = "查询中…";
            priceLabel.ForeColor = Muted;
            progressLabel.Text = "正在启动查询，通常需要一些时间…";
            detailBox.Text = "正在识别截图中的航班、日期、舱等和人数，并向 Expedia 查询对应报价。\n\n首次查询可能较慢，请保持联网。";
            try
            {
                QuoteResult result = await Task.Run(delegate
                {
                    return QuoteBridge.Run(imagePath, year, currency, delegate(string message) { SetProgress(message); }, cancellation.Token);
                }, cancellation.Token);
                if (!closing && !closeRequested && !IsDisposed && !cancellation.IsCancellationRequested) DisplayResult(result);
            }
            catch (OperationCanceledException)
            {
                if (!closing && !closeRequested && !IsDisposed)
                {
                    ResetResult();
                    stateLabel.Text = "查询已取消";
                    progressLabel.Text = "可以重新查询或换一张截图。";
                    detailBox.Text = "本次查询已取消，没有保留上次报价。";
                }
            }
            catch (Exception ex)
            {
                if (!closing && !closeRequested && !IsDisposed)
                {
                    ResetResult();
                    stateLabel.Text = "本次查询未完成";
                    stateLabel.ForeColor = Color.FromArgb(170, 76, 32);
                    priceLabel.Text = "未获得报价";
                    detailBox.Text = ex.Message + "\n\n请确认本机 Codex 已登录、Expedia 插件已启用，并保持联网后重新查询。";
                    progressLabel.Text = "没有显示未经验证的价格。";
                }
            }
            finally
            {
                if (Object.ReferenceEquals(activeCancellation, cancellation)) activeCancellation = null;
                cancellation.Dispose();
                if (!IsDisposed)
                {
                    if (closeRequested) Close();
                    else if (!closing) SetBusy(false);
                }
            }
        }

        private void SetProgress(string message)
        {
            if (closing || closeRequested || IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate { if (!closing && !closeRequested && !IsDisposed) progressLabel.Text = message; });
            }
            catch (InvalidOperationException) { }
        }

        private void SetBusy(bool busy)
        {
            chooseButton.Enabled = !busy;
            pasteButton.Enabled = !busy;
            retryButton.Enabled = !busy && !String.IsNullOrEmpty(selectedImage);
            cancelButton.Enabled = busy;
            yearInput.Enabled = !busy;
            currencyInput.Enabled = !busy;
            progressBar.Visible = busy;
            progressBar.MarqueeAnimationSpeed = busy ? 25 : 0;
        }

        private void ResetResult()
        {
            currentResult = null;
            bookingButton.Enabled = false;
            resultButton.Enabled = false;
            stateLabel.Text = "2  查看匹配结果";
            stateLabel.ForeColor = Muted;
            priceLabel.Text = "待查询";
            priceLabel.ForeColor = Ink;
            priceCaption.Text = "Expedia 每人含税查询报价";
            routeLabel.Text = "行程信息将在识别后显示";
            dateLabel.Text = "";
        }

        internal void DisplayResult(QuoteResult result)
        {
            if (result == null) throw new InvalidOperationException("没有收到查询结果。");
            currentResult = result;
            bool hasQuote = result.Verified && !String.IsNullOrWhiteSpace(result.PerPersonPrice) && !String.IsNullOrWhiteSpace(result.Currency);
            priceLabel.Text = hasQuote ? result.Currency + " " + result.PerPersonPrice : "未获得报价";
            priceLabel.ForeColor = hasQuote ? Blue : Ink;
            stateLabel.Text = StatusText(result.Status, hasQuote);
            stateLabel.ForeColor = hasQuote ? Color.FromArgb(23, 117, 82) : Color.FromArgb(170, 76, 32);
            priceCaption.Text = hasQuote ? "每人含税查询报价 · 预订前需复核" : "没有可展示的 Expedia 已验证报价";
            routeLabel.Text = String.IsNullOrWhiteSpace(result.Route) ? "未识别到完整行程" : result.Route;
            dateLabel.Text = (result.Travelers > 0 ? result.Travelers.ToString(CultureInfo.InvariantCulture) + " 位旅客" : "人数待确认") + (String.IsNullOrWhiteSpace(result.CheckedAt) ? "" : "  ·  查询于 " + result.CheckedAt);
            var text = new StringBuilder();
            if (!String.IsNullOrWhiteSpace(result.Outbound)) text.AppendLine("去程  " + result.Outbound).AppendLine();
            if (!String.IsNullOrWhiteSpace(result.Inbound)) text.AppendLine("回程  " + result.Inbound).AppendLine();
            if (!String.IsNullOrWhiteSpace(result.ScreenshotPrice))
            {
                text.AppendLine("截图价格  " + (String.IsNullOrWhiteSpace(result.ScreenshotCurrency) ? "币种待确认 " : result.ScreenshotCurrency + " ") + result.ScreenshotPrice);
                decimal sourceAmount, quoteAmount;
                if (hasQuote && result.Travelers == 1 && String.Equals(result.ScreenshotCurrency, result.Currency, StringComparison.OrdinalIgnoreCase) && Decimal.TryParse(result.ScreenshotPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out sourceAmount) && Decimal.TryParse(result.PerPersonPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out quoteAmount))
                {
                    decimal difference = quoteAmount - sourceAmount;
                    text.AppendLine("与截图差额  " + result.Currency + " " + difference.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + "（Expedia − 截图）");
                }
                text.AppendLine();
            }
            if (result.Details != null && result.Details.Length > 0)
            {
                text.AppendLine("匹配详情");
                foreach (string line in result.Details) if (!String.IsNullOrWhiteSpace(line)) text.AppendLine("• " + line);
                text.AppendLine();
            }
            if (result.Warnings != null && result.Warnings.Length > 0)
            {
                text.AppendLine("待确认事项");
                foreach (string line in result.Warnings) if (!String.IsNullOrWhiteSpace(line)) text.AppendLine("• " + line);
                text.AppendLine();
            }
            text.AppendLine("价格可能随余位变化。请在 Expedia 预订页查看最终价格及费用。此程序不自动预订或支付。");
            detailBox.Text = text.ToString();
            bookingButton.Enabled = hasQuote && SafeExpediaUrl(result.BookingUrl);
            resultButton.Enabled = !String.IsNullOrWhiteSpace(result.ResultPath) && File.Exists(result.ResultPath);
            progressLabel.Text = hasQuote ? "已核对实际 Expedia 调用结果。" : "查询结束，详见待确认事项。";
        }

        private static string StatusText(string status, bool hasQuote)
        {
            if (status == "partial_match") return "找到对应航班 · 部分条件待确认";
            if (status == "matched" && hasQuote) return "已匹配截图行程";
            if (status == "no_match") return "未找到符合条件的报价";
            if (status == "needs_input") return "需要补充截图信息";
            if (status == "unavailable") return "Expedia 查询暂不可用";
            return hasQuote ? "已取得查询报价" : "本次查询未完成";
        }

        private static bool SafeExpediaUrl(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps && (String.Equals(uri.Host, "expedia.com", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".expedia.com", StringComparison.OrdinalIgnoreCase));
        }

        private void OpenBooking()
        {
            if (currentResult == null || !currentResult.Verified || !SafeExpediaUrl(currentResult.BookingUrl)) return;
            try { Process.Start(new ProcessStartInfo(currentResult.BookingUrl) { UseShellExecute = true }); }
            catch (Exception ex) { ShowInputError("无法打开浏览器：" + ex.Message); }
        }

        private void OpenResultFile()
        {
            if (currentResult == null || String.IsNullOrWhiteSpace(currentResult.ResultPath) || !File.Exists(currentResult.ResultPath)) return;
            try { Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + currentResult.ResultPath.Replace("\"", "") + "\"") { UseShellExecute = true }); }
            catch (Exception ex) { ShowInputError("无法打开结果位置：" + ex.Message); }
        }

        private void CancelQuery()
        {
            if (activeCancellation == null) return;
            cancelButton.Enabled = false;
            progressLabel.Text = "正在停止本次查询…";
            activeCancellation.Cancel();
        }

        private void ShowInputError(string message)
        {
            if (!closing) MessageBox.Show(this, message, "截图查价助手", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (activeCancellation != null)
            {
                e.Cancel = true;
                closeRequested = true;
                CancelQuery();
                progressLabel.Text = "正在停止查询，完成清理后关闭…";
                return;
            }
            closing = true;
            var previous = preview.Image;
            preview.Image = null;
            if (previous != null) previous.Dispose();
            foreach (string path in ownedTemporaryFiles)
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
