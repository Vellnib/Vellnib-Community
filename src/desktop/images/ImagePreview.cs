using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    // Only render image files under the document root or generated items in an approved library.
    static string LocalImage(string root, string rel)
    {
        if (String.IsNullOrEmpty(root) || String.IsNullOrEmpty(rel) || Path.IsPathRooted(rel) ||
            rel.Contains(":"))
            return null;
        var parts = rel.Replace('/', '\\').Split('\\');
        if (!ImageExtensions.Contains(Path.GetExtension(rel).ToLowerInvariant()))
            return null;
        string path = root;
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part == ".")
                continue;
            if (!ValidPart(part))
                return null;
            path = Path.Combine(path, part);
            if (i == parts.Length - 1 ? !File.Exists(path) : !Directory.Exists(path))
                return null;
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                return null;
        }
        return path;
    }
    static string ResolveImage(Uri uri, string doc, ImagePlan plan)
    {
        if (uri.AbsolutePath == MediaRoute)
        {
            if (!uri.Query.StartsWith("?file=", StringComparison.Ordinal))
                return null;
            Uri source;
            if (!Uri.TryCreate(Uri.UnescapeDataString(uri.Query.Substring(6)), UriKind.Absolute,
                               out source) ||
                !source.IsFile || source.IsUnc || source.Host.Length != 0 || source.Query.Length != 0 ||
                source.Fragment.Length != 0)
                return null;
            var path = Path.GetFullPath(source.LocalPath);
            string name = Path.GetFileName(path), dir = Path.GetDirectoryName(path);
            if (!ManagedImage.IsMatch(name) || !plan.roots.Contains(dir, StringComparer.OrdinalIgnoreCase))
                return null;
            RejectLink(dir);
            return LocalImage(dir, name);
        }
        if (doc == null)
            return null;
        return LocalImage(Path.GetDirectoryName(doc),
                          Uri.UnescapeDataString(uri.AbsolutePath.Substring(1)));
    }
    async void ServeImage(Uri uri, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var ticket = e.GetDeferral();
        var doc = file;
        var plan = CurrentPlan;
        try
        {
            string mime = null;
            byte[] bytes =
                await Task.Run(() =>
                               {
                                   try
                                   {
                                       var path = ResolveImage(uri, doc, plan);
                                       if (path == null)
                                           return null;
                                       var ext = Path.GetExtension(path).ToLowerInvariant().Substring(1);
                                       mime = ext == "jpg" ? "jpeg" : ext;
                                       return File.ReadAllBytes(path);
                                   }
                                   catch (Exception)
                                   {
                                       return null;
                                   }
                               });
            if (!closing && !IsDisposed && core != null)
            {
                e.Response =
                    bytes == null || doc != file
                        ? core.Environment.CreateWebResourceResponse(null, 404, "Unavailable", "")
                        : core.Environment.CreateWebResourceResponse(
                              new MemoryStream(bytes), 200, "OK",
                              "Content-Type: image/" + mime +
                                  "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff");
            }
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.Runtime.InteropServices.COMException)
        {
        }
        finally
        {
            try
            {
                ticket.Complete();
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.Runtime.InteropServices.COMException)
            {
            }
        }
    }

    // Keep existing relative links when a document is saved to a different directory.
    // Only consider generated file names. Never replace a pre-existing attachment.
}
