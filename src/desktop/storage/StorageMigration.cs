using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static string Marker(string dir, int kind)
    {
        return Path.Combine(dir, ".vellnib-location-" + kind);
    }
    static void Mark(string dir, int kind)
    {
        if (!Directory.Exists(dir))
            return;
        string marker = Marker(dir, kind);
        if (!File.Exists(marker))
            using (File.Create(marker)) {}
    }
    static void SaveLocator(LocationsFile value)
    {
        string tmp = Locator + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(value), new UTF8Encoding(false));
            ReplaceFile(tmp, Locator);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
        storage = value;
    }
    static void WaitForProfile(int pid)
    {
        if (pid <= 0)
            return;
        try
        {
            using (var child = System.Diagnostics.Process.GetProcessById(pid))
            {
                if (Same(child.ProcessName, "msedgewebview2") && !child.WaitForExit(8000))
                    throw new IOException("编辑器缓存仍被占用。请完全退出后重新选择位置。");
            }
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }
    static FileStream ReadStable(string src)
    {
        for (int i = 0;; i++)
        {
            try
            {
                return new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (IOException ex)
            {
                int code = ex.HResult & 65535;
                if (i >= 30 || (code != 32 && code != 33))
                    throw;
                Thread.Sleep(100);
            }
        }
    }
    static void CopyChecked(string src, string to, Stack<Action> undo)
    {
        var fi = new FileInfo(src);
        if ((fi.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("源目录包含链接，已取消迁移。");
        using (var a = ReadStable(src)) using (
            var b = new FileStream(to, FileMode.CreateNew, FileAccess.ReadWrite,
                                   FileShare.None)) using (var hash = SHA256.Create())
        {
            undo.Push(() => File.Delete(to));
            a.CopyTo(b);
            b.Flush();
            a.Position = b.Position = 0;
            if (!hash.ComputeHash(a).SequenceEqual(hash.ComputeHash(b)))
                throw new IOException("复制校验失败。");
        }
        File.SetLastWriteTimeUtc(to, fi.LastWriteTimeUtc);
    }
    static void CopyStorageTree(string src, string dest, int kind, Stack<Action> undo)
    {
        NoLinks(src);
        if (Directory.Exists(dest))
            throw new IOException("临时复制位置已被占用。");
        Directory.CreateDirectory(dest);
        undo.Push(() => Directory.Delete(dest));
        foreach (var f in new DirectoryInfo(src).EnumerateFileSystemInfos())
        {
            if ((f.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("存储内含目录链接，请检查后重试。");
            string path = Path.Combine(dest, f.Name);
            if (kind == 1 && !(f.Name.EndsWith(".bin", StringComparison.OrdinalIgnoreCase) &&
                               (f.Name.StartsWith("draft-") || f.Name.StartsWith("version-"))))
                continue;
            if ((f.Attributes & FileAttributes.Directory) != 0)
                CopyStorageTree(f.FullName, path, kind, undo);
            else
                CopyChecked(f.FullName, path, undo);
        }
    }
    static void MigrateLocations(Locations next)
    {
        var source = storage.active.Paths();
        var goal = next.Paths();
        ValidateLocations(next, storage.active, true);
        if (!Same(source[2], goal[2]))
            WaitForProfile(storage.browserPid);
        string suffix = ".previous-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                        Guid.NewGuid().ToString("N").Substring(0, 6);
        var undo = new Stack<Action>();
        try
        {
            if (!Same(source[0], goal[0]))
            {
                Mark(source[0], 0);
                Directory.CreateDirectory(goal[0]);
                Mark(goal[0], 0);
                foreach (string name in DataFiles)
                {
                    var src = Path.Combine(source[0], name);
                    var dst = Path.Combine(goal[0], name);
                    if (File.Exists(dst))
                    {
                        File.Move(dst, dst + suffix);
                        undo.Push(() => File.Move(dst + suffix, dst));
                    }
                    if (File.Exists(src))
                    {
                        string tmp = dst + "." + Guid.NewGuid().ToString("N") + ".tmp";
                        CopyChecked(src, tmp, undo);
                        File.Move(tmp, dst);
                        undo.Push(() => File.Move(dst, tmp));
                    }
                }
            }
            for (int i = 1; i < 3; i++)
            {
                string src = source[i], dst = goal[i];
                if (Same(src, dst))
                    continue;
                Mark(src, i);
                // Stage on the same volume, using a short sibling so deep profiles can be copied.
                string stage = Path.Combine(Path.GetDirectoryName(dst), Path.GetRandomFileName());
                if (Directory.Exists(stage) || File.Exists(stage))
                    throw new IOException("临时复制位置已被占用，请重试。");
                if (Directory.Exists(src))
                    CopyStorageTree(src, stage, i, undo);
                else
                {
                    Directory.CreateDirectory(stage);
                    undo.Push(() => Directory.Delete(stage));
                }
                var mark = Marker(stage, i);
                if (!File.Exists(mark))
                {
                    Mark(stage, i);
                    undo.Push(() => File.Delete(mark));
                }
                if (Directory.Exists(dst))
                {
                    if (Directory.EnumerateFileSystemEntries(dst).Any() && !File.Exists(Marker(dst, i)))
                        throw new IOException("目标文件夹正在使用，未替换其中内容。");
                    Directory.Move(dst, dst + suffix);
                    undo.Push(() => Directory.Move(dst + suffix, dst));
                }
                Directory.Move(stage, dst);
                undo.Push(() => Directory.Move(dst, stage));
            }
            SaveLocator(new LocationsFile { active = next, revision = storage.revision + 1 });
        }
        catch
        {
            foreach (var reverse in undo)
                try
                {
                    reverse();
                }
                catch (Exception)
                {
                }
            throw;
        }
    }
    static void PrepareStorage()
    {
        Directory.CreateDirectory(Anchor);
        if (!File.Exists(Locator))
        {
            storage = new LocationsFile();
            return;
        }
        var current = new JavaScriptSerializer().Deserialize<LocationsFile>(File.ReadAllText(Locator));
        if (current == null || current.active == null)
            throw new IOException("存储位置记录损坏。请保留原目录并修复 " + Locator);
        storage = current;
        ValidateLocations(current.active, current.active, false);
        foreach (var path in current.active.Paths())
        {
            NoLinks(path);
            if (!Directory.Exists(path) && !Within(path, Anchor))
                throw new IOException("数据位置不可用，请恢复目录后重新打开。\n" + path);
        }
        foreach (var path in current.active.Paths())
            if (Directory.Exists(path))
                Writable(path);
        if (current.pending == null)
            return;
        try
        {
            MigrateLocations(current.pending);
            storageMessage = "存储位置已更新，旧目录已保留。";
        }
        catch (Exception e)
        {
            storageMessage = "未迁移，仍使用原位置。" + e.Message;
            SaveLocator(new LocationsFile { active = current.active, revision = current.revision + 1 });
        }
    }
}
