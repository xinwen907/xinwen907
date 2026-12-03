using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ExpediaShot
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                Console.InputEncoding = new UTF8Encoding(false);
            }
            catch { }

            try
            {
                if (args.Length > 0 && args[0] == "--verify")
                {
                    if (args.Length != 3) throw new ArgumentException("用法：--verify result.json events.jsonl");
                    WriteJson(QuoteBridge.VerifyFiles(args[1], args[2]));
                    return 0;
                }

                if (args.Length > 0 && args[0] == "--run")
                {
                    if (args.Length < 2 || args.Length > 4) throw new ArgumentException("用法：--run image.png [year] [currency]");
                    int year = 0;
                    if (args.Length > 2 && (!Int32.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out year) || (year != 0 && (year < 2020 || year > 2100))))
                        throw new ArgumentException("年份须为0（自动）或2020至2100之间的年份。");
                    string currency = args.Length > 3 ? args[3] : "";
                    using (var cancellation = new CancellationTokenSource())
                    {
                        Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e)
                        {
                            e.Cancel = true;
                            cancellation.Cancel();
                        };
                        var result = QuoteBridge.Run(args[1], year, currency, delegate(string message) { WriteUtf8(Console.OpenStandardError(), message); }, cancellation.Token);
                        WriteJson(result);
                    }
                    return 0;
                }

                if (args.Length > 0 && args[0] == "--run-options")
                {
                    if (args.Length != 3) throw new ArgumentException("用法：--run-options image.png options.json");
                    var serializer = new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 };
                    var options = serializer.Deserialize<SearchOptions>(File.ReadAllText(args[2], Encoding.UTF8));
                    if (options == null) throw new ArgumentException("查询条件文件为空。");
                    using (var cancellation = new CancellationTokenSource())
                    {
                        Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e) { e.Cancel = true; cancellation.Cancel(); };
                        var result = QuoteBridge.Run(args[1], options, delegate(string message) { WriteUtf8(Console.OpenStandardError(), message); }, cancellation.Token);
                        WriteJson(result);
                    }
                    return 0;
                }

                bool preview = args.Length > 0 && args[0] == "--preview";
                if (preview && (args.Length < 2 || args.Length > 3)) throw new ArgumentException("用法：--preview preview.png [verified-result.json]");
                bool smoke = args.Length == 1 && args[0] == "--smoke";
                if (args.Length != 0 && !smoke && !preview) throw new ArgumentException("未知参数。");
                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var form = new MainForm())
                {
                    if (preview)
                    {
                        form.ShowInTaskbar = false;
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new Point(-32000, -32000);
                        form.Opacity = 0;
                        form.Show();
                        if (args.Length == 3)
                        {
                            var serializer = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
                            var result = serializer.Deserialize<QuoteResult>(File.ReadAllText(args[2], Encoding.UTF8));
                            form.DisplayResult(result);
                        }
                        form.PerformLayout();
                        Application.DoEvents();
                        string outputPath = Path.GetFullPath(args[1]);
                        string directory = Path.GetDirectoryName(outputPath);
                        if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                        using (var bitmap = new Bitmap(form.Width, form.Height))
                        {
                            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
                            bitmap.Save(outputPath, ImageFormat.Png);
                        }
                        form.Close();
                        WriteJson(new Dictionary<string, object> { { "preview", outputPath } });
                        return 0;
                    }
                    if (smoke)
                    {
                        var timer = new System.Windows.Forms.Timer();
                        timer.Interval = 2000;
                        timer.Tick += delegate { timer.Stop(); timer.Dispose(); form.Close(); };
                        form.Shown += delegate { timer.Start(); };
                    }
                    Application.Run(form);
                }
                return 0;
            }
            catch (OperationCanceledException)
            {
                WriteJson(new Dictionary<string, object> { { "status", "cancelled" }, { "message", "查询已取消。" } });
                return 2;
            }
            catch (Exception ex)
            {
                if (args.Length == 0)
                    MessageBox.Show("程序无法启动：" + ex.Message, "截图查价助手", MessageBoxButtons.OK, MessageBoxIcon.Error);
                else
                    WriteJson(new Dictionary<string, object> { { "status", "error" }, { "message", ex.Message } });
                return 1;
            }
        }

        private static void WriteJson(object value)
        {
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 8 * 1024 * 1024;
            WriteUtf8(Console.OpenStandardOutput(), serializer.Serialize(value));
        }

        private static void WriteUtf8(Stream stream, string text)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(text + Environment.NewLine);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush();
        }
    }
}
