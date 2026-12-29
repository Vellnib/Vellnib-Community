using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;

partial class EditorTab
{
    bool HandleWindowCommand(string op, string value, Dictionary<string, string> request,
                             string[] dropPaths)
    {
        switch (op)
        {
        case "home":
            shell.ShowHome(value);
            break;
        case "editing":
            if (initialMode == "home")
            {
                initialMode = "blank";
                shell.PaintTabs();
            }
            break;
        case "tab":
            shell.Switch(shell.GetTab(request["id"]));
            break;
        case "tabNext":
            shell.Step(1);
            break;
        case "tabPrevious":
            shell.Step(-1);
            break;
        case "closeTab": {
            var chosen = shell.GetTab(request["id"]);
            if (chosen != null)
                shell.BeginInvoke((Action)(() => shell.RequestClose(chosen)));
            break;
        }
        case "closeWindow":
            shell.BeginInvoke((Action)shell.Close);
            break;
        case "licenses":
            System.Diagnostics.Process.Start("explorer.exe", "\"" + Path.Combine(Root, "licenses") + "\"");
            break;
        case "ready":
            InitializeEditor(request);
            break;
        case "examples":
            shell.ShowGuide("examples");
            break;
        case "newWindow":
            new WorkspaceWindow(new string[0]).Show();
            break;
        case "nextWindow":
            shell.Step(1);
            break;
        case "dropped":
            shell.OpenMany(dropPaths, value);
            break;
        case "reopen":
            shell.Reopen();
            break;
        case "pin":
            shell.TopMost = !shell.TopMost;
            Send(new { type = "pinned", on = shell.TopMost });
            break;
        case "fullscreen":
            shell.ToggleFull();
            break;
        case "new":
            shell.Add(null, "blank");
            break;
        case "help":
            shell.ShowGuide("help");
            break;
        case "close":
            shell.BeginInvoke((Action)(() => shell.RequestClose(this, true)));
            break;
        default:
            return false;
        }
        return true;
    }

    void InitializeEditor(Dictionary<string, string> request)
    {
        if (ready)
            return;
        ready = true;
        SendPlan();
        SendStorage();
        Send(new { type = "formatsReady", formats = outputs });
#if SMOKE
        Send(new { type = "testPhase", phase = initialMode == "startup"
                                                   ? Environment.GetEnvironmentVariable("VELLNIB_PHASE")
                                                   : "child" });
#endif
        Send(new { type = "recoveryCount", count = AvailableDrafts().Count() });
        if (shell.active == this)
            web.Focus();
        if (initialMode == "startup")
        {
            if (request["id"] == "resume")
                startFile = recent.FirstOrDefault(p => File.Exists(p));
            initialMode = startFile == null ? "home" : "file";
        }
        if (startFile == null)
            LoadDoc(null, initialMode == "help", initialMode == "examples");
        else
            try
            {
                LoadDoc(startFile, false);
            }
            catch (Exception e)
            {
                Error(e);
                initialMode = "home";
                LoadDoc(null, false);
            }
        if (rootFolder != null && folderVersion == 0)
            SendFolder(true, 0, ++folderVersion);
        DeliverCopy();
        TabJump();
        shell.PaintTabs();
        if (this != shell.active && this != shell.pending)
            shell.SendTabs(this);
    }
}
