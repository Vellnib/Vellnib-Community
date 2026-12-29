using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    string rootFolder;
    int folderVersion, searchVersion;
    bool hiddenFiles;
    static string[] CollectFiles(string root, bool hidden, out int skipped)
    {
        var dirs = new Stack<string>();
        dirs.Push(root);
        var result = new List<string>();
        skipped = 0;
        while (dirs.Count > 0 && result.Count < 30000)
        {
            try
            {
                foreach (var f in new DirectoryInfo(dirs.Pop()).EnumerateFileSystemInfos())
                {
                    if ((f.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0)
                        continue;
                    if (!hidden && ((f.Attributes & FileAttributes.Hidden) != 0 || f.Name.StartsWith(".")))
                        continue;
                    if (f is DirectoryInfo)
                        dirs.Push(f.FullName);
                    else if (DocumentText.IsSupported(f.Name))
                        result.Add(f.FullName);
                    if (result.Count >= 30000)
                    {
                        skipped++;
                        break;
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                skipped++;
            }
            catch (IOException)
            {
                skipped++;
            }
        }
        return result.OrderBy(p => p, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    void SendFolder(bool background, int skipped, int version)
    {
        var offset = rootFolder.TrimEnd('\\').Length + 1;
        Send(new { type = "files", dir = rootFolder, version = version, skipped = skipped,
                   auto = background, files = files.Select(p => p.Substring(offset)).ToArray() });
    }
    async void ListFolder(string dir)
    {
        if (String.IsNullOrEmpty(dir))
            return;
        int version = ++folderVersion, skipped = 0;
        searchVersion++;
        bool hidden = hiddenFiles;
        try
        {
            var found = await Task.Run(() => CollectFiles(dir, hidden, out skipped));
            if (closing || version != folderVersion)
                return;
            rootFolder = dir;
            files = found;
            SendFolder(false, skipped, version);
        }
        catch (Exception e)
        {
            if (!closing)
                Error(e);
        }
    }
}
