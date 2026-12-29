using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    async void HandleRequest(string message, string[] dropPaths)
    {
        if (closing || IsDisposed)
            return;
        Dictionary<string, string> request;
        try
        {
            request = json.Deserialize<Dictionary<string, string>>(message);
        }
        catch (Exception)
        {
            return;
        }
        if (request == null || !request.ContainsKey("op") || !request.ContainsKey("text"))
            return;

        string op = request["op"];
        string value = request["text"];
        if (String.IsNullOrEmpty(op) || value == null)
            return;
        if (op == "storage" && ready)
        {
            await StorageRequest(request);
            return;
        }
        // Frame acknowledgements must reach the switcher while a document command is awaiting it.
        if (HandleNotification(op, value, request))
            return;
        if (busy)
        {
            if (op == "auto")
                Send(new { type = "retryAuto" });
            else
            {
                Send(new { type = "tip", text = "正在处理上一项操作，请稍后重试。" });
                Send(new { type = "done", operation = op });
            }
            return;
        }

        busy = true;
        try
        {
#if SMOKE
            if (await HandleTestCommand(op, value, request))
                return;
#endif
            if (HandleWindowCommand(op, value, request, dropPaths))
                return;
            if (HandleDocumentCommand(op, value, request))
                return;
            await HandleTransferCommand(op, value, request);
        }
        catch (Exception ex)
        {
#if SMOKE
            Fail(ex.ToString());
#else
            if (op == "image" || op == "pasteImage" || op == "paste")
                Send(new { type = "imageError", message = ex.Message });
            else
                Error(ex);
#endif
        }
        finally
        {
            busy = false;
            if (!closing && ready)
                Send(new { type = "done", operation = op });
        }
    }

    bool HandleNotification(string op, string value, Dictionary<string, string> request)
    {
        switch (op)
        {
        case "painted":
            shell.FrameReady(this);
            return true;
        case "resumed":
            OnResumed(value);
            return true;
        case "dirty":
            SetDirty(value == "1");
            return true;
        case "surface":
            Color surface = value == "dark"   ? Color.FromArgb(23, 33, 32)
                            : value == "warm" ? Color.FromArgb(255, 251, 242)
                                              : Color.White;
            if (shell.active == this)
                web.DefaultBackgroundColor = shell.BackColor = surface;
            return true;
        case "draft":
            try
            {
                if ((file ?? "") == request["id"])
                    SaveDraft(value);
            }
            catch (Exception)
            {
                DraftWarning();
            }
            return true;
        default:
            return false;
        }
    }
}
