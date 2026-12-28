using System;
using System.IO;
using System.Text;
using MelonLoader;
using Process = System.Diagnostics.Process;

namespace APMenu
{
    internal static class Bridge
    {
        internal static Process child;
        internal static volatile string message = "Ready";

        internal static void Stop()
        {
            var p = child;
            CityLocks.End(p);
            child = null;
            if (p != null)
            {
                try
                {
                    if (!p.HasExited)
                        p.Kill();
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning(ex.Message);
                }
                p.Dispose();
            }
            message = "Disconnected";
        }

        static string FindPython()
        {
            string config = Path.Combine(Entry.Dir, "python.txt");
            string value = File.Exists(config) ? File.ReadAllText(config).Trim().Trim('"') : "";
            if (value.Length > 0 && !string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
            {
                var path = Environment.ExpandEnvironmentVariables(value);
                if (!Path.IsPathRooted(path))
                    path = Path.Combine(Entry.Dir, path);
                if (File.Exists(path))
                    return Path.GetFullPath(path);
                MelonLogger.Warning("[AP MENU] Python override missing. Trying automatic detection.");
            }
            string local = Path.Combine(Entry.Dir, @"python\python.exe");
            if (File.Exists(local))
                return local;
            foreach (var raw in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                var dir = Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"'));
                if (dir.Length == 0 || !Path.IsPathRooted(dir))
                    continue;
                var file = Path.Combine(dir, "python.exe");
                if (File.Exists(file))
                    return file;
            }
            throw new IOException(
                "Python missing. Install Python on PATH or specify python.exe in python.txt.");
        }

        internal static void Start(string[] data)
        {
            string exe = Path.Combine(Entry.Dir, "MiniMotorwaysClient.exe");
            string arguments = "";
            if (!File.Exists(exe))
            {
                if (!File.Exists(Path.Combine(Entry.Dir, "NativeClient.py")))
                    throw new IOException("Missing NativeClient.py in UserData/APMenu.");
                exe = FindPython();
                arguments = "-u NativeClient.py";
            }
            MelonLogger.Msg("[AP MENU] Starting " + exe);
            var p = new Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo(exe, arguments) 
                {
                    WorkingDirectory = Entry.Dir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true, 
                    RedirectStandardOutput = true, 
                    RedirectStandardError = true
                }
            };
            p.OutputDataReceived += (s, e) =>
            { CityLocks.Receive(p, e.Data); };
            p.ErrorDataReceived += (s, e) =>
            {
                if (child == p && e.Data != null)
                    message = "Python error. Check client installation.";
            };
            message = "Connecting...";
            child = p;
            CityLocks.Begin(p);
            try
            {
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                foreach (var value in data)
                    p.StandardInput.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(value)));
                p.StandardInput.Close();
            }
            catch
            {
                Stop();
                throw;
            }
        }
    }
}
