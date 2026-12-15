using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Klikktest
{
    // Vinduet: viser index.html i WebView2 (samme side som Mac-versjonen)
    class MainForm : Form
    {
        const string Host = "app.klikktest";
        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        string scriptId;

        public MainForm()
        {
            Text = "Klikktest";
            Icon = Program.AppIcon();
            ClientSize = new Size(560, 640);
            MinimumSize = new Size(480, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 245, 247);
            web.DefaultBackgroundColor = BackColor;
            Controls.Add(web);
            Load += async (s, e) => await Init();
        }

        async System.Threading.Tasks.Task Init()
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.DataDir, "WebView2"));
                await web.EnsureCoreWebView2Async(env);
                var st = web.CoreWebView2.Settings;
                st.AreDefaultContextMenusEnabled = false;
                st.AreDevToolsEnabled = false;
                st.IsZoomControlEnabled = false;
                st.IsStatusBarEnabled = false;
                st.AreBrowserAcceleratorKeysEnabled = false;
                web.CoreWebView2.WebMessageReceived += OnMessage;
                // Lenker åpnes i vanlig nettleser
                web.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; OpenUrl(e.Uri); };
                await LoadPage(false);
            }
            catch (Exception e)
            {
                MessageBox.Show("Klarte ikke å starte Klikktest:\n" + e.Message, "Klikktest",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        static int Cmp(string a, string b)
        {
            try { return new Version(a).CompareTo(new Version(b)); } catch { return 0; }
        }

        // Velger nyeste side: den som fulgte med, eller en nedlastet oppdatering
        (string dir, string version) CurrentPage()
        {
            string bundled = Path.Combine(Program.InstallDir, "app");
            string updated = Path.Combine(Program.DataDir, "app");
            string vFile = Path.Combine(updated, "version.txt");
            if (File.Exists(vFile) && File.Exists(Path.Combine(updated, "index.html")))
            {
                string v = File.ReadAllText(vFile).Trim();
                if (Cmp(v, Program.Version) > 0) return (updated, v);
            }
            return (bundled, Program.Version);
        }

        async System.Threading.Tasks.Task LoadPage(bool justUpdated)
        {
            var (dir, version) = CurrentPage();
            var info = new Dictionary<string, object> {
                { "platform", "windows" },
                { "shellVersion", Program.SHELL_VERSION },
                { "webVersion", version },
                { "repo", Program.REPO },
                { "justUpdated", justUpdated }
            };
            var core = web.CoreWebView2;
            if (scriptId != null) core.RemoveScriptToExecuteOnDocumentCreated(scriptId);
            scriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync("window.KLIKKTEST = " + json.Serialize(info) + ";");
            core.ClearVirtualHostNameToFolderMapping(Host);
            core.SetVirtualHostNameToFolderMapping(Host, dir, CoreWebView2HostResourceAccessKind.Allow);
            core.Navigate($"https://{Host}/index.html?v={Uri.EscapeDataString(version)}");
        }

        async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var m = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson);
                string type = m.TryGetValue("type", out var t) ? t as string : null;

                if (type == "install" && m["html"] is string html && m["version"] is string version)
                {
                    if (!html.Contains("<title>Klikktest</title>")) return;
                    string dir = Path.Combine(Program.DataDir, "app");
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(Path.Combine(dir, "index.html"), html);
                    File.WriteAllText(Path.Combine(dir, "version.txt"), version);
                    await LoadPage(true);
                }
                else if (type == "open" && m["url"] is string url)
                {
                    OpenUrl(url);
                }
            }
            catch { }
        }

        static void OpenUrl(string url)
        {
            if (url != null && url.StartsWith("https://github.com/"))
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
