using System.IO;
using System.Linq;
using System;

partial class EditorTab
{
    // The tiny locator never moves. Each path is resolved only by the primary process.
    sealed class Locations
    {
        public string data = "", history = "", browser = "";
        public Locations() {}
        public string Home()
        {
            return String.IsNullOrEmpty(data) ? Anchor : data;
        }
        public string History()
        {
            return String.IsNullOrEmpty(history) ? Path.Combine(Home(), "Versions") : history;
        }
        public string Browser()
        {
            return String.IsNullOrEmpty(browser) ? Path.Combine(Home(), "WebView") : browser;
        }
        public string[] Paths()
        {
            return new[] { Home(), History(), Browser() };
        }
        public bool Matches(Locations b)
        {
            return b != null && Same(data, b.data) && Same(history, b.history) && Same(browser, b.browser);
        }
    }
    sealed class LocationsFile
    {
        public Locations active = new Locations(), pending;
        public int revision, browserPid;
        public LocationsFile() {}
    }
    static LocationsFile storage = new LocationsFile();
    static string storageMessage = "";
    static bool clearingCache, storageNotified;
    static string Locator
    {
        get {
            return Path.Combine(Anchor, "locations-v1.json");
        }
    }
    static string Data
    {
        get {
            return storage.active.Home();
        }
    }
    static string Vault
    {
        get {
            return storage.active.History();
        }
    }
    static string ProfileDir
    {
        get {
            return storage.active.Browser();
        }
    }
    static readonly string[] DataFiles = { "recent.txt", "window.txt", "folder.txt", "image-settings.json",
                                           "pandoc-path.txt" };
    static readonly string[] StorageNames = { "VellnibCommunity", "VellnibCommunity-History",
                                              "VellnibCommunity-WebView" };
    static bool Same(string a, string b)
    {
        return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
    static bool Within(string a, string root)
    {
        return Same(a, root) || a.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    }
    static void NoLinks(string dir)
    {
        for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
        {
            if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("请选择普通本机文件夹，不能使用目录链接。");
        }
    }
    static void Writable(string dir)
    {
        NoLinks(dir);
        if (!Directory.Exists(dir))
            throw new IOException("位置不可用，请检查磁盘或重新选择。");
        string probe = Path.Combine(dir, ".vellnib-check-" + Guid.NewGuid().ToString("N"));
        using (var f = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1,
                                      FileOptions.DeleteOnClose)) f.WriteByte(1);
    }
    static void ValidateLocations(Locations p, Locations from, bool checkWrite)
    {
        var target = p.Paths();
        var old = from.Paths();
        // The legacy .NET file APIs limit normal Win32 paths to 259 characters.
        if (checkWrite && !Same(old[1], target[1]) && target[1].Length + 1 + VersionFileNameLength > 259)
            throw new IOException("历史版本的文件路径过长。请为草稿与历史选择更短的目录。");
        for (int i = 0; i < 3; i++)
        {
            var path = target[i];
            string custom = new[] { p.data, p.history, p.browser }[i];
            if (!String.IsNullOrEmpty(custom))
            {
                if (!ValidLocalRoot(path) || !Same(Path.GetFileName(path), StorageNames[i]) ||
                    path.Length > 145 || new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Fixed)
                    throw new IOException("请选择路径较短的本机固定磁盘文件夹。");
#if SMOKE
                var install = Root.TrimEnd('\\');
#else
                var install = Path.GetDirectoryName(Root.TrimEnd('\\'));
#endif
                if (Within(path, install) || Within(install, path) || Within(path, Anchor) ||
                    Within(Anchor, path))
                    throw new IOException("请在安装目录和原始数据目录以外选择位置。");
                NoLinks(path);
            }
            if (i > 0 && !String.IsNullOrEmpty(custom) &&
                (Within(path, target[0]) || Within(target[0], path)))
                throw new IOException("独立位置不能嵌套在应用数据目录内，请选择同级目录或使用跟随。");
            if (i == 2 && (Within(path, target[1]) || Within(target[1], path)))
                throw new IOException("缓存和历史目录不能互相包含。");
            if (Same(path, old[i]))
                continue;
            foreach (var other in old)
            {
                if (Within(path, other) || Within(other, path))
                {
                    // Changing the home also carries its two standard children.
                    if ((Same(path, old[0]) || Within(path, old[0])) && Same(old[0], target[0]) &&
                        String.IsNullOrEmpty(custom))
                        continue;
                    throw new IOException("请勿将新目录放在当前使用的位置内，或选择其上级目录。");
                }
            }
            if (!checkWrite)
                continue;
            if (File.Exists(path))
                throw new IOException("目标路径已有同名文件。");
            var parent = Directory.GetParent(path);
            if (Directory.Exists(path))
            {
                NoLinks(path);
                if (!Same(path, Anchor) && Directory.EnumerateFileSystemEntries(path).Any() &&
                    !File.Exists(Marker(path, i)))
                    throw new IOException("目标文件夹已有其他内容，请选择另一个位置。");
                Writable(path);
            }
            if (parent != null && (!String.IsNullOrEmpty(custom) || Directory.Exists(parent.FullName)))
                Writable(parent.FullName);
        }
    }
}
