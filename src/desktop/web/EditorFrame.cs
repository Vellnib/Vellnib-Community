using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.IO;
using System.Linq;
using System;

partial class EditorTab
{
    const string Origin = "https://" + Host;
    const string WindowUrl = Origin + "/window.html";
    string PagePrefix
    {
        get {
            return "/d/" + tabKey + "/";
        }
    }
    string PageUrl
    {
        get {
            return Origin + PagePrefix + "index.html";
        }
    }
    WebView2 web
    {
        get {
            return shell.web;
        }
    }
    CoreWebView2 core
    {
        get {
            return web.CoreWebView2;
        }
    }
    CoreWebView2Frame editorPage;
    bool disposed;
    bool IsDisposed
    {
        get {
            return disposed || shell.IsDisposed;
        }
    }
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        shell.WindowMessage(new { type = "unmount", id = tabKey,
                                  next = shell.active == null ? null : shell.active.tabKey });
        editorPage = null;
    }
    void Send(object data)
    {
        if (closing || IsDisposed || editorPage == null)
            return;
        editorPage.PostWebMessageAsJson(json.Serialize(data));
    }
    void Attach(CoreWebView2Frame frame)
    {
        editorPage = frame;
        frame.WebMessageReceived += (s, e) =>
        {
            if (closing || IsDisposed || e.Source != PageUrl || frame != editorPage)
                return;
            var message = e.WebMessageAsJson;
            var paths = e.AdditionalObjects == null
                            ? new string[0]
                            : e.AdditionalObjects.OfType<CoreWebView2File>().Select(x => x.Path).ToArray();
            shell.BeginInvoke((Action)(() => HandleRequest(message, paths)));
        };
        frame.NavigationCompleted += (s, e) =>
        {
            if (!e.IsSuccess && !closing && !ready && !IsDisposed)
                shell.BeginInvoke((Action)(() =>
                                           {
                                               if (!IsDisposed && !ready)
                                                   shell.InitFailed(this);
                                           }));
        };
    }
}
