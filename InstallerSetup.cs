using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;

[assembly: AssemblyTitle("Find for Windows Setup")]
[assembly: AssemblyDescription("One-click installer for Find for Windows")]
[assembly: AssemblyCompany("busyflow (Community Port)")]
[assembly: AssemblyProduct("Find for Windows")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Office Commun / busyflow (MIT License)")]
[assembly: AssemblyVersion("0.0.60.0")]
[assembly: AssemblyFileVersion("0.0.60.0")]

namespace FindSetup
{
    public static class SetupProgram
    {
        [STAThread]
        public static void Main(string[] args)
        {
            bool silent = args != null && Array.Exists(args, a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
            if (silent)
            {
                RunInstall(true, true, true, true, true);
                return;
            }

            bool hasOldSearch = HasLegacySearchData();

            var app = new Application();
            var win = new Window
            {
                Title = "Find Browser Setup",
                Width = 460,
                Height = hasOldSearch ? 372 : 336,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = System.Windows.Media.Brushes.White
            };

            var root = new System.Windows.Controls.StackPanel { Margin = new Thickness(24) };
            root.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Install Find Browser",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            root.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Native Windows x64 + WebView2 browser (v0.0060)\nDestination: %LOCALAPPDATA%\\Programs\\Find",
                FontSize = 12.5,
                Foreground = System.Windows.Media.Brushes.DimGray,
                Margin = new Thickness(0, 0, 0, 16)
            });

            var chkRecover = new System.Windows.Controls.CheckBox
            {
                Content = "Recover data from old Search (bookmarks, passwords, folders, settings)",
                IsChecked = hasOldSearch,
                Visibility = hasOldSearch ? Visibility.Visible : Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 10)
            };
            var chkDesktop = new System.Windows.Controls.CheckBox { Content = "Create Desktop shortcut", IsChecked = true, Margin = new Thickness(0, 0, 0, 8) };
            var chkStart = new System.Windows.Controls.CheckBox { Content = "Create Start Menu shortcut", IsChecked = true, Margin = new Thickness(0, 0, 0, 8) };
            var chkDefault = new System.Windows.Controls.CheckBox { Content = "Open Windows Default Apps after install", IsChecked = true, Margin = new Thickness(0, 0, 0, 8) };
            var chkLaunch = new System.Windows.Controls.CheckBox { Content = "Launch Find when setup finishes", IsChecked = true, Margin = new Thickness(0, 0, 0, 16) };
            if (hasOldSearch) root.Children.Add(chkRecover);
            root.Children.Add(chkDesktop);
            root.Children.Add(chkStart);
            root.Children.Add(chkDefault);
            root.Children.Add(chkLaunch);

            var statusText = new System.Windows.Controls.TextBlock { Text = "", FontSize = 12, Foreground = System.Windows.Media.Brushes.DimGray, Margin = new Thickness(0, 0, 0, 10) };
            root.Children.Add(statusText);

            var btnRow = new System.Windows.Controls.StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = new System.Windows.Controls.Button { Content = "Cancel", Width = 84, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
            cancelBtn.Click += (s, e) => win.Close();
            var installBtn = new System.Windows.Controls.Button { Content = "Install", Width = 96, Height = 30, IsDefault = true };
            installBtn.Click += (s, e) =>
            {
                installBtn.IsEnabled = false;
                cancelBtn.IsEnabled = false;
                statusText.Text = hasOldSearch && chkRecover.IsChecked == true ? "Installing Find & recovering old Search data..." : "Installing Find Browser...";
                try
                {
                    RunInstall(chkDesktop.IsChecked == true, chkStart.IsChecked == true, chkLaunch.IsChecked == true, chkDefault.IsChecked == true, hasOldSearch && chkRecover.IsChecked == true);
                    statusText.Text = "Installation complete!";
                    win.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Find installation failed: " + ex.Message, "Find Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                    installBtn.IsEnabled = true;
                    cancelBtn.IsEnabled = true;
                    statusText.Text = "";
                }
            };
            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(installBtn);
            root.Children.Add(btnRow);

            win.Content = root;
            app.Run(win);
        }

        private static bool HasLegacySearchData()
        {
            try
            {
                string legacyDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SearchBrowser");
                return Directory.Exists(legacyDir);
            }
            catch { return false; }
        }

        private static void RecoverLegacySearchFiles()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string legacyDir = Path.Combine(localApp, "SearchBrowser");
                string newDir = Path.Combine(localApp, "FindBrowser");
                if (!Directory.Exists(legacyDir)) return;
                Directory.CreateDirectory(newDir);
                string[] jsonFiles = { "prefs.json", "spaces.json", "session.json", "groups.json", "bookmarks.json", "history.json", "hidden.json", "styles.json", "vault.json", "extensions.json", "folders.json" };
                foreach (var jf in jsonFiles)
                {
                    string src = Path.Combine(legacyDir, jf);
                    string dst = Path.Combine(newDir, jf);
                    if (File.Exists(src) && !File.Exists(dst))
                    {
                        try { File.Copy(src, dst, false); } catch { }
                    }
                }
                string oldWv = Path.Combine(legacyDir, "WebView2Data");
                string newWv = Path.Combine(newDir, "WebView2Data");
                if (Directory.Exists(oldWv) && !Directory.Exists(newWv))
                {
                    CopyDirectorySafe(oldWv, newWv);
                }
            }
            catch { }
        }

        private static void CopyDirectorySafe(string srcDir, string dstDir)
        {
            try
            {
                Directory.CreateDirectory(dstDir);
                foreach (var file in Directory.GetFiles(srcDir))
                {
                    try
                    {
                        string dst = Path.Combine(dstDir, Path.GetFileName(file));
                        if (!File.Exists(dst)) File.Copy(file, dst, false);
                    }
                    catch { }
                }
                foreach (var sub in Directory.GetDirectories(srcDir))
                {
                    CopyDirectorySafe(sub, Path.Combine(dstDir, Path.GetFileName(sub)));
                }
            }
            catch { }
        }

        private static void RunInstall(bool desktopShortcut, bool startShortcut, bool launchAfter, bool openDefaultApps, bool recoverFromSearch)
        {
            string installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\Find");

            foreach (var proc in Process.GetProcessesByName("Find"))
            {
                try { proc.Kill(); proc.WaitForExit(2000); } catch { }
            }
            // Also stop legacy Search.exe if upgrading from Search -> Find
            foreach (var proc in Process.GetProcessesByName("Search"))
            {
                try { proc.Kill(); proc.WaitForExit(2000); } catch { }
            }

            Directory.CreateDirectory(installDir);

            string tempZip = Path.Combine(Path.GetTempPath(), "find-payload-" + Guid.NewGuid().ToString("N") + ".zip");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (stream == null)
                    throw new Exception("Embedded payload.zip not found in installer.");
                using (var fs = File.Create(tempZip))
                {
                    stream.CopyTo(fs);
                }
            }

            string fullInstallRoot = Path.GetFullPath(installDir);
            if (!fullInstallRoot.EndsWith(Path.DirectorySeparatorChar.ToString()))
                fullInstallRoot += Path.DirectorySeparatorChar;
            using (var archive = ZipFile.OpenRead(tempZip))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string destPath = Path.GetFullPath(Path.Combine(installDir, entry.FullName));
                    if (!destPath.StartsWith(fullInstallRoot, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Blocked unsafe installer archive entry: " + entry.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    entry.ExtractToFile(destPath, true);
                }
            }
            try { File.Delete(tempZip); } catch { }

            string installedExe = Path.Combine(installDir, "Find.exe");
            string installedIco = Path.Combine(installDir, "find.ico");

            if (recoverFromSearch)
            {
                RecoverLegacySearchFiles();
            }

            var regProc = Process.Start(new ProcessStartInfo
            {
                FileName = installedExe,
                Arguments = "--register",
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (regProc != null) regProc.WaitForExit(4000);

            if (desktopShortcut)
            {
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Find.lnk"), installedExe, installDir, installedIco);
                try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Search.lnk")); } catch { }
            }
            if (startShortcut)
            {
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Find.lnk"), installedExe, installDir, installedIco);
                try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Search.lnk")); } catch { }
            }

            if (launchAfter)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = installedExe,
                    WorkingDirectory = installDir,
                    UseShellExecute = true
                });
            }

            if (openDefaultApps)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "ms-settings:defaultapps?registeredAppUser=Find",
                    UseShellExecute = true
                });
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetExe, string workingDir, string iconPath)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(t);
                var lnk = shell.CreateShortcut(shortcutPath);
                lnk.TargetPath = targetExe;
                lnk.WorkingDirectory = workingDir;
                lnk.IconLocation = File.Exists(iconPath) ? iconPath : (targetExe + ",0");
                lnk.Description = "Find — A small, fast, quiet web browser for Windows";
                lnk.Save();
            }
            catch { }
        }
    }
}
