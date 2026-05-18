using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
                       "• Standard Click: Copies filenames in the current folder.\n\n" +
                       "• Shift + Click: Recursively copies all subfolders with a tree structure and indentation.",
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
            var argsList = args.ToList();
            bool recursiveFlag = argsList.Remove("-r");
            recursiveFlag |= argsList.Remove("--recursive");
            recursiveFlag |= argsList.Remove("/r");
            bool recursive = recursiveFlag || (Control.ModifierKeys & Keys.Shift) != 0;

            try
            {
                var outputLines = new List<string>();
                int totalFilesFound = 0;

                foreach (var arg in argsList)
                {
                    if (File.Exists(arg))
                    {
                        outputLines.Add(Path.GetFileName(arg));
                        totalFilesFound++;
                    }
                    else if (Directory.Exists(arg))
                    {
                        if (recursive)
                        {
                            outputLines.AddRange(GetDirectoryContentsRecursive(arg, "", ref totalFilesFound));
                        }
                        else
                        {
                            // List both files and directories in the folder
                            foreach (var entry in Directory.EnumerateFileSystemEntries(arg))
                            {
                                string name = Path.GetFileName(entry);
                                if (Directory.Exists(entry))
                                    outputLines.Add($"[{name}]");
                                else
                                    outputLines.Add(name);
                                
                                totalFilesFound++;
                            }
                        }
                    }
                }

                if (outputLines.Count > 0)
                {
                    string result = string.Join(Environment.NewLine, outputLines);
                    SetClipboardTextWithRetry(result);
                    ShowNotification(totalFilesFound, recursive);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Copy File Names", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            string dirName = Path.GetFileName(path);
            if (string.IsNullOrEmpty(dirName)) dirName = path; // Handle root drives

            lines.Add($"{prefix}{connector}[{dirName}]");

            // Update prefix for children
            if (!string.IsNullOrEmpty(connector))
            {
                prefix += connector == "└── " ? "    " : "│   ";
            }

            try
            {
                var entries = Directory.EnumerateFileSystemEntries(path).ToList();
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
                            lines.Add($"{prefix}{childConnector}[{Path.GetFileName(entry)}] (symlink, skipped)");
                        else
                            lines.AddRange(GetDirectoryContentsRecursive(entry, prefix, ref fileCount, childConnector));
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

        private static void ShowNotification(int count, bool isRecursive)
        {
            string mode = isRecursive ? " (Recursive)" : "";
            string message = count == 1
                ? $"1 name copied to clipboard{mode}."
                : $"{count} names copied to clipboard{mode}.";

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
