using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    sealed partial class WorkspaceWindow : Form
    {
        public static WorkspaceWindow LastActive;
        internal readonly List<EditorTab> tabs = new List<EditorTab>();
        readonly Stack<string> closed = new Stack<string>();
        internal EditorTab active, pending;
        internal int nextDraft;
        bool exiting, checking;
        public string lastFolder;
        public WorkspaceWindow(string[] paths)
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = AppTitle;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 520);
            Size = new Size(1180, 820);
            RestoreWindow();
            SetupSurface();
            Activated += (s, e) =>
            {
                LastActive = this;
                if (active != null && !checking)
                    active.CheckExternal();
            };
            FormClosing += (s, e) =>
            {
                if (exiting)
                    return;
                e.Cancel = true;
                if (!checking)
                    BeginInvoke((Action)(() => RequestClose(null)));
            };
            Shown += (s, e) =>
            {
                Receive(paths);
            };
#if SMOKE
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-3400, 100);
            ClientSize = new Size(1536, 960);
#endif
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            if ((keys == (Keys.Control | Keys.Tab) || keys == (Keys.Control | Keys.Shift | Keys.Tab) ||
                 keys == (Keys.Control | Keys.Oemcomma)) &&
                active != null && !checking && !exiting)
            {
                active.ForwardShortcut((keys & Keys.KeyCode) == Keys.Oemcomma ? "Ctrl+,"
                                       : (keys & Keys.Shift) != 0             ? "Ctrl+Shift+Tab"
                                                                              : "Ctrl+Tab");
                return true;
            }
            return base.ProcessCmdKey(ref msg, keys);
        }
        public void Receive(string[] paths)
        {
            if (checking || exiting || IsDisposed)
                return;
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            try
            {
                var notes = paths.Where(DocumentText.IsSupported)
                                .Select(p => Path.GetFullPath(p))
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToArray();
                OpenMany(notes, null);
                if (active == null)
                    Add(null, "startup");
                Activate();
            }
            catch (Exception ex)
            {
                if (active == null)
                    Add(null, "startup");
                active.Error(ex);
            }
        }

        public void InitFailed(EditorTab t)
        {
            if (pending == t)
                pending = null;
            t.closing = true;
            tabs.Remove(t);
            t.Dispose();
            if (tabs.Count == 0)
            {
                exiting = true;
                Close();
            }
            else if (active == t)
            {
                active = null;
                Switch(tabs.Last());
            }
            else
                PaintTabs();
        }
#if SMOKE
        public void EndTest()
        {
            exiting = true;
            Close();
        }
#endif
    }
}
