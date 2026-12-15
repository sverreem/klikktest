using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Klikktest
{
    static class Program
    {
        // Øk SHELL_VERSION når denne fila endres. Da får brukerne beskjed om å laste ned ny Setup.exe;
        // ellers holder det å oppdatere index.html (det skjer automatisk).
        public const int SHELL_VERSION = 1;
        public const string REPO = "sverreem/klikktest";

        public static readonly string InstallDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Klikktest");
        public static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Klikktest");
        public static string InstalledExe => Path.Combine(InstallDir, "Klikktest.exe");
        public static string Version => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Klikktest";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Contains("--uninstall")) { Uninstall(); return; }

            string here = Path.GetDirectoryName(Application.ExecutablePath);
            if (!SamePath(here, InstallDir)) { Setup(); return; }

            try { ExtractFiles(force: false); }
            catch (Exception e) { Error("Klarte ikke å klargjøre Klikktest:\n" + e.Message); return; }

            if (!WebView2Ready()) return;
            RunApp();
        }

        // ---------- Installering ----------

        static void Setup()
        {
            bool installed = File.Exists(InstalledExe);
            string text = installed
                ? $"Vil du oppdatere Klikktest til versjon {Version}?\n\nRekordene dine blir tatt vare på."
                : $"Vil du installere Klikktest {Version}?\n\nDen får en snarvei i Start-menyen og på skrivebordet.";
            if (MessageBox.Show(text, "Klikktest", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                return;

            try
            {
                CloseRunningCopies();
                Directory.CreateDirectory(InstallDir);
                File.Copy(Application.ExecutablePath, InstalledExe, true);
                ExtractFiles(force: true);

                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(programs, "Klikktest.lnk"));
                if (!installed) CreateShortcut(Path.Combine(desktop, "Klikktest.lnk"));

                using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    k.SetValue("DisplayName", "Klikktest");
                    k.SetValue("DisplayVersion", Version);
                    k.SetValue("Publisher", "sverreem");
                    k.SetValue("DisplayIcon", InstalledExe);
                    k.SetValue("InstallLocation", InstallDir);
                    k.SetValue("UninstallString", $"\"{InstalledExe}\" --uninstall");
                    k.SetValue("URLInfoAbout", $"https://github.com/{REPO}");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", 2048, RegistryValueKind.DWord);
                }

                Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = true, WorkingDirectory = InstallDir });
            }
            catch (Exception e)
            {
                Error("Installeringen feilet:\n" + e.Message);
            }
        }

        static void Uninstall()
        {
            if (MessageBox.Show("Vil du avinstallere Klikktest?\n\nRekordene dine blir også slettet.", "Klikktest",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;
            try
            {
                foreach (var dir in new[] {
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) })
                {
                    string lnk = Path.Combine(dir, "Klikktest.lnk");
                    if (File.Exists(lnk)) File.Delete(lnk);
                }
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
                // Mappene slettes et par sekunder etter at dette programmet har avsluttet
                Process.Start(new ProcessStartInfo("cmd.exe",
                    $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{InstallDir}\" & rmdir /s /q \"{DataDir}\"")
                { CreateNoWindow = true, UseShellExecute = false });
                MessageBox.Show("Klikktest er avinstallert.", "Klikktest", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e)
            {
                Error("Avinstalleringen feilet:\n" + e.Message);
            }
        }

        static void CloseRunningCopies()
        {
            foreach (var p in Process.GetProcessesByName("Klikktest"))
            {
                if (p.Id == Process.GetCurrentProcess().Id) continue;
                try
                {
                    p.CloseMainWindow();
                    if (!p.WaitForExit(3000)) { p.Kill(); p.WaitForExit(3000); }
                }
                catch { }
            }
        }

        static void CreateShortcut(string path)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
            Type lt = lnk.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { InstalledExe });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { InstallDir });
            lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { InstalledExe + ",0" });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { "Test hvor fort du klikker" });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            Marshal.FinalReleaseComObject(lnk);
            Marshal.FinalReleaseComObject(shell);
        }

        // Pakker ut WebView2-filene og siden ved siden av programmet
        static void ExtractFiles(bool force)
        {
            string marker = Path.Combine(InstallDir, "app", "version.txt");
            if (!force && File.Exists(marker) && File.ReadAllText(marker).Trim() == Version
                && File.Exists(Path.Combine(InstallDir, "WebView2Loader.dll")))
                return;

            string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64"
                        : Environment.Is64BitProcess ? "x64" : "x86";
            Directory.CreateDirectory(Path.Combine(InstallDir, "app"));
            Extract("Microsoft.Web.WebView2.Core.dll", Path.Combine(InstallDir, "Microsoft.Web.WebView2.Core.dll"));
            Extract("Microsoft.Web.WebView2.WinForms.dll", Path.Combine(InstallDir, "Microsoft.Web.WebView2.WinForms.dll"));
            Extract($"loader-{arch}.dll", Path.Combine(InstallDir, "WebView2Loader.dll"));
            Extract("index.html", Path.Combine(InstallDir, "app", "index.html"));
            File.WriteAllText(marker, Version);
        }

        static void Extract(string name, string dest)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var f = File.Create(dest))
                s.CopyTo(f);
        }

        // ---------- Oppstart ----------

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool WebView2Ready()
        {
            try
            {
                Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString();
                return true;
            }
            catch
            {
                if (MessageBox.Show(
                        "Klikktest trenger Microsoft Edge WebView2, som mangler på denne PC-en.\n\n" +
                        "Vil du åpne Microsofts nedlastingsside? Start Klikktest igjen etterpå.",
                        "Klikktest", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    Process.Start(new ProcessStartInfo("https://go.microsoft.com/fwlink/p/?LinkId=2124703") { UseShellExecute = true });
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void RunApp() => Application.Run(new MainForm());

        public static Icon AppIcon()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Klikktest.ico"))
                return new Icon(s);
        }

        static void Error(string msg) =>
            MessageBox.Show(msg, "Klikktest", MessageBoxButtons.OK, MessageBoxIcon.Error);

        static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    }
}
