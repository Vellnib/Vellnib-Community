using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System;

partial class EditorTab
{
    static readonly Regex ImageLinks = new Regex(@"!\[[^\]\r\n]*\]\((?<link>(?:[^:/\\\s()]+/" +
                                                 @")?(?:(?:vellnib|moyin)-[a-f0-9]{32}|[a-f0-9]{12}|[a-" +
                                                 @"f0-9]{16})\.(?:png|jpe?g|gif|bmp|webp|avif))\)",
                                                 RegexOptions.IgnoreCase);
    static bool SameImage(string a, string b)
    {
        using (var x = File.OpenRead(a)) using (var y = File.OpenRead(b))
        {
            if (x.Length != y.Length)
                return false;
            var one = new byte[65536];
            var two = new byte[one.Length];
            int n;
            while ((n = x.Read(one, 0, one.Length)) > 0)
            {
                if (n != y.Read(two, 0, n))
                    return false;
                for (int i = 0; i < n; i++)
                    if (one[i] != two[i])
                        return false;
            }
            return true;
        }
    }
    static void CopyLinkedImages(string oldDoc, string newDoc, string text, List<string> created)
    {
        if (oldDoc == null || newDoc == null)
            return;
        string from = Path.GetDirectoryName(oldDoc), to = Path.GetDirectoryName(newDoc);
        if (String.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            return;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in ImageLinks.Matches(text))
        {
            string rel = Uri.UnescapeDataString(m.Groups["link"].Value).Replace('/', '\\');
            if (!seen.Add(rel) || rel.Split('\\').Length > 2 || rel.Split('\\').Any(n => !ValidPart(n)))
                continue;
            if (!ManagedImage.IsMatch(Path.GetFileName(rel)) &&
                !rel.StartsWith("assets\\", StringComparison.OrdinalIgnoreCase))
                continue;
            var origin = LocalImage(from, rel);
            if (origin == null)
                continue;
            var dest = Path.Combine(to, rel);
            var dir = Path.GetDirectoryName(dest);
            if (dir != to)
            {
                Directory.CreateDirectory(dir);
                RejectLink(dir);
            }
            if (File.Exists(dest))
            {
                RejectLink(dest);
                if (!SameImage(origin, dest))
                    throw new IOException(
                        "另存位置有同名但内容不同的图片。请更换文档目录，原图和目标图片均未覆盖。");
            }
            else
            {
                File.Copy(origin, dest, false);
                created.Add(dest);
            }
        }
    }
}
