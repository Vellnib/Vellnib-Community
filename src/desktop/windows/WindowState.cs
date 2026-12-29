using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
#if PILOT
    const string AppTitle = "Vellnib 本机验收";
#else
    const string AppTitle = "Vellnib Community";
#endif

    static string StatePath
    {
        get {
            return Path.Combine(Data, "window.txt");
        }
    }
    static string FolderPath
    {
        get {
            return Path.Combine(Data, "folder.txt");
        }
    }
    sealed partial class WorkspaceWindow
    {
        void RestoreWindow()
        {
#if PILOT
            Size = new System.Drawing.Size(1090, 754);
#elif !SMOKE
            WindowState = FormWindowState.Maximized;
            try
            {
                if (File.Exists(StatePath))
                {
                    var a = File.ReadAllLines(StatePath);
                    if (a.Length == 5 && a[0] == "normal")
                    {
                        var rect = new System.Drawing.Rectangle(int.Parse(a[1]), int.Parse(a[2]),
                                                                int.Parse(a[3]), int.Parse(a[4]));
                        if (Screen.AllScreens.Any(s => s.WorkingArea.Contains(rect)))
                        {
                            StartPosition = FormStartPosition.Manual;
                            WindowState = FormWindowState.Normal;
                            Bounds = rect;
                        }
                    }
                }
                if (File.Exists(FolderPath))
                    lastFolder = File.ReadAllText(FolderPath);
            }
            catch (Exception)
            {
            }
            FormClosed += (s, e) =>
            {
                try
                {
                    var b = Bounds;
                    File.WriteAllLines(StatePath,
                                       new[] { WindowState == FormWindowState.Normal ? "normal" : "max",
                                               b.Left.ToString(), b.Top.ToString(), b.Width.ToString(),
                                               b.Height.ToString() });
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            };
#endif
        }

        FormWindowState previousState;
        public void ToggleFull()
        {
            if (FormBorderStyle != FormBorderStyle.None)
            {
                previousState = WindowState;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = previousState;
            }
        }
    }
}
