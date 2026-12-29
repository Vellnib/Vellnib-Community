using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    sealed partial class WorkspaceWindow
    {
        // Keep the current document in front until its replacement is ready.
        public void FrameReady(EditorTab target)
        {
            if (target.painted || target.closing || !tabs.Contains(target))
                return;
            target.painted = true;
            if (!storageNotified && storageMessage.Length > 0)
            {
                storageNotified = true;
                target.Send(new { type = "tip", text = storageMessage });
            }
            if (target == pending && !checking)
                Switch(target);
            else
            {
                PaintTabs();
            }
        }

        Task switching;
        public async void Switch(EditorTab target)
        {
            if (checking || exiting || target == null || target.closing || !tabs.Contains(target))
                return;
            if (target == pending && (!target.painted || target.resumeSignal != null))
                return;
            try
            {
                switching = SwitchAsync(target);
                await switching;
            }
            catch (Exception ex)
            {
                if (!exiting && active != null && !IsDisposed)
                    active.Error(ex);
            }
        }
        int revision;
        public async Task SwitchAsync(EditorTab target)
        {
            if (target == null || target.closing || !tabs.Contains(target) || exiting)
                return;
            if (target == pending && (!target.painted || target.resumeSignal != null))
                return;
            int request = ++revision;
            pending = null;
            if (active != null && active != target)
            {
                if (!target.painted)
                {
                    pending = target;
                    PaintTabs();
                    return;
                }
                pending = target;
                try
                {
                    await Prepare(target, null);
                }
                finally
                {
                    if (request == revision)
                        pending = null;
                }
                if (request != revision || target.closing || IsDisposed || exiting)
                    return;
            }
            Present(target);
        }
        async Task Prepare(EditorTab target, EditorTab remove)
        {
            SendTabs(target, remove);
            await target.AwaitPaint();
        }
        void Present(EditorTab target)
        {
            var previous = active;
            if (previous != null && previous != target && previous.rootFolder != null &&
                (previous.files != target.files || previous.rootFolder != target.rootFolder))
            {
                target.rootFolder = previous.rootFolder;
                target.files = previous.files;
                target.hiddenFiles = previous.hiddenFiles;
                target.searchVersion++;
                if (target.ready)
                    target.SendFolder(true, 0, ++target.folderVersion);
            }
            active = target;
            WindowMessage(new { type = "front", id = target.tabKey });
            if (target.ready)
            {
                target.ReadRecent();
                target.Send(new { type = "tabActive", recent = target.recent.ToArray(), pinned = TopMost });
                target.web.Focus();
                target.CheckExternal();
            }
            PaintTabs();
        }
        public void Step(int delta)
        {
            if (tabs.Count > 1)
                Switch(tabs[(tabs.IndexOf(pending ?? active) + tabs.Count + delta) % tabs.Count]);
        }
        public void PaintTabs()
        {
            if (exiting || active == null || active.closing)
                return;
            Text = (tabs.Any(t => t.dirty) ? "●  " : "") + (active.Home ? "起始页" : active.NameOfDoc()) +
                   "  —  " + AppTitle;
            if (!active.Home || pending == null || tabs.Count > 2)
                SendTabs(active);
            if (pending != null)
                SendTabs(pending);
        }
        public void SendTabs(EditorTab recipient, EditorTab omit = null)
        {
            if (!recipient.ready || recipient.closing)
                return;
            var rows =
                tabs.Where(t => t != omit)
                    .Select(t => new { id = t.tabKey, name = t.TabLabel, path = t.TabPath, dirty = t.dirty,
                                       home = t.Home, loading = !t.painted && t != recipient })
                    .ToArray();
            recipient.Send(new { type = "tabs", rows, selected = recipient.tabKey });
        }
    }
}
