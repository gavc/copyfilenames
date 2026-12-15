using System.Diagnostics;

namespace CopyFileNames
{
    internal static class Program
    {
        private const string NoNamesMessage = "No file or folder names could be read. The clipboard was not changed.";
        private const string ClipboardUnavailableMessage = "The clipboard is unavailable. Please try again.";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length == 0)
            {
                // No arguments: Show the Help/About GUI
                ShowHelpGui();
            }
            else
            {
                // Has arguments: Run context menu logic
                RunClipboardLogic(args);
            }
        }

        private static void ShowHelpGui()
        {
            using Form helpForm = new Form
            {
                Text = "Copy File Names - Help & About",
                ClientSize = new Size(430, 415),
                AutoScaleMode = AutoScaleMode.Font,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterScreen,
                BackColor = Color.White,
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application
            };

            var ver = typeof(Program).Assembly.GetName().Version;
            string versionStr = ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v1.0";
            Label titleLabel = new Label
            {
                Text = $"Copy File Names {versionStr}",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Location = new Point(20, 20),
                AutoSize = true,
                ForeColor = Color.FromArgb(0, 120, 215)
            };

            Label descLabel = new Label
            {
                Text = "Choose a folder to copy its file and subfolder names.",
                Font = new Font("Segoe UI", 10),
                Location = new Point(22, 55),
                Size = new Size(400, 20)
            };

            Button chooseFolderButton = new Button
            {
                Text = "&Choose Folder...",
                Location = new Point(20, 84),
                Size = new Size(148, 32),
                TabIndex = 0
            };
            Label copyStatus = new Label
            {
                Location = new Point(22, 126),
                Size = new Size(388, 52)
            };
            chooseFolderButton.Click += async (s, e) =>
            {
                using var picker = new FolderBrowserDialog
                {
                    Description = "Choose a folder to copy its tree",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = false
                };
                if (picker.ShowDialog(helpForm) != DialogResult.OK)
                    return;

                string path = picker.SelectedPath;
                chooseFolderButton.Enabled = false;
                copyStatus.Text = "Reading folder names...";
                try
                {
                    var collector = new NameCollector();
                    string result = await Task.Run(() => collector.Collect([path], recursive: true));
                    if (helpForm.IsDisposed)
                        return;

                    copyStatus.Text = TryCopyNames(result, collector.NameCount, out string error)
                        ? GetCopyMessage(collector, isRecursive: true)
                        : error;
                }
                finally
                {
                    if (!helpForm.IsDisposed)
                        chooseFolderButton.Enabled = true;
                }
            };

            GroupBox usageGroup = new GroupBox
            {
                Text = "How to Use",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(20, 185),
                Size = new Size(390, 170)
            };

            Label usageText = new Label
            {
                Text = "Right-click a folder and choose Copy Folder Tree to copy its files and subfolders, or Copy Folder Name for just its name.\n\n" +
                       "On Windows 11, first choose Show more options. For a file, choose Copy File Name(s).\n\n" +
                       "CLI: CopyFileNames.exe [-r|--recursive|/r] <paths...>",
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                Location = new Point(10, 25),
                Size = new Size(370, 140)
            };
            usageGroup.Controls.Add(usageText);

            LinkLabel githubLink = new LinkLabel
            {
                Text = "github.com/gavc",
                Location = new Point(20, 377),
                TabIndex = 1,
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            };
            githubLink.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo("https://github.com/gavc") { UseShellExecute = true });

            Button closeButton = new Button
            {
                Text = "Close",
                Location = new Point(335, 370),
                Size = new Size(75, 30),
                TabIndex = 2,
                Font = new Font("Segoe UI", 9)
            };
            closeButton.Click += (s, e) => helpForm.Close();

            helpForm.Controls.AddRange(new Control[] { titleLabel, descLabel, chooseFolderButton, copyStatus, usageGroup, githubLink, closeButton });
            helpForm.AcceptButton = chooseFolderButton;
            helpForm.CancelButton = closeButton;

            Application.Run(helpForm);
        }

        private static void RunClipboardLogic(string[] args)
        {
            var paths = new List<string>();
            bool recursive = false;

            foreach (string arg in args)
            {
                if (IsRecursiveFlag(arg))
                    recursive = true;
                else
                    paths.Add(arg);
            }

            if (paths.Count == 0)
            {
                ShowHelpGui();
                return;
            }

            var collector = new NameCollector();
            string result = collector.Collect(paths, recursive);
            if (TryCopyNames(result, collector.NameCount, out string error))
                ShowNotification(GetCopyMessage(collector, recursive), collector.UnavailableCount > 0 || collector.WasTruncated);
            else
                MessageBox.Show(error, "Copy File Names", MessageBoxButtons.OK,
                    collector.NameCount == 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }

        private static bool TryCopyNames(string result, int nameCount, out string error)
        {
            if (nameCount == 0)
            {
                error = NoNamesMessage;
                return false;
            }

            try
            {
                SetClipboardTextWithRetry(result);
                error = "";
                return true;
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                error = ClipboardUnavailableMessage;
                return false;
            }
        }

        private static bool IsRecursiveFlag(string arg)
        {
            return string.Equals(arg, "-r", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--recursive", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "/r", StringComparison.OrdinalIgnoreCase);
        }

        private static void SetClipboardTextWithRetry(string text, int retries = 3)
        {
            for (int i = 0; i < retries; i++)
            {
                try
                {
                    Clipboard.SetText(text);
                    return;
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    if (i == retries - 1) throw;
                    System.Threading.Thread.Sleep(100);
                }
            }
        }

        private static string GetCopyMessage(NameCollector collector, bool isRecursive)
        {
            string mode = isRecursive ? " (Recursive)" : "";
            string message = collector.NameCount == 1
                ? $"1 name copied to clipboard{mode}."
                : $"{collector.NameCount} names copied to clipboard{mode}.";

            if (collector.UnavailableCount > 0)
                message += $" Unavailable items or listings: {collector.UnavailableCount}.";
            if (collector.WasTruncated)
                message += " Partial results: traversal or output limit reached.";

            return message;
        }

        private static void ShowNotification(string message, bool partial)
        {
            using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using (var notifyIcon = new NotifyIcon())
            {
                notifyIcon.Icon = icon ?? SystemIcons.Information;
                notifyIcon.Text = "Copy File Names";
                notifyIcon.Visible = true;
                notifyIcon.ShowBalloonTip(3000, "Copy File Names", message,
                    partial ? ToolTipIcon.Warning : ToolTipIcon.Info);

                // Keep the process alive long enough for the OS to display the balloon.
                // The timeout passed to ShowBalloonTip is advisory only (OS controls display time).
                System.Threading.Thread.Sleep(2000);
            }
        }
    }
}
