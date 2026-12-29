using Microsoft.Web.WebView2.Core;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static long FolderBytes(string dir)
    {
        long bytes = 0;
        try
        {
            foreach (var f in new DirectoryInfo(dir).EnumerateFileSystemInfos())
            {
                if ((f.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;
                var file = f as FileInfo;
                if (file == null)
                    bytes += FolderBytes(f.FullName);
                else
                    bytes += file.Length;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return bytes;
    }
    readonly HashSet<string> selectedStorage = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    void SendStorage()
    {
        Send(new { type = "storagePlan", anchor = Anchor, active = storage.active,
                   plan = storage.pending ?? storage.active, pending = storage.pending != null,
                   revision = storage.revision, info = storageMessage });
    }
    void ApplyStorage(Dictionary<string, string> req)
    {
        if (req["storageRevision"] != storage.revision.ToString())
            throw new IOException("其他窗口修改了存储位置，请重新打开设置。");
        var p = new Locations { data = req["data"], history = req["history"], browser = req["browser"] };
        var known = storage.active.Paths().Concat((storage.pending ?? storage.active).Paths());
        foreach (var choice in new[] { p.data, p.history, p.browser })
        {
            if (choice != "" && !known.Contains(choice, StringComparer.OrdinalIgnoreCase) &&
                !selectedStorage.Contains(choice))
                throw new IOException("请使用「更改」选择本机文件夹。");
        }
        ValidateLocations(p, storage.active, true);
        SaveLocator(
            new LocationsFile { active = storage.active, pending = p.Matches(storage.active) ? null : p,
                                browserPid = (int)core.BrowserProcessId, revision = storage.revision + 1 });
        storageMessage = "";
        foreach (var w in Application.OpenForms.OfType<WorkspaceWindow>().ToArray())
            foreach (var t in w.tabs.Where(t => t.ready && !t.closing))
                t.SendStorage();
    }
    async Task StorageRequest(Dictionary<string, string> req)
    {
        try
        {
            string verb = req["text"];
            if (verb == "pick" || verb == "open")
            {
                int i = int.Parse(req["id"]);
                if (i < 0 || i > 2)
                    return;
                string path = storage.active.Paths()[i];
                if (verb == "open")
                {
                    if (i == 1 && !Directory.Exists(path))
                        Directory.CreateDirectory(path);
                    OpenImageDirectory(path);
                    return;
                }
                using (var picker =
                           new FolderBrowserDialog { Description = "选择本机文件夹，将在其中创建 " +
                                                                   StorageNames[i] + " 子目录。",
                                                     ShowNewFolderButton = true })
                {
                    if (picker.ShowDialog(shell) != DialogResult.OK)
                        return;
                    var folder = Path.Combine(picker.SelectedPath, StorageNames[i]);
                    if (!ValidLocalRoot(folder))
                        throw new IOException("请选择本机文件夹。");
                    selectedStorage.Add(folder);
                    Send(new { type = "storagePicked", index = i, path = folder });
                }
                return;
            }
            if (verb == "clear")
            {
                if (clearingCache)
                    throw new IOException("正在清理，请稍后再试。");
                clearingCache = true;
                try
                {
                    await core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache);
                }
                finally
                {
                    clearingCache = false;
                }
            }
            if (verb == "size" || verb == "clear")
            {
                var usage =
                    await Task.Run(() => new[] { DataFiles.Select(n => new FileInfo(Path.Combine(Data, n)))
                                                     .Where(f => f.Exists)
                                                     .Sum(f => f.Length),
                                                 FolderBytes(Vault), FolderBytes(ProfileDir) });
                Send(new { type = "storageUsage", sizes = usage, cleared = verb == "clear" });
            }
        }
        catch (Exception e)
        {
            Send(new { type = "storageError", message = e.Message });
        }
    }
}
