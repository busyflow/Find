using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[assembly: AssemblyTitle("Search")]
[assembly: AssemblyDescription("A small, fast, quiet web browser for Windows (WebView2 native port of driceroland/Search)")]
[assembly: AssemblyCompany("Office Commun / Search Windows Port")]
[assembly: AssemblyProduct("Search")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace SearchBrowser
{
    public static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            if (args != null && args.Any(a => string.Equals(a, "--register", StringComparison.OrdinalIgnoreCase)))
            {
                DefaultBrowserRegistrar.RegisterInWindowsRegistry();
                return;
            }

            List<string> urlsToOpen = new List<string>();
            if (args != null)
            {
                foreach (var arg in args)
                {
                    if (string.IsNullOrWhiteSpace(arg) || arg == "--" || arg.StartsWith("--")) continue;
                    string trimmed = arg.Trim('"');
                    if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                    {
                        urlsToOpen.Add(trimmed);
                    }
                    else if (trimmed.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    {
                        urlsToOpen.Add("https://mail.google.com/mail/?extsrc=mailto&url=" + Uri.EscapeDataString(trimmed));
                    }
                    else if (File.Exists(trimmed))
                    {
                        try { urlsToOpen.Add(new Uri(Path.GetFullPath(trimmed)).AbsoluteUri); } catch { }
                    }
                }
            }

            // Single-instance handoff: if Search is already running, forward any URLs (e.g. clicked in Discord)
            // or activate the existing window over a dedicated per-user named pipe, then exit immediately!
            string pipeName = GetSingleInstancePipeName();
            bool createdNew = false;
            using (var mutex = new System.Threading.Mutex(true, "Local\\SearchBrowser_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var pipe = new System.IO.Pipes.NamedPipeClientStream(".", pipeName, System.IO.Pipes.PipeDirection.Out))
                        {
                            pipe.Connect(1200);
                            using (var writer = new StreamWriter(pipe) { AutoFlush = true })
                            {
                                if (urlsToOpen.Count > 0)
                                {
                                    foreach (var u in urlsToOpen)
                                        writer.WriteLine("OPEN " + u);
                                }
                                else
                                {
                                    writer.WriteLine("ACTIVATE");
                                }
                            }
                        }
                        return;
                    }
                    catch { }
                }

                var app = new Application();
                var win = new MainWindow();

                StartSingleInstanceListener(pipeName, win);

                if (urlsToOpen.Count > 0)
                {
                    win.Loaded += (s, e) =>
                    {
                        foreach (var u in urlsToOpen)
                            win.CreateAndSelectTab(u, false);
                    };
                }

                app.Run(win);
            }
        }

        private static string GetSingleInstancePipeName()
        {
            string user = Environment.UserName ?? "user";
            var clean = new string(user.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            return "SearchBrowser_SingleInstance_" + (string.IsNullOrEmpty(clean) ? "user" : clean);
        }

        private static void StartSingleInstanceListener(string pipeName, MainWindow win)
        {
            var t = new System.Threading.Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        var ps = new System.IO.Pipes.PipeSecurity();
                        var curUser = System.Security.Principal.WindowsIdentity.GetCurrent().User;
                        if (curUser != null)
                        {
                            ps.AddAccessRule(new System.IO.Pipes.PipeAccessRule(
                                curUser,
                                System.IO.Pipes.PipeAccessRights.FullControl,
                                System.Security.AccessControl.AccessControlType.Allow));
                        }
                        using (var server = new System.IO.Pipes.NamedPipeServerStream(
                            pipeName,
                            System.IO.Pipes.PipeDirection.In,
                            System.IO.Pipes.NamedPipeServerStream.MaxAllowedServerInstances,
                            System.IO.Pipes.PipeTransmissionMode.Byte,
                            System.IO.Pipes.PipeOptions.None,
                            4096, 4096, ps))
                        {
                            server.WaitForConnection();
                            var incoming = new List<string>();
                            using (var reader = new StreamReader(server))
                            {
                                string line;
                                while ((line = reader.ReadLine()) != null)
                                {
                                    if (!string.IsNullOrWhiteSpace(line))
                                        incoming.Add(line.Trim());
                                }
                            }
                            if (incoming.Count > 0)
                            {
                                win.Dispatcher.InvokeAsync(() =>
                                {
                                    if (win.WindowState == WindowState.Minimized)
                                        win.WindowState = WindowState.Normal;
                                    win.Topmost = true;
                                    win.Topmost = false;
                                    win.Activate();
                                    foreach (var cmd in incoming)
                                    {
                                        if (cmd.StartsWith("OPEN ", StringComparison.Ordinal))
                                        {
                                            string url = cmd.Substring(5).Trim();
                                            if (!string.IsNullOrEmpty(url))
                                                win.CreateAndSelectTab(url, false);
                                        }
                                    }
                                });
                            }
                        }
                    }
                    catch
                    {
                        System.Threading.Thread.Sleep(250);
                    }
                }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
