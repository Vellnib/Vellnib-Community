using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    readonly WorkspaceWindow shell;
    readonly string tabKey = Guid.NewGuid().ToString("N");
    bool dirty, painted;
    string initialMode, copyText, copyMessage;
    int unnamed;
    int paintToken;
    TaskCompletionSource<bool> resumeSignal;
    void OnResumed(string token)
    {
        if (resumeSignal != null && token == paintToken.ToString())
            resumeSignal.TrySetResult(true);
    }
    async Task AwaitPaint()
    {
        // Apply the new list and sidebar layout before showing the document.
        var signal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        resumeSignal = signal;
        Send(new { type = "resumeTab", token = (++paintToken).ToString() });
        // Chromium may throttle frames for an occluded or minimized window.
        await Task.WhenAny(signal.Task, Task.Delay(125));
        if (signal == resumeSignal)
            resumeSignal = null;
    }
    string DraftTitle
    {
        get {
            if (unnamed == 0)
                unnamed = ++shell.nextDraft;
            return "未命名 " + unnamed;
        }
    }
    string TabLabel
    {
        get {
            if (Home || initialMode == "startup" && !ready)
                return "起始页";
            if (TabPath != null)
                return Path.GetFileName(TabPath);
            return kind == "new" ? DraftTitle : NameOfDoc();
        }
    }
    int jumpLine;
    string jumpQuery = "";
    string TabPath
    {
        get {
            return file ?? startFile;
        }
    }
    bool Home
    {
        get {
            return initialMode == "home" && file == null && !dirty;
        }
    }
    void SetDirty(bool state)
    {
        dirty = state;
        shell.PaintTabs();
    }
    void TabJump()
    {
        if (jumpLine > 0 && ready)
        {
            Send(new { type = "jump", line = jumpLine, query = jumpQuery });
            jumpLine = 0;
        }
    }
    void OpenCopy(string text, string message, string current = null)
    {
        // Never replace the source document or a changed draft. Only a known-empty view is reusable.
        if (current == "" && shell.active == this && file == null && baseline == "" && !dirty)
        {
            initialMode = "blank";
            copyText = text;
            copyMessage = message;
            LoadDoc(null, false);
            DeliverCopy();
        }
        else
            shell.Add(null, "blank", text: text, message: message);
    }
    void DeliverCopy()
    {
        if (copyText == null)
            return;
        var content = copyText;
        copyText = null;
        Send(new { type = "import", text = content });
        SetDirty(content != baseline);
        try
        {
            SaveDraft(content);
        }
        catch (Exception)
        {
            DraftWarning();
            return;
        }
        Send(new { type = "tip", text = copyMessage });
        copyMessage = null;
    }
    void ReturnHome()
    {
        initialMode = "home";
        unnamed = 0;
        ReadRecent();
        LoadDoc(null, false);
        Send(new { type = "recoveryCount", count = AvailableDrafts().Count() });
    }
}
