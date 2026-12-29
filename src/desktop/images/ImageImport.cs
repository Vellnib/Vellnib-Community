using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static void RejectLink(string dir)
    {
        if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("为避免写到其他位置，请选择实际文件夹，不要使用链接目录。");
    }
    static string ImageDirectory(ImagePlan plan, string doc, bool create)
    {
        if (plan.mode == "library")
        {
            if (!Directory.Exists(plan.library))
                throw new IOException("图片库暂时不可用，请到设置中检查图片位置。");
            RejectLink(plan.library);
            return plan.library;
        }
        if (String.IsNullOrEmpty(doc))
            throw new IOException("请先保存文档，确定图片所在目录。");
        var root = Path.GetDirectoryName(doc);
        if (!Directory.Exists(root))
            throw new IOException("找不到文档所在的文件夹，请先另存文档。");
        if (plan.mode == "beside")
            return root;
        var sub = plan.mode == "folder" ? plan.folder : Path.GetFileNameWithoutExtension(doc) + ".assets";
        if (!ValidPart(sub))
            throw new IOException("无法使用此图片目录名，请更换名称。");
        var dir = Path.Combine(root, sub);
        if (File.Exists(dir))
            throw new IOException("图片位置已有同名文件，请换一个文件夹名。");
        if (create)
            Directory.CreateDirectory(dir);
        if (Directory.Exists(dir))
            RejectLink(dir);
        return dir;
    }
    static string ImageMarkdown(string dir, string name, ImagePlan plan)
    {
        string link = name;
        if (plan.mode == "library")
            link = new Uri(Path.Combine(dir, name)).AbsoluteUri;
        else if (plan.mode != "beside")
            link = Uri.EscapeDataString(Path.GetFileName(dir)) + "/" + name;
        return "![图片](" + link.Replace("(", "%28").Replace(")", "%29") + ")";
    }
    static void CheckSize(long size)
    {
        if (size <= 0 || size > MaxImage)
            throw new IOException("每张图片的大小须在 0 到 24 MB 之间，不能是空文件。");
    }
    async Task InsertImage(string extension, Func<byte[]> read)
    {
        var plan = CurrentPlan;
        string doc = file;
        extension = extension.ToLowerInvariant();
        if (!ImageExtensions.Contains(extension))
            throw new IOException("这个图片格式暂不支持，请选择 PNG、JPEG、GIF、WebP、BMP 或 AVIF。");
        string dir = null, markdown = null;
        await Task.Run(() =>
                       {
                           var bytes = read();
                           CheckSize(bytes.Length);
                           dir = ImageDirectory(plan, doc, true);
                           var name = "vellnib-" + Guid.NewGuid().ToString("N") + extension;
                           var dest = Path.Combine(dir, name);
                           markdown = ImageMarkdown(dir, name, plan);
                           string tmp = dest + ".partial";
                           using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write,
                                                              FileShare.None))
                           {
                               try
                               {
                                   stream.Write(bytes, 0, bytes.Length);
                                   stream.Flush();
                               }
                               catch
                               {
                                   stream.Dispose();
                                   File.Delete(tmp);
                                   throw;
                               }
                           }
                           try
                           {
                               File.Move(tmp, dest);
                           }
                           finally
                           {
                               if (File.Exists(tmp))
                                   File.Delete(tmp);
                           }
                       });
        lastImageFolder = dir;
        Send(new { type = "insertImages", text = markdown, folder = dir, path = doc });
    }
    async Task PasteImage(string url)
    {
        var m = Regex.Match(url, @"^data:image/(png|jpeg|gif|webp|bmp|avif);base64,");
        if (!m.Success || url.Length > MaxImage / 3 * 4 + 64)
            throw new IOException("请选择 24 MB 以内的 PNG、JPEG、GIF、WebP、BMP 或 AVIF 图片。");
        if (await PrepareImage())
            await InsertImage("." + m.Groups[1].Value,
                              () => Convert.FromBase64String(url.Substring(m.Length)));
    }
    async Task<bool> PrepareImage()
    {
        if (file != null || CurrentPlan.mode == "library")
            return true;
        string current =
            json.Deserialize<string>(await editorPage.ExecuteScriptAsync("loaded ? value() : null"));
        if (current == null || closing || shell.active != this)
            return false;
        if (Save(current, false, "先保存文档，再将图片放到文档旁"))
            return true;
        Send(new { type = "tip", text = "已取消插图，文档和图片均未保存。" });
        return false;
    }
    async Task AddImage()
    {
        using (var d = new OpenFileDialog { Filter = "图片|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp;*.avif",
                                            RestoreDirectory = true, Multiselect = true })
        {
            if (d.ShowDialog(shell) != DialogResult.OK)
                return;
            foreach (string source in d.FileNames)
                CheckSize(new FileInfo(source).Length);
            if (!await PrepareImage())
                return;
            foreach (var source in d.FileNames)
            {
                await InsertImage(Path.GetExtension(source), () => File.ReadAllBytes(source));
            }
        }
    }
}
