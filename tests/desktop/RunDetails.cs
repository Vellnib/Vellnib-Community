using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task Snapshot(EditorTab t, string name)
    {
        await Task.Delay(320);
        using (var stream = File.Create(Path.Combine(check, name + ".png")))
            await t.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
    }
    void Confirm(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
        File.AppendAllText(log, name + "\n");
    }
    string testSaveChoice;

    async void RunDetailTests()
    {
        try
        {
            await TestGuide();
            await TestSourceViewport();
            await TestLocations();
            await TestRichImages();
            await TestSearchFromEditor();
            await AuditPanels();
            await TestNonDestructiveCopies();
            await TestDistinctImages();
            File.AppendAllText(log, "DETAILS OK");
            shell.EndTest();
        }
        catch (Exception e)
        {
            Fail(e.ToString());
        }
    }
}
