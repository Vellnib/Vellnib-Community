using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System;

partial class EditorTab
{

    // version-<64 hex digits>-<32 hex digits>.bin
    const int VersionFileNameLength = 8 + 64 + 1 + 32 + 4;

    static readonly byte[] Salt = Encoding.UTF8.GetBytes("VellnibCommunity.Notes.v1");
    readonly string sessionId =
        "draft-" + Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N");
    bool warned;
    readonly Dictionary<string, string> visibleEntries = new Dictionary<string, string>();
    static string EntryFile(string key)
    {
        return Path.Combine(Vault, key + ".bin");
    }
    static string DocumentKey(string path)
    {
        using (var hash = SHA256.Create()) return BitConverter
            .ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())))
            .Replace("-", "");
    }
    static void StoreEntry(string id, string name, string value)
    {
        Directory.CreateDirectory(Vault);
        byte[] packed = ProtectedData.Protect(Encoding.UTF8.GetBytes(name + "\0" + value), Salt,
                                              DataProtectionScope.CurrentUser);
        // Keep the temporary file beside the destination without repeating its long document key.
        string dest = EntryFile(id);
        string tmp = Path.Combine(Vault, ".write-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(tmp, packed);
            ReplaceFile(tmp, dest);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
    static string[] ReadEntry(string path)
    {
        if (new FileInfo(path).Length > 32 * 1024 * 1024)
            throw new IOException("副本太大");
        var raw = ProtectedData.Unprotect(File.ReadAllBytes(path), Salt, DataProtectionScope.CurrentUser);
        var parts = Encoding.UTF8.GetString(raw).Split(new[] { '\0' }, 2);
        if (parts.Length != 2)
            throw new IOException("无法读取此版本");
        return parts;
    }
    void DraftWarning()
    {
        if (warned)
            return;
        warned = true;
        Send(new { type = "tip", text = "无法保存本地恢复副本，请及时手动保存。" });
    }
    void RemoveCurrentDraft()
    {
        try
        {
            if (File.Exists(EntryFile(sessionId)))
                File.Delete(EntryFile(sessionId));
        }
        catch (Exception)
        {
            DraftWarning();
        }
    }
    void SaveDraft(string value)
    {
        if (value == baseline)
        {
            RemoveCurrentDraft();
            return;
        }
        StoreEntry(sessionId, file ?? NameOfDoc(), value);
        Send(new { type = "draftSaved" });
    }
    void RememberVersion(string path, string text)
    {
        try
        {
            string key = "version-" + DocumentKey(path) + "-";
            StoreEntry(key + Guid.NewGuid().ToString("N"), path, text);
            var dir = new DirectoryInfo(Vault);
            foreach (var f in dir.GetFiles(key + "*.bin")
                         .OrderByDescending(x => x.LastWriteTimeUtc)
                         .Skip(20))
                f.Delete();
            long used = 0;
            foreach (var f in dir.GetFiles("version-*.bin").OrderByDescending(x => x.LastWriteTimeUtc))
            {
                used += f.Length;
                if (used > 96L * 1024 * 1024)
                    f.Delete();
            }
        }
        catch (Exception)
        {
            DraftWarning();
        }
    }
    static IEnumerable<FileInfo> AvailableDrafts()
    {
        if (!Directory.Exists(Vault))
            return new FileInfo[0];
        try
        {
            var active = new HashSet<int>(
                Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName).Select(p => p.Id));
            return new DirectoryInfo(Vault)
                .GetFiles("draft-*.bin")
                .Where(f =>
                       {
                           int id;
                           return int.TryParse(f.Name.Split('-')[1], out id) && !active.Contains(id);
                       })
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ToArray();
        }
        catch (IOException)
        {
            return new FileInfo[0];
        }
        catch (UnauthorizedAccessException)
        {
            return new FileInfo[0];
        }
    }
    void SendHistory()
    {
        visibleEntries.Clear();
        var rows = new List<object>();
        var list = AvailableDrafts().ToList();
        int count = list.Count;
        if (file != null && Directory.Exists(Vault))
            list.AddRange(new DirectoryInfo(Vault)
                              .GetFiles("version-" + DocumentKey(file) + "-*.bin")
                              .OrderByDescending(f => f.LastWriteTimeUtc));
        foreach (var f in list)
        {
            bool draft = f.Name.StartsWith("draft-");
            string name = NameOfDoc();
            if (draft)
                try
                {
                    name = Path.GetFileName(ReadEntry(f.FullName)[0]);
                }
                catch (Exception)
                {
                    name = "无法读取的草稿";
                }
            string key = Guid.NewGuid().ToString("N");
            visibleEntries.Add(key, f.FullName);
            rows.Add(new { id = key, name, draft, when = f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") });
        }
        Send(new { type = "history", rows, count });
    }
    void PreviewVersion(string id)
    {
        string path;
        if (!visibleEntries.TryGetValue(id, out path))
            return;
        string text = ReadEntry(path)[1];
        Send(new { type = "previewVersion", id,
                   text = text.Length > 6000 ? text.Substring(0, 6000) + "\n…" : text });
    }
    void RemoveEntry(string id)
    {
        string path;
        if (visibleEntries.TryGetValue(id, out path))
            File.Delete(path);
    }
    void RestoreCopy(string id, string current)
    {
        string path;
        if (!visibleEntries.TryGetValue(id, out path))
            return;
        string text = ReadEntry(path)[1];
        OpenCopy(text, "已恢复为未命名副本，请另存。", current);
    }
}
