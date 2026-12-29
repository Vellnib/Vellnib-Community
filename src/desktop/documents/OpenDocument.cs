using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    string NameOfDoc()
    {
        return file == null ? (kind == "help" ? "使用指南.md"
                               : kind == "examples"
                                   ? "语法示例.md"
                                   : (Home || initialMode == "startup" ? "未命名.md" : DraftTitle + ".md"))
                            : Path.GetFileName(file);
    }
    void RefreshDoc(bool reload, bool automatic = false)
    {
        RemoveCurrentDraft();
        dirty = false;
        startFile = null;
        if (file != null)
            initialMode = "file";
        else if (kind == "help" || kind == "examples")
            initialMode = kind;
        else if (initialMode != "home")
            initialMode = "blank";
        shell.PaintTabs();
        if (file != null)
        {
            ReadRecent();
            recent.RemoveAll(p => p.Equals(file, StringComparison.OrdinalIgnoreCase));
            recent.Insert(0, file);
            if (recent.Count > 30)
                recent.RemoveRange(30, recent.Count - 30);
            try
            {
                File.WriteAllLines(RecentFile, recent);
            }
            catch (Exception)
            {
            }
        }
        Send(new { type = reload ? "load" : "saved", automatic = automatic, name = NameOfDoc(), path = file,
                   kind = kind, mode = initialMode, text = baseline, recent = recent.ToArray() });
    }
    static string LF(string s)
    {
        return s.Replace("\r\n", "\n").Replace('\r', '\n');
    }
    void LoadDoc(string path, bool guide, bool example = false)
    {
        string text = "";
        byte[] bytes = null;
        bool sig = false;
        if (path != null)
        {
            path = Path.GetFullPath(path);
            text = DocumentText.Read(path, out bytes, out sig);
        }
        else if (guide || example)
        {
            text = File.ReadAllText(Path.Combine(Root, "ui", example ? "examples.md" : "guide.md"));
        }
        newline = path == null || text.Contains("\r\n") ? "\r\n" : "\n";
        original = bytes;
        bom = sig;
        file = path;
        baseline = LF(text);
        kind = guide ? "help" : example ? "examples" : path == null ? "new" : "file";
        RefreshDoc(true);
        if (path != null && rootFolder == null && Path.GetPathRoot(path) != Path.GetDirectoryName(path))
            ShowSiblingNotes(Path.GetDirectoryName(path));
    }

    void ShowSiblingNotes(string folder)
    {
        try
        {
            files = Directory.EnumerateFiles(folder)
                        .Where(DocumentText.IsSupported)
                        .Where(p => hiddenFiles || ((File.GetAttributes(p) & FileAttributes.Hidden) == 0 &&
                                                    !Path.GetFileName(p).StartsWith(".")))
                        .Take(30000)
                        .OrderBy(p => p)
                        .ToArray();
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        rootFolder = folder;
        Send(new { type = "files", dir = rootFolder, version = ++folderVersion, skipped = 0, auto = true,
                   files = files.Select(p => Path.GetFileName(p)).ToArray() });
    }

    void ReloadDoc(string value)
    {
        if (file == null)
        {
            Send(new { type = "tip", text = "当前文档尚未保存" });
            return;
        }
        if (value != baseline &&
            MessageBox.Show(shell, "重新读取磁盘上的文件会丢弃尚未保存的修改。继续吗？", AppTitle,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        LoadDoc(file, false);
    }
    int comparison;
    async void CheckExternal()
    {
        if (!ready || busy || closing || file == null || original == null)
            return;
        string path = file;
        var saved = original;
        int request = ++comparison;
        try
        {
            bool changed =
                await Task.Run(() => !File.Exists(path) || new FileInfo(path).Length != saved.Length ||
                                     !saved.SequenceEqual(File.ReadAllBytes(path)));
            if (changed && !closing && !IsDisposed && request == comparison && file == path &&
                original == saved)
                Send(new { type = "external" });
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
