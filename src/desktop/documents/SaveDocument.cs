using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static void ReplaceFile(string temp, string path)
    {
        if (File.Exists(path))
            File.Replace(temp, path, null);
        else
            File.Move(temp, path);
    }
    void WriteDoc(string path, string value, bool automatic = false)
    {
        string normalized = LF(value);
        if (path == file && original != null && baseline != normalized)
            RememberVersion(path, baseline);
        byte[] bytes = DocumentText.Encode(normalized, newline, bom);
        string temp =
            Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temp, bytes);
            ReplaceFile(temp, path);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
        file = path;
        original = bytes;
        baseline = normalized;
        kind = "file";
        RefreshDoc(false, automatic);
    }
    bool Save(string value, bool saveAs, string title = "保存文档")
    {
        string path = file;
        if (saveAs || path == null)
        {
#if SMOKE
            if (testSaveChoice != null)
            {
                path = testSaveChoice;
                testSaveChoice = null;
                if (path.Length == 0)
                    return false;
            }
            else
#endif
                using (var dialog = new SaveFileDialog {
                    Title = title, Filter = Filter, DefaultExt = "md", FileName = NameOfDoc(),
                    InitialDirectory = file == null ? "" : Path.GetDirectoryName(file),
                    RestoreDirectory = true
                })
                {
                    if (dialog.ShowDialog(shell) != DialogResult.OK)
                        return false;
                    path = dialog.FileName;
                    if (!DocumentText.IsSupported(path))
                        throw new IOException("请保存为 Markdown 或 TXT 文件。");
                }
        }
        var other = shell.FindDoc(path);
        if (other != null && other != this)
            throw new IOException("目标文件已在另一个标签中打开，请选择其他文件名。");
        if (path.Equals(file, StringComparison.OrdinalIgnoreCase) &&
            (!File.Exists(path) || !original.SequenceEqual(File.ReadAllBytes(path))))
        {
            if (MessageBox.Show(shell,
                                "文件已被其他程序修改或删除。仍要用当前内容覆盖吗？\n选择“否”可返回编辑器" +
                                "，再用“另存为”保留两个版本。",
                                "Vellnib", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return false;
        }
        SaveTo(path, value);
        return true;
    }
    void SaveTo(string path, string value)
    {
        var created = new List<string>();
        try
        {
            CopyLinkedImages(file, path, value, created);
            WriteDoc(path, value);
        }
        catch
        {
            if (file != path)
                foreach (var copy in created)
                    try
                    {
                        File.Delete(copy);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
            throw;
        }
    }
    bool MayLeave(string value)
    {
        if (value == baseline)
            return true;
#if SMOKE
        if (new[] { "tabs", "motion" }.Contains(Environment.GetEnvironmentVariable("VELLNIB_PHASE")))
        {
            cancelPromptCount++;
            return false;
        }
#endif
        var r = MessageBox.Show(shell, "是否保存对「" + NameOfDoc() + "」的修改？", "Vellnib",
                                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return r == DialogResult.No || (r == DialogResult.Yes && Save(value, false));
    }

    void SaveAuto(string text, string expected)
    {
        if (file == null || file != expected || text == baseline)
            return;
        if (!File.Exists(file) || !original.SequenceEqual(File.ReadAllBytes(file)))
        {
            Send(new { type = "conflict" });
            return;
        }
        WriteDoc(file, text, true);
    }
}
