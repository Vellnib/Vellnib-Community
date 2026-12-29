using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    const int MaxImage = 24 * 1024 * 1024;
    const string MediaRoute = "/.vellnib-media";
    static readonly string[] ImageExtensions = { ".png", ".jpg",  ".jpeg", ".gif",
                                                 ".bmp", ".webp", ".avif" };
    static readonly Regex ManagedImage = new Regex(
        @"^(?:vellnib|moyin)-[a-f0-9]{32}\.(png|jpe?g|gif|bmp|webp|avif)$", RegexOptions.IgnoreCase);
    static readonly Regex DeviceName =
        new Regex(@"^(CON|NUL|PRN|AUX|COM[1-9]|LPT[1-9])(?:\.|$)", RegexOptions.IgnoreCase);
    sealed class ImagePlan
    {
        public string mode = "folder", folder = "assets", library = "";
        public string[] roots = new string[0];
        public ImagePlan() {}
    }
    static ImagePlan imagePlan;
    static string PlanFile
    {
        get {
            return Path.Combine(Data, "image-settings.json");
        }
    }
    static int planRevision;
    string pickedLibrary = "", lastImageFolder;
    static bool ValidPart(string part)
    {
        return !String.IsNullOrWhiteSpace(part) && part == part.Trim() && !part.EndsWith(".") &&
               part.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !DeviceName.IsMatch(part);
    }
    static bool ValidLocalRoot(string path)
    {
        return !String.IsNullOrEmpty(path) && Regex.IsMatch(path, @"^[A-Za-z]:\\") &&
               path.IndexOf(':', 2) < 0 &&
               String.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase);
    }
    static void CheckPlan(ImagePlan p)
    {
        if (!new[] { "folder", "beside", "sidecar", "library" }.Contains(p.mode))
            throw new IOException("请选择图片保存方式。");
        if (!ValidPart(p.folder) || p.folder.Length > 80)
            throw new IOException("请输入一个有效的文件夹名，不能包含斜杠、冒号或末尾的点。");
        if (p.mode == "library" && !ValidLocalRoot(p.library))
            throw new IOException("请选择本机磁盘上的图片库文件夹。");
    }
    static ImagePlan CurrentPlan
    {
        get {
            if (imagePlan != null)
                return imagePlan;
            try
            {
                if (File.Exists(PlanFile))
                {
                    var p = new JavaScriptSerializer().Deserialize<ImagePlan>(File.ReadAllText(PlanFile));
                    CheckPlan(p);
                    p.roots = (p.roots ?? new string[0]).Where(ValidLocalRoot).ToArray();
                    imagePlan = p;
                }
            }
            catch (Exception)
            {
                planReadError = true;
            }
            return imagePlan ?? (imagePlan = new ImagePlan());
        }
    }
    static bool planReadError;
    void SendPlan()
    {
        var p = CurrentPlan;
        Send(new { type = "imagePlan", mode = p.mode, folder = p.folder, library = p.library,
                   revision = planRevision, warning = planReadError });
    }
    ImagePlan PendingPlan(Dictionary<string, string> req)
    {
        var p = new ImagePlan { mode = req["text"], folder = req["folder"], library = req["library"],
                                roots = CurrentPlan.roots };
        CheckPlan(p);
        if (!String.IsNullOrEmpty(p.library) && p.library != CurrentPlan.library &&
            p.library != pickedLibrary)
            throw new IOException("请通过「选择文件夹」指定图片库。");
        if (p.mode == "library")
        {
            if (!Directory.Exists(p.library))
                throw new IOException("无法访问这个图片库，请检查磁盘或重新选择文件夹。");
            RejectLink(p.library);
            p.roots =
                p.roots.Concat(new[] { p.library }).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        return p;
    }
    void StorePlan(ImagePlan p)
    {
        string tmp = PlanFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, json.Serialize(p), new UTF8Encoding(false));
            ReplaceFile(tmp, PlanFile);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
        imagePlan = p;
        planRevision++;
        planReadError = false;
        foreach (var w in Application.OpenForms.OfType<WorkspaceWindow>().ToArray())
            foreach (var t in w.tabs.Where(t => t.ready && !t.closing))
                t.SendPlan();
    }
    void ImageSettings(Dictionary<string, string> req)
    {
        string op = req["op"];
        try
        {
            if (op == "imageReveal")
            {
                if (String.IsNullOrEmpty(lastImageFolder) || !Directory.Exists(lastImageFolder))
                    throw new IOException("找不到刚才的图片目录。");
                OpenImageDirectory(lastImageFolder);
                return;
            }
            if (op == "imageBrowse")
            {
                using (var d = new FolderBrowserDialog { Description =
                                                             "选择固定图片库。只会在插入图片时写入文件。",
                                                         ShowNewFolderButton = true })
                {
                    if (Directory.Exists(CurrentPlan.library))
                        d.SelectedPath = CurrentPlan.library;
                    if (d.ShowDialog(shell) != DialogResult.OK)
                        return;
                    if (!ValidLocalRoot(d.SelectedPath))
                        throw new IOException("请选择有盘符的本机文件夹。");
                    RejectLink(d.SelectedPath);
                    pickedLibrary = d.SelectedPath;
                    Send(new { type = "libraryPicked", path = pickedLibrary });
                }
                return;
            }
            if (op == "imageApply" && req.ContainsKey("storageRevision"))
            {
                bool changeImages = req["changeImages"] == "1";
                if (changeImages && req["id"] != planRevision.ToString())
                    throw new IOException("其他窗口已修改图片设置，请重新打开设置。");
                var images = changeImages ? PendingPlan(req) : null;
                var previous = storage;
                try
                {
                    ApplyStorage(req);
                }
                catch (Exception e)
                {
                    Send(new { type = "storageApplyError", message = e.Message });
                    return;
                }
                if (changeImages)
                {
                    try
                    {
                        StorePlan(images);
                    }
                    catch
                    {
                        SaveLocator(previous);
                        foreach (var w in Application.OpenForms.OfType<WorkspaceWindow>().ToArray())
                            foreach (var t in w.tabs.Where(t => t.ready && !t.closing))
                                t.SendStorage();
                        throw;
                    }
                }
                Send(new { type = "imageApplied", storageApplied = true,
                           pending = storage.pending != null });
                return;
            }
            var p = PendingPlan(req);
            if (op == "imageApply")
            {
                if (req["id"] != planRevision.ToString())
                    throw new IOException("其他窗口已修改图片设置，请取消后重新打开设置。");
                StorePlan(p);
                Send(new { type = "imageApplied" });
            }
            else
            {
                string dir = ImageDirectory(p, file, false);
                if (!Directory.Exists(dir))
                    throw new IOException("当前目录还不存在，首次插入图片时会自动创建。");
                OpenImageDirectory(dir);
            }
        }
        catch (Exception e)
        {
            Send(new { type = op == "imageReveal" ? "tip" : "imageSettingsError", message = e.Message,
                       text = e.Message });
        }
    }
    static void OpenImageDirectory(string dir)
    {
        RejectLink(dir);
        System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true, Verb = "open" });
    }
}
