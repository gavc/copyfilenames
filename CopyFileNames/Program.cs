using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;

namespace CopyFileNames
{
    internal static class Program
    {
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
            Form helpForm = new Form
            {
                Text = "Copy File Names - Help & About",
                Size = new Size(450, 350),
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
                Text = "A lightweight utility to copy file names to your clipboard.",
                Font = new Font("Segoe UI", 10),
                Location = new Point(22, 55),
                Size = new Size(400, 20)
            };

            GroupBox usageGroup = new GroupBox
            {
                Text = "How to Use",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(20, 90),
                Size = new Size(390, 140)
            };

            Label usageText = new Label
            {
                Text = "• Right-click any file/folder and select 'Copy File Names'.\n\n" +
                       "• Standard Click: Copies the selected file/folder name.\n\n" +
                       "• Shift + Right-Click: Shows the recursive folder command.",
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                Location = new Point(10, 25),
                Size = new Size(370, 110)
            };
            usageGroup.Controls.Add(usageText);

            LinkLabel githubLink = new LinkLabel
            {
                Text = "github.com/gavc",
                Location = new Point(20, 250),
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            };
            githubLink.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo("https://github.com/gavc") { UseShellExecute = true });

            Button closeButton = new Button
            {
                Text = "Close",
                Location = new Point(335, 270),
                Size = new Size(75, 30),
                Font = new Font("Segoe UI", 9)
            };
            closeButton.Click += (s, e) => helpForm.Close();

            helpForm.Controls.AddRange(new Control[] { titleLabel, descLabel, usageGroup, githubLink, closeButton });
            helpForm.AcceptButton = closeButton;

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

            try
            {
                var outputLines = new List<string>();
                var skippedPaths = new List<string>();
                int copiedNameCount = 0;

                foreach (string path in paths)
                {
                    if (File.Exists(path))
                    {
                        outputLines.Add(Path.GetFileName(path));
                        copiedNameCount++;
                    }
                    else if (Directory.Exists(path))
                    {
                        if (recursive)
                        {
                            outputLines.AddRange(GetDirectoryContentsRecursive(path, "", ref copiedNameCount));
                        }
                        else
                        {
                            outputLines.Add($"[{GetDirectoryDisplayName(path)}]");
                            copiedNameCount++;
                        }
                    }
                    else
                    {
                        skippedPaths.Add(path);
                    }
                }

                if (outputLines.Count > 0)
                {
                    string result = string.Join(Environment.NewLine, outputLines);
                    SetClipboardTextWithRetry(result);
                    ShowNotification(copiedNameCount, recursive, skippedPaths.Count);
                }
                else if (skippedPaths.Count > 0)
                {
                    MessageBox.Show("No valid files or folders were found.", "Copy File Names", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Copy File Names", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private static List<string> GetDirectoryContentsRecursive(string path, string prefix, ref int fileCount, string connector = "")
        {
            var lines = new List<string>();
            string dirName = GetDirectoryDisplayName(path);

            lines.Add($"{prefix}{connector}[{dirName}]");
            fileCount++;

            // Update prefix for children
            if (!string.IsNullOrEmpty(connector))
            {
                prefix += connector == "└── " ? "    " : "│   ";
            }

            try
            {
                var entries = Directory.EnumerateFileSystemEntries(path)
                    .OrderByDescending(Directory.Exists)
                    .ThenBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                for (int i = 0; i < entries.Count; i++)
                {
                    string entry = entries[i];
                    bool isLast = i == entries.Count - 1;
                    string childConnector = isLast ? "└── " : "├── ";

                    if (File.Exists(entry))
                    {
                        lines.Add($"{prefix}{childConnector}{Path.GetFileName(entry)}");
                        fileCount++;
                    }
                    else if (Directory.Exists(entry))
                    {
                        // Skip reparse points (symlinks, junctions) to prevent infinite recursion on cycles.
                        if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                        {
                            lines.Add($"{prefix}{childConnector}[{Path.GetFileName(entry)}] (symlink, skipped)");
                        }
                        else
                        {
                            lines.AddRange(GetDirectoryContentsRecursive(entry, prefix, ref fileCount, childConnector));
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                lines.Add($"{prefix}└── [Access Denied]");
            }
            catch (Exception ex)
            {
                lines.Add($"{prefix}└── [Error: {ex.Message}]");
            }

            return lines;
        }

        private static string GetDirectoryDisplayName(string path)
        {
            string dirName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return string.IsNullOrEmpty(dirName) ? path : dirName;
        }

        private static void ShowNotification(int count, bool isRecursive, int skippedCount)
        {
            string mode = isRecursive ? " (Recursive)" : "";
            string message = count == 1
                ? $"1 name copied to clipboard{mode}."
                : $"{count} names copied to clipboard{mode}.";

            if (skippedCount > 0)
                message += $" {skippedCount} invalid path(s) skipped.";

            using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using (var notifyIcon = new NotifyIcon())
            {
                notifyIcon.Icon = icon ?? SystemIcons.Information;
                notifyIcon.Text = "Copy File Names";
                notifyIcon.Visible = true;
                notifyIcon.ShowBalloonTip(3000, "Copy File Names", message, ToolTipIcon.Info);

                // Keep the process alive long enough for the OS to display the balloon.
                // The timeout passed to ShowBalloonTip is advisory only (OS controls display time).
                System.Threading.Thread.Sleep(2000);
            }
        }
    }
}
