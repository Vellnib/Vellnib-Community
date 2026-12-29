using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static Task<CoreWebView2Environment> sharedEnvironment;
    sealed partial class WorkspaceWindow
    {
        internal readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill, AllowExternalDrop = true };
        readonly JavaScriptSerializer windowJson = new JavaScriptSerializer();
        bool windowReady, starting;
        void SetupSurface()
        {
            Controls.Add(web);
            web.KeyDown += (s, e) =>
            {
                if (active != null && e.Control && !e.Alt &&
                    (e.KeyCode == Keys.Tab || (!e.Shift && e.KeyCode == Keys.Oemcomma)))
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    active.ForwardShortcut(e.KeyCode == Keys.Oemcomma ? "Ctrl+,"
                                           : e.Shift                  ? "Ctrl+Shift+Tab"
                                                                      : "Ctrl+Tab");
                }
            };
        }
        public void WindowMessage(object message)
        {
            if (windowReady && !exiting && !IsDisposed)
                web.CoreWebView2.PostWebMessageAsJson(windowJson.Serialize(message));
        }
        void AttachPage(EditorTab t)
        {
            WindowMessage(new { type = "mount", id = t.tabKey, front = t == active });
        }
        public async void LoadPage(EditorTab tab)
        {
            if (windowReady)
            {
                AttachPage(tab);
                return;
            }
            if (starting)
                return;
            starting = true;
            try
            {
                Directory.CreateDirectory(Data);
                if (sharedEnvironment == null || sharedEnvironment.IsFaulted ||
                    sharedEnvironment.IsCanceled)
                    sharedEnvironment = CoreWebView2Environment.CreateAsync(null, ProfileDir);
                var env = await sharedEnvironment;
                await web.EnsureCoreWebView2Async(env);
                var core = web.CoreWebView2;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.IsGeneralAutofillEnabled = false;
                core.Settings.IsPasswordAutosaveEnabled = false;
                tab.SetupContext();
                core.NewWindowRequested += (s, e) => e.Handled = true;
                core.NavigationStarting += (s, e) => e.Cancel = e.Uri != WindowUrl || windowReady;
                core.DownloadStarting += (s, e) => e.Cancel = true;
                core.PermissionRequested += (s, e) => e.State = CoreWebView2PermissionState.Deny;
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All,
                                                   CoreWebView2WebResourceRequestSourceKinds.All);
                core.WebResourceRequested += (s, e) =>
                {
                    if (active != null)
                        active.Serve(e);
                };
                core.FrameCreated += (s, e) =>
                {
                    var frame = e.Frame;
                    // Each local document has a private routing prefix, including for relative images.
                    frame.NavigationStarting += (sender, args) =>
                    {
                        var owner = tabs.FirstOrDefault(t => !t.closing && t.PageUrl == args.Uri &&
                                                             t.tabKey == frame.Name);
                        if (owner == null || owner.editorPage != null)
                        {
                            args.Cancel = true;
                            return;
                        }
                        owner.Attach(frame);
                    };
                    frame.PermissionRequested += (sender, args) => args.State =
                        CoreWebView2PermissionState.Deny;
                };
                core.NavigationCompleted += (s, e) =>
                {
                    if (windowReady || exiting || IsDisposed)
                        return;
                    if (!e.IsSuccess)
                    {
                        StartFailed(new IOException("未能加载编辑窗口。"));
                        return;
                    }
                    windowReady = true;
                    foreach (var child in tabs.ToArray())
                        AttachPage(child);
                };
                core.Navigate(WindowUrl);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                if (MessageBox.Show(
                        this,
                        "此电脑需要 Microsoft Edge WebView2 运行时。是否打开微软官方下载页？安装 " +
                        "Evergreen Runtime 后重新打开 Vellnib。",
                        AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        "https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute =
                                                                                          true });
                exiting = true;
                Close();
            }
            catch (Exception ex)
            {
                StartFailed(ex);
            }
        }
        void StartFailed(Exception ex)
        {
            if (exiting || IsDisposed)
                return;
            if (active != null)
                active.Error(ex);
            exiting = true;
            BeginInvoke((Action)Close);
        }
#if SMOKE
        public async Task<bool> FrontIs(EditorTab t)
        {
            return t == active && web.Visible && web.Enabled &&
                   await web.CoreWebView2.ExecuteScriptAsync(
                       "activeFrame?.name==='" + t.tabKey +
                       ("' && document.querySelectorAll('#pages > iframe.front:not([inert])').length===1 " +
                        "&& document.elementFromPoint(5,5)===activeFrame")) == "true";
        }
#endif
    }
}
