using Microsoft.Web.WebView2.Core;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;
partial class EditorTab
{
    static string check = Path.GetFullPath(Path.Combine(Root, ".."));
    static string log = Path.Combine(
        check, (Environment.GetEnvironmentVariable("VELLNIB_PHASE") ?? "").StartsWith("storage")
                   ? "storage-result.txt"
               : Environment.GetEnvironmentVariable("VELLNIB_PHASE") == "motion"  ? "motion-result.txt"
               : Environment.GetEnvironmentVariable("VELLNIB_PHASE") == "details" ? "details-result.txt"
               : Environment.GetEnvironmentVariable("VELLNIB_PHASE") == "tabs"    ? "tabs-result.txt"
                                                                                : "result.txt");
    Timer watchdog = new Timer { Interval = 100000 };
    void InitTest()
    {
        if (log.EndsWith("storage-result.txt"))
            File.AppendAllText(log, "\n" + Environment.GetEnvironmentVariable("VELLNIB_PHASE") + "\n");
        else
            File.WriteAllText(log, "starting\n");
        watchdog.Tick += (s, e) => Fail("timeout");
        watchdog.Start();
    }
    void Fail(string text)
    {
        File.AppendAllText(log, "FAIL " + text);
        Environment.Exit(2);
    }
    async Task RunTest(string data)
    {
        File.AppendAllText(log, data + "\n");
        if (data == "guideFixture")
        {
            LoadDoc(null, true);
            Send(new { type = "continue" });
            return;
        }
#if MOTION
        if (data == "startMotion")
        {
            shell.BeginInvoke((Action)RunMotionTests);
            return;
        }
#endif
        if (data == "startDetails")
        {
            shell.BeginInvoke((Action)RunDetailTests);
            return;
        }
        if (data == "startStorage")
        {
            shell.BeginInvoke((Action)RunStorageTests);
            return;
        }
        if (data == "startTabs")
        {
            shell.BeginInvoke((Action)RunTabTests);
            return;
        }
        if (data == "terminateTestSession")
        {
            if (!File.Exists(EntryFile(sessionId)))
                Fail("missing draft on crash");
            Environment.Exit(0);
        }
        if (data == "relaunchVerified")
        {
            Send(new { type = "continue" });
            return;
        }
        if (data == "wide" || data == "resetSize")
        {
            shell.ClientSize = data == "wide" ? new Size(2560, 1320) : new Size(1536, 960);
            Send(new { type = "continue" });
            return;
        }
        if (data == "plugin")
        {
            if (DetectPlugin(new[] { Path.Combine(check, "missing-test", "pandoc.exe") }))
                Fail("missing Pandoc accepted");
            SendFormats();
            Send(new { type = "continue" });
            return;
        }
        if (data == "longTest")
        {
            await CaptureDocument("png", Path.Combine(check, "long.png"));
            Send(new { type = "continue" });
            return;
        }
        if (data == "boot")
            return;
        if (data == "folderTest")
        {
            // Exercise an empty tab here. DetailTests also covers searching from an edited tab.
            LoadDoc(null, false);
            string dir = Path.Combine(check, "笔记本");
            Directory.CreateDirectory(Path.Combine(dir, "项目记录"));
            File.WriteAllText(Path.Combine(dir, "项目记录", "开会.md"), "# 会议纪要\n\nVellnib的文件检索");
            File.WriteAllText(Path.Combine(dir, "文稿.md"), "文稿");
            File.WriteAllText(Path.Combine(dir, "任务.txt"), "提醒");
            ListFolder(dir);
            return;
        }
        if (data == "checkRecovery")
        {
            string target = EntryFile(sessionId);
            if (!File.Exists(target) || !ReadEntry(target) [1].Contains("再编辑"))
                Fail("draft persistence");
            if (Encoding.UTF8.GetString(File.ReadAllBytes(target)).Contains("再编辑"))
                Fail("not protected");
            StoreEntry("draft-2147483646-" + Guid.NewGuid().ToString("N"), "意外退出.md", "临时草稿内容");
            if (AvailableDrafts().Count() != 1)
                Fail("draft isolation");
            Send(new { type = "continue" });
            return;
        }
        if (data == "verifyRestoredTab")
        {
            await Until(() => shell.active != this && shell.pending == null && shell.active.painted,
                        "independent history tab");
            var copy = shell.active;
            await CheckJS(copy,
                          "!currentPath&&lastDirty&&value().includes('再编辑')&&!value().includes('" +
                          "自动保存')&&value()!==original",
                          "restore copy");
            Confirm(file != null && baseline.Contains("自动保存") && LF(File.ReadAllText(file)) == baseline,
                    "source saved on disk after recovery");
            await copy.editorPage.ExecuteScriptAsync("act('home')");
            await Until(() => shell.active.Home && shell.pending == null && shell.active.painted,
                        "independent start page");
            var home = shell.active;
            await CheckJS(home, "!homePage.hidden && !currentPath && recentNotes.length>0", "return home");
            await home.editorPage.ExecuteScriptAsync("act('clearList')");
            await CheckJS(
                home,
                "recentNotes.length===0&&$('#homeNotes').childElementCount===2&&$('#clearButton').hidden",
                "recent cleanup and first steps");
            await shell.SwitchAsync(copy);
            await CheckJS(copy, "!currentPath&&lastDirty&&value().includes('再编辑')",
                          "restored tab stays open");
            await shell.SwitchAsync(this);
            await CheckJS(this, "!!currentPath&&!lastDirty&&recentNotes.length===0", "original stays open");
            Send(new { type = "continue" });
            return;
        }
        if (data == "disk")
        {
            string sample = Path.Combine(check, "本地测试.md");
            string content = "# 测试\n\n中文 **文字**\n\n无末尾换行";
            WriteDoc(sample, content);
            LoadDoc(sample, false);
            if (baseline != content)
                Fail("readback");
            Send(new { type = "disk" });
            return;
        }
        using (var stream = File.Create(Path.Combine(check, data + ".png")))
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
        if (data == "print")
        {
            string pdf = Path.Combine(check, "export.pdf");
            if (!await core.PrintToPdfAsync(pdf))
                Fail("pdf");
            File.AppendAllText(log, "OK " + new FileInfo(pdf).Length);
            closing = true;
            shell.EndTest();
        }
        else
            Send(new { type = "continue" });
    }
}
