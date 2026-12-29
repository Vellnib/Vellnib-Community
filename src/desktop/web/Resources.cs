using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static readonly Dictionary<string, string> contentTypes = new Dictionary<string, string>(
        StringComparer.OrdinalIgnoreCase) { { ".html", "text/html; charset=utf-8" },
                                            { ".js", "application/javascript; charset=utf-8" },
                                            { ".css", "text/css; charset=utf-8" },
                                            { ".png", "image/png" },
                                            { ".jpg", "image/jpeg" },
                                            { ".svg", "image/svg+xml" },
                                            { ".gif", "image/gif" },
                                            { ".woff", "font/woff" },
                                            { ".woff2", "font/woff2" },
                                            { ".ttf", "font/ttf" } };
    void ServeUi(Microsoft.Web.WebView2.Core.CoreWebView2WebResourceRequestedEventArgs e, Uri uri)
    {
        string dir = Path.Combine(Root, "ui") + "\\";
        string rel = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')).Replace('/', '\\');
        try
        {
            if (!Path.IsPathRooted(rel) && !rel.Contains(":"))
            {
                string path = Path.GetFullPath(Path.Combine(dir, rel)), mime;
                if (path.StartsWith(dir, StringComparison.OrdinalIgnoreCase) &&
                    contentTypes.TryGetValue(Path.GetExtension(path), out mime) && File.Exists(path))
                {
                    e.Response = core.Environment.CreateWebResourceResponse(
                        new MemoryStream(File.ReadAllBytes(path)), 200, "OK",
                        "Content-Type: " + mime +
                            "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff");
                    return;
                }
            }
        }
        catch (Exception)
        {
        }
        e.Response = core.Environment.CreateWebResourceResponse(null, 404, "Unavailable", "");
    }

    void Serve(CoreWebView2WebResourceRequestedEventArgs e)
    {
        var uri = new Uri(e.Request.Uri);
        if (uri.Scheme == "data" || uri.Scheme == "blob")
            return;
        if (uri.GetLeftPart(UriPartial.Authority) == Origin)
        {
            if (uri.AbsolutePath.StartsWith("/d/", StringComparison.Ordinal))
            {
                var owner = shell.tabs.FirstOrDefault(
                    t => !t.closing && uri.AbsolutePath.StartsWith(t.PagePrefix, StringComparison.Ordinal));
                if (owner != null)
                {
                    if (e.ResourceContext == CoreWebView2WebResourceContext.Document &&
                        uri.AbsoluteUri == owner.PageUrl)
                    {
                        ServeUi(e, new Uri(Origin + "/index.html"));
                        return;
                    }
                    if (e.ResourceContext == CoreWebView2WebResourceContext.Image)
                    {
                        var relative = uri.AbsolutePath.Substring(owner.PagePrefix.Length);
#if SMOKE
                        if (relative.StartsWith("assets/"))
                            File.AppendAllText(log, "image request under document root\n");
#endif
                        owner.ServeImage(new Uri(Origin + "/" + relative + uri.Query), e);
                        return;
                    }
                }
            }
            else if (e.ResourceContext != CoreWebView2WebResourceContext.Image ||
                     uri.AbsolutePath == "/mark.svg" || uri.AbsolutePath == "/lake.svg" ||
                     uri.AbsolutePath.StartsWith("/v/dist/"))
            {
                ServeUi(e, uri);
                return;
            }
            else if (uri.AbsolutePath == MediaRoute)
            {
                ServeImage(uri, e);
                return;
            }
        }
        e.Response = core.Environment.CreateWebResourceResponse(null, 404, "Unavailable", "");
    }

    void SetupContext()
    {
        core.Settings.AreDefaultContextMenusEnabled = true;
        var allowed =
            new HashSet<string>(new[] { "undo", "redo", "cut", "copy", "paste", "pasteAndMatchStyle",
                                        "selectAll", "copyLinkLocation", "copyImage", "copyImageLocation" },
                                StringComparer.OrdinalIgnoreCase);
        core.ContextMenuRequested += (s, e) =>
        {
            var items = e.MenuItems;
            for (int i = items.Count - 1; i >= 0; i--)
                if (!allowed.Contains(items[i].Name))
                    items.RemoveAt(i);
        };
    }
}
