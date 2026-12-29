using System.IO;
using System.Linq;
using System;

partial class EditorTab
{
    void TrackFolder(string dir)
    {
        shell.lastFolder = dir;
        try
        {
            File.WriteAllText(FolderPath, dir);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    void ReadRecent()
    {
        try
        {
            if (!File.Exists(RecentFile))
            {
                recent.Clear();
                return;
            }
            var paths = File.ReadAllLines(RecentFile).Where(p => p.Length > 0).Take(30).ToArray();
            recent.Clear();
            recent.AddRange(paths);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
