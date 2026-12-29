using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;

partial class EditorTab
{
    sealed partial class WorkspaceWindow
    {
        public EditorTab FindDoc(string path)
        {
            return path == null
                       ? null
                       : tabs.FirstOrDefault(
                             t => String.Equals(path, t.TabPath, StringComparison.OrdinalIgnoreCase));
        }
        public EditorTab GetTab(string id)
        {
            return tabs.FirstOrDefault(t => t.tabKey == id);
        }
        public void Add(string fileName, string mode, int line = 0, string query = "", string text = null,
                        string message = null)
        {
            if (checking || exiting)
                return;
            var tab = new EditorTab(this, fileName, mode);
            tab.jumpLine = line;
            tab.jumpQuery = query;
            tab.copyText = text;
            tab.copyMessage = message;
            if (active != null && active.rootFolder != null)
            {
                tab.rootFolder = active.rootFolder;
                tab.files = active.files;
                tab.hiddenFiles = active.hiddenFiles;
            }
            tabs.Add(tab);
            Switch(tab);
#if SMOKE
            if (tabs.Count == 1 && mode == "startup")
                tab.InitTest();
#endif
            LoadPage(tab);
        }
        public void Open(string path, string sourceText, int line = 0, string query = "")
        {
            if (checking || exiting || !DocumentText.IsSupported(path))
                return;
            path = Path.GetFullPath(path);
            var match = FindDoc(path);
            if (match != null)
            {
                Switch(match);
                match.jumpLine = line;
                match.jumpQuery = query;
                match.TabJump();
                return;
            }
            if (!File.Exists(path))
                throw new FileNotFoundException("文档已移动或删除。", path);
            if (active != null && sourceText == "" && active.file == null && active.ready &&
                active.baseline == "")
            {
                active.LoadDoc(path, false);
                active.jumpLine = line;
                active.jumpQuery = query;
                active.TabJump();
                return;
            }
            Add(path, "file", line, query);
        }
        public void OpenMany(IEnumerable<string> paths, string value)
        {
            foreach (var path in paths.Where(DocumentText.IsSupported)
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    Open(path, value);
                    value = null;
                }
                catch (Exception ex)
                {
                    if (active == null)
                        Add(null, "startup");
                    active.Error(ex);
                }
            }
        }
        public void ShowHome(string current)
        {
            var target = tabs.FirstOrDefault(t => t.Home);
            if (target != null)
            {
                Switch(target);
                return;
            }
            if (active.file == null && current == "" && active.baseline == "")
            {
                active.ReturnHome();
            }
            else
                Add(null, "home");
        }
        public void ShowGuide(string mode)
        {
            var guide = tabs.FirstOrDefault(t => !t.closing && t.initialMode == mode && t.file == null);
            if (guide == null)
                Add(null, mode);
            else if (guide != active || pending != null)
                Switch(guide);
        }

        public void Reopen()
        {
            while (closed.Count > 0)
            {
                string path = closed.Pop();
                if (File.Exists(path))
                {
                    Open(path, null);
                    return;
                }
            }
            active.Send(new { type = "tip", text = "没有可以重新打开的标签页" });
        }
    }
}
