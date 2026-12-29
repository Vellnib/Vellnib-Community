using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    bool HandleDocumentCommand(string op, string value, Dictionary<string, string> request)
    {
        switch (op)
        {
        case "history":
            SendHistory();
            break;
        case "previewVersion":
            PreviewVersion(request["id"]);
            break;
        case "recover":
            RestoreCopy(request["id"], value);
            break;
        case "removeVersion":
            RemoveEntry(request["id"]);
            SendHistory();
            break;
        case "clearList":
            if (File.Exists(RecentFile))
                File.Delete(RecentFile);
            recent.Clear();
            Send(new { type = "listCleared" });
            break;
        case "reload":
            ReloadDoc(value);
            break;
        case "openParent":
            if (file != null)
                System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + file + "\"");
            else
                Send(new { type = "tip", text = "请先保存文档" });
            break;
        case "save":
        case "as":
            Save(value, op == "as");
            break;
        case "auto":
            SaveAuto(value, request["id"]);
            break;
        case "scan":
            hiddenFiles = value == "1";
            if (ready)
                ListFolder(rootFolder);
            break;
        case "search":
            SearchNotes(value, request["id"]);
            break;
        case "open":
            ChooseDocuments(value);
            break;
        case "folder":
            ChooseWorkspace();
            break;
        case "item":
            OpenSearchItem(request, value);
            break;
        case "recent":
            string path = request["id"];
            if (!recent.Contains(path))
                break;
            shell.Open(path, value);
            break;
        default:
            return false;
        }
        return true;
    }

    void ChooseDocuments(string value)
    {
        using (var d = new OpenFileDialog { Filter = Filter, Multiselect = true, RestoreDirectory = true })
        {
            if (d.ShowDialog(shell) == DialogResult.OK)
                shell.OpenMany(d.FileNames, value);
        }
    }

    void ChooseWorkspace()
    {
        using (var d = new FolderBrowserDialog { Description = "打开文件夹，列出其中的 Markdown 和文本文件",
                                                 ShowNewFolderButton = false })
        {
            if (shell.lastFolder != null && Directory.Exists(shell.lastFolder))
                d.SelectedPath = shell.lastFolder;
            if (d.ShowDialog(shell) == DialogResult.OK)
            {
                TrackFolder(d.SelectedPath);
                ListFolder(d.SelectedPath);
            }
        }
    }

    void OpenSearchItem(Dictionary<string, string> request, string value)
    {
        string[] ids = request["id"].Split(':');
        int index;
        if (ids.Length < 2 || ids[0] != folderVersion.ToString() || !int.TryParse(ids[1], out index) ||
            index < 0 || index >= files.Length)
        {
            Send(new { type = "tip", text = "文件列表已更新，请重新选择" });
            return;
        }
        shell.Open(files[index], value, ids.Length == 3 ? int.Parse(ids[2]) : 0,
                   request.ContainsKey("query") ? request["query"] : "");
    }
}
