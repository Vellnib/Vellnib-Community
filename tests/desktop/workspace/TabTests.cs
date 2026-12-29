using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    async void RunTabTests()
    {
        try
        {
            var dir = Path.Combine(check, "多文档");
            Directory.CreateDirectory(Path.Combine(dir, "产品"));
            Directory.CreateDirectory(Path.Combine(dir, "设计"));
            var a = Path.Combine(dir, "产品", "周报.md");
            var b = Path.Combine(dir, "设计", "周报.md");
            var c = Path.Combine(dir, "阅读 笔记.md");
            File.WriteAllText(a, "# 产品进度\n\n" + String.Join("\n\n", Enumerable.Range(1, 80).Select(
                                                                            n => "第 " + n + " 行内容")));
            File.WriteAllText(b, "# 设计进度\n\n排版与布局");
            File.WriteAllText(
                c, "# 阅读笔记\n\n## 本周清单\n\n- [x] 完成资料整理\n- [ ] 整理会议记录\n\n## " +
                       "关键结论\n\n在同一个窗口中整理几份资料，按 **Ctrl+Tab** 切换到下一份文档。");
            shell.OpenMany(new[] { a, b, a }, "");
            await Until(() => shell.tabs.Count == 2 && shell.pending == null && shell.active.painted,
                        "open two");
            var second = shell.active;
            await CheckJS(second,
                          "value().includes('设计进度')&&tabList.children.length===2&&tabList." +
                              "textContent.includes('产品')&&tabList.textContent.includes('设计')",
                          "multi-select and duplicate names");
            await second.editorPage.ExecuteScriptAsync("key('Tab','Tab',true)");
            await Until(() => shell.active == this, "reverse Ctrl+Tab");
            await editorPage.ExecuteScriptAsync(
                "act('codeMode');cm.replaceRange('待确认',{line:2,ch:0});cm.setCursor(50,1);cm." +
                "scrollIntoView({line:50,ch:1},100);update()");
            await CheckJS(this, "raw&&cm.getScrollInfo().top>50&&tabList.querySelector('.modified')",
                          "source scroll and dirty flag");
            await editorPage.ExecuteScriptAsync("tabList.lastChild.firstChild.click()");
            await Until(() => shell.active == second, "click second");
            await second.editorPage.ExecuteScriptAsync(
                "area().focus();getSelection().collapse(area().querySelector('p').firstChild,1);document." +
                "execCommand('insertText',false,'设计修改');update()");
            await CheckJS(second,
                          "!raw&&value().includes('设计修改')&&document.querySelectorAll('.noteTab." +
                              "modified').length===2",
                          "independent unsaved documents");
            await second.editorPage.ExecuteScriptAsync("key('Tab','Tab')");
            await Until(() => shell.active == this, "Ctrl+Tab");
            await CheckJS(
                this,
                "raw&&value().includes('待确认')&&cm.getCursor().line===50&&cm.getScrollInfo().top>50",
                "mode, caret and scroll");
            await editorPage.ExecuteScriptAsync("cm.undo();update()");
            await CheckJS(this, "!value().includes('待确认')", "source undo");
            await editorPage.ExecuteScriptAsync("cm.redo();update()");
            await Until(() => File.Exists(EntryFile(sessionId)) && File.Exists(EntryFile(second.sessionId)),
                        "parallel drafts");
            if (!ReadEntry(EntryFile(sessionId)) [1].Contains("待确认") ||
                !ReadEntry(EntryFile(second.sessionId)) [1].Contains("设计修改"))
                throw new Exception("draft collision");
            shell.Open(b, null);
            await CheckJS(second, "value().includes('设计修改')&&tabList.children.length===2",
                          "dedup on reopen and rich retention");
            await second.editorPage.ExecuteScriptAsync("act('close')");
            await Until(() => cancelPromptCount == 1, "close prompt");
            if (shell.tabs.Count != 2)
                throw new Exception("cancel removed tab");
            await second.editorPage.ExecuteScriptAsync("act('save')");
            await Until(() => File.ReadAllText(b).Contains("设计修改") && !second.dirty, "save B");
            if (File.ReadAllText(a).Contains("待确认"))
                throw new Exception("saved A by mistake");
            shell.Close();
            await Until(() => cancelPromptCount == 2, "window cancel");
            if (shell.tabs.Count != 2)
                throw new Exception("window cancelled late");
            await editorPage.ExecuteScriptAsync("act('save')");
            await Until(() => File.ReadAllText(a).Contains("待确认") && !dirty, "save A");
            await Task.Delay(200);
            using (var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath,
                                                              "\"" + c + "\"") { UseShellExecute = false }))
            {
                await Until(() => p.HasExited && shell.tabs.Count == 3 && shell.pending == null &&
                                  shell.active.painted,
                            "external open");
            }
            var third = shell.active;
            await CheckJS(third, "value().includes('阅读笔记')&&tabRows.length===3",
                          "external launch routed");
            await third.editorPage.ExecuteScriptAsync("act('outline')");
            await Task.Delay(500);
            using (var stream = File.Create(Path.Combine(check, "tabs.png")))
                await third.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            await third.editorPage.ExecuteScriptAsync("key('KeyW','w')");
            await Until(() => shell.tabs.Count == 2, "close shortcut");
            await shell.active.editorPage.ExecuteScriptAsync("key('KeyT','t',true)");
            await Until(() => shell.tabs.Count == 3 && shell.pending == null && shell.active.painted &&
                              shell.active.file == c,
                        "reopen");
            await CheckJS(shell.active, "loaded&&tabRows.length===3&&value().includes('阅读笔记')",
                          "reopened content loaded");
            await shell.active.editorPage.ExecuteScriptAsync("document.querySelector('#addTab').click()");
            await Until(() => shell.tabs.Count == 4 && shell.pending == null && shell.active.painted,
                        "new tab");
            await CheckJS(shell.active, "!value()&&homePage.hidden&&tabRows.length===4", "new blank");
            await shell.active.editorPage.ExecuteScriptAsync("tabList.children[1].lastChild.click()");
            await Until(() => shell.tabs.Count == 3 && second.IsDisposed, "close inactive");
            if (shell.active.file != null)
                throw new Exception("inactive stole focus");
            var batch = Enumerable.Range(1, 4).Select(n => Path.Combine(dir, "批量" + n + ".md")).ToArray();
            foreach (var path in batch)
                File.WriteAllText(path, Path.GetFileName(path));
            shell.Receive(batch.Concat(batch).ToArray());
            await Until(() => shell.tabs.Count == 7 && shell.pending == null &&
                              shell.tabs.All(t => t.painted),
                        "simultaneous open");
            foreach (var path in batch)
            {
                var tab = shell.FindDoc(path);
                await shell.SwitchAsync(tab);
                await CheckJS(tab, "value().includes('" + Path.GetFileName(path) + "')&&tabRows.length===7",
                              "batch " + Path.GetFileName(path));
            }
            var sample = Path.Combine(dir, "排版示例.md");
            File.Copy(Path.Combine(Root, "ui", "examples.md"), sample, true);
            shell.Open(sample, null);
            await Until(() => shell.pending == null && shell.active.file == sample, "sample ready");
            var page = shell.active;
            await CheckJS(page, "area().querySelector('.language-mermaid svg')", "diagram ready");
            // Wait for fonts and the outline to settle before calculating the table popover position.
            await page.editorPage.ExecuteScriptAsync("act('outline')");
            await CheckJS(
                page,
                "document.fonts.status==='loaded' && !$('#tree').hidden && area().querySelector('td')",
                "table ready");
            await Task.Delay(350);
            await page.editorPage.ExecuteScriptAsync(
                @"area().focus();let " +
                @"cell=area().querySelector('td');cell.scrollIntoView({block:'center'});getSelection()." +
                @"collapse(cell.firstChild,1);cell.click();cell.dispatchEvent(new " +
                @"MouseEvent('mouseup',{bubbles:true}));cell.dispatchEvent(new " +
                @"KeyboardEvent('keyup',{bubbles:true,key:'ArrowRight'}))");
            await Task.Delay(700);
            await CheckJS(
                page,
                @"[...area().querySelectorAll('.language-mermaid .node')].map(n=>n.textContent.trim()).join('|')==='草稿|校对|定稿' && [...area().querySelectorAll('.language-mermaid .node')].every(n=>{
                const r=n.querySelector('.label-container').getBoundingClientRect(), t=n.querySelector('text').getBoundingClientRect();
                return t.width>0&&t.height>0&&r.left<t.left&&r.right>t.right&&r.top<t.top&&r.bottom>t.bottom
            })",
                "all Chinese labels within nodes");
            await CheckJS(
                page,
                @"(()=>{const p=$('#edit " +
                    @".vditor-panel[data-kind=table]'),icons=p.querySelectorAll('button use');return " +
                    @"icons.length===10&&[...icons].every(n=>n.getBoundingClientRect().width>5)&&p." +
                    @"getBoundingClientRect().bottom<=cell.closest('table').getBoundingClientRect().top})" +
                    @"()",
                "table icons and placement");
            await CheckJS(
                page,
                "tabLine.getBoundingClientRect().left===$('aside').getBoundingClientRect().right && " +
                    "$('aside').getBoundingClientRect().top===tabLine.getBoundingClientRect().top",
                "sidebar layout");
            await page.editorPage.ExecuteScriptAsync(
                "area().scrollBy({top:area().querySelector('table').getBoundingClientRect().top-$('#edit'" +
                ").getBoundingClientRect().top-90,behavior:'instant'})");
            await Task.Delay(350);
            using (var stream = File.Create(Path.Combine(check, "layout.png")))
                await page.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            await page.editorPage.ExecuteScriptAsync(
                "$('#edit .vditor-panel[data-kind=table] [data-type=center]').click()");
            await Task.Delay(150);
            await CheckJS(
                page,
                "getComputedStyle(area().querySelector('td')).textAlign==='center'&&value().includes(':')",
                "table alignment");
            await page.editorPage.ExecuteScriptAsync("act('side')");
            await CheckJS(page, "tabLine.getBoundingClientRect().left===0&&!$('aside').offsetWidth",
                          "tabs move to left");
            await shell.SwitchAsync(this);
            await CheckJS(this, "tabLine.getBoundingClientRect().left===0&&!$('aside').offsetWidth",
                          "collapse across tabs");
            await shell.SwitchAsync(page);
            await page.editorPage.ExecuteScriptAsync("act('side');act('codeMode');act('outline')");
            await Task.Delay(420);
            await CheckJS(page,
                          "raw&&$('#tree').children.length===5&&$('aside').offsetWidth>0&&tabLine." +
                              "getBoundingClientRect().left===$('aside').getBoundingClientRect().right",
                          "source outline");
            await page.editorPage.ExecuteScriptAsync("$('#tree button:last-child').click()");
            await CheckJS(page, "cm.getLine(cm.getCursor().line).includes('代码')", "source outline jump");
            await page.editorPage.ExecuteScriptAsync("act('writeMode');act('files')");
            await CheckJS(page,
                          "$('#recent').textContent.includes('设计 / " +
                              "周报.md')&&$('#recent').textContent.includes('产品 / 周报.md')",
                          "recent notes disambiguated");
            shell.ClientSize = new System.Drawing.Size(2560, 1320);
            await Task.Delay(700);
            await page.editorPage.ExecuteScriptAsync(
                "area().scrollBy({top:area().querySelector('table').getBoundingClientRect().top-$('#edit'" +
                ").getBoundingClientRect().top-155,behavior:'instant'});getSelection().collapse(area()." +
                "querySelector('td').firstChild,1);area().querySelector('td').click()");
            await Task.Delay(530);
            using (var stream = File.Create(Path.Combine(check, "wideLayout.png")))
                await page.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            await page.editorPage.ExecuteScriptAsync("act('side');applyTheme('dark')");
            shell.ClientSize = new System.Drawing.Size(1420, 970);
            await Task.Delay(650);
            await page.editorPage.ExecuteScriptAsync(
                "area().scrollBy({top:area().querySelector('table').getBoundingClientRect().top-$('#edit'" +
                ").getBoundingClientRect().top-80,behavior:'instant'})");
            await Task.Delay(350);
            using (var stream = File.Create(Path.Combine(check, "collapsed.png")))
                await page.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            shell.ClientSize = new System.Drawing.Size(840, 780);
            await page.editorPage.ExecuteScriptAsync("act('side')");
            await Task.Delay(460);
            await CheckJS(page,
                          "tabList.scrollWidth>tabList.clientWidth&&!back.hidden&&tabLine.scrollWidth<=" +
                              "tabLine.clientWidth+1&&$('main').scrollWidth<=$('main').clientWidth+1",
                          "narrow tab strip");
            await CheckJS(page, "$('#ribbon').scrollWidth<=$('#ribbon').clientWidth+1",
                          "narrow ribbon fits");
            using (var stream = File.Create(Path.Combine(check, "narrowLayout.png")))
                await page.core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            File.AppendAllText(log, "draft isolation, selective save, cancel single/all, close, reopen, " +
                                        "close inactive\nTABS OK");
            shell.EndTest();
        }
        catch (Exception e)
        {
            Fail(e.ToString());
        }
    }
}
