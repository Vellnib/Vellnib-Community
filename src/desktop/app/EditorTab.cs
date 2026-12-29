using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System;

partial class EditorTab : IDisposable
{
    const string Host = "vellnib-community.invalid";
    const string Filter = "Markdown 文档|*.md;*.markdown;*.mdown;*.mkd|文本文件|*.txt";
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
#if PILOT
    static readonly string Anchor = Path.Combine(Root, "local-test-data");
#elif SMOKE
    static readonly string Anchor =
        Path.Combine(Root, "testprofile",
                     Guid.Parse(Environment.GetEnvironmentVariable("VELLNIB_TEST_PROFILE")).ToString("N"));
#else
    static readonly string Anchor = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VellnibCommunity");
#endif
    static string RecentFile
    {
        get {
            return Path.Combine(Data, "recent.txt");
        }
    }
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    readonly List<string> recent = new List<string>();
    string[] files = new string[0];

    string file, startFile, baseline = "", kind = "new", newline = "\r\n";
    byte[] original;
    bool bom, ready, closing, busy;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        new DesktopApp().Run(args);
    }
    EditorTab(WorkspaceWindow owner, string arg, string mode)
    {
        shell = owner;
        startFile = arg;
        initialMode = mode;
        if (mode == "help" || mode == "examples")
            kind = mode;
        ReadRecent();
    }
    void ForwardShortcut(string shortcut)
    {
        if (!ready || closing || IsDisposed || shell.active != this)
            return;
        shell.BeginInvoke((Action)(() =>
                                   {
                                       if (!closing && shell.active == this)
                                           Send(new { type = "nativeShortcut", key = shortcut });
                                   }));
    }
    void Error(Exception e)
    {
#if SMOKE
        Fail(e.ToString());
#else
        MessageBox.Show(shell, e.Message, "Vellnib · 操作未完成", MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
#endif
    }
}
