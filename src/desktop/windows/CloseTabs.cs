using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    sealed partial class WorkspaceWindow
    {
        // Ask every affected editor for its live contents before closing any of them.
        public async void RequestClose(EditorTab one, bool selected = false)
        {
            if (checking || exiting || active == null)
                return;
            // Ctrl+Tab followed immediately by Ctrl+W must close the requested page, never the old page.
            // Explicit close buttons keep their own tab identity. A later switch cancels a queued close.
            if (pending != null && pending.painted && switching != null)
            {
                var request = revision;
                if (selected)
                    one = pending;
                try
                {
                    await switching;
                }
                catch
                {
                    return;
                }
                if (request != revision || checking || exiting || IsDisposed || active == null)
                    return;
            }
            if (one != null && (one.IsDisposed || !tabs.Contains(one)))
                return;
            var list = one == null ? new[] { active }.Concat(tabs.Where(t => t != active)).ToArray()
                                   : new[] { one };
            bool needsNext = one == active && tabs.Count > 1;
            if (pending != null || (needsNext && !tabs.Any(t => t != one && t.painted && !t.closing)) ||
                list.Any(t => !t.ready || !t.painted || t.busy || t.closing))
            {
                if (active.ready)
                    active.Send(new { type = "tip", text = "标签页正在加载或处理文件，请稍后再关闭。" });
                return;
            }
            bool closeWindow = one == null || (tabs.Count == 1 && one.Home);
            bool needFocus = closeWindow || one == active;
            checking = true;
            try
            {
                if (needFocus)
                    web.Enabled = false;
                if (!await ConfirmTabChanges(list, closeWindow))
                    return;
                await CloseConfirmedTabs(one, list, closeWindow);
            }
            catch (Exception ex)
            {
                if (active != null)
                    active.Error(ex);
            }
            finally
            {
                checking = false;
                if (needFocus && !exiting && !IsDisposed)
                    web.Enabled = true;
                if (needFocus && !exiting && active != null && active.ready)
                    active.web.Focus();
            }
        }

        async Task<bool> ConfirmTabChanges(EditorTab[] list, bool closeWindow)
        {
            foreach (var t in list)
            {
                var data = await t.editorPage.ExecuteScriptAsync("loaded ? value() : null");
                var current = t.json.Deserialize<string>(data);
                if (current == null)
                    throw new IOException("未能读取标签页，请等待加载完成。");
                if (current != t.baseline)
                {
                    if (closeWindow && t != active)
                        await SwitchAsync(t);
                    if (!t.MayLeave(current))
                        return false;
                }
            }

            return true;
        }

        async Task CloseConfirmedTabs(EditorTab one, EditorTab[] list, bool closeWindow)
        {
            if (!closeWindow && tabs.Count == 1)
            {
                // Keep the warmed editor and its window alive. Loading clears both undo stacks.
                if (one.file != null)
                    closed.Push(one.file);
                one.ReturnHome();
                return;
            }
            EditorTab successor = null;
            if (!closeWindow && one == active)
            {
                int index = tabs.IndexOf(one);
                // Prefer the next ready page, falling back to the previous one when at the end.
                successor = tabs.Skip(index + 1)
                                .Concat(tabs.Take(index).Reverse())
                                .First(t => t.painted && !t.closing);
                await Prepare(successor, one);
            }
            foreach (var t in list)
            {
                if (t.file != null)
                    closed.Push(t.file);
                t.RemoveCurrentDraft();
                t.closing = true;
            }
            if (closeWindow)
            {
                exiting = true;
                BeginInvoke((Action)Close);
                return;
            }
            tabs.Remove(one);
            // Detach the previous surface only after its replacement has rendered.
            if (successor != null)
                Present(successor);
            else
                PaintTabs();
            one.Dispose();
        }
    }
}
