using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task TestSearchFromEditor()
    {
        var dir = Path.GetDirectoryName(file);
        var result = Path.Combine(dir, "搜索结果.md");
        File.WriteAllText(result, "# 测试\n\n这是跨标签检索的内容");
        ListFolder(dir);
        await CheckJS(this, "folder?.files.includes('搜索结果.md')", "new document indexed");
        await editorPage.ExecuteScriptAsync("act('search');query.value='跨标签检索';refreshSearch()");
        await CheckJS(this, "matches.querySelector('button small')?.textContent.includes('跨标签检索')",
                      "editor folder search");
        await editorPage.ExecuteScriptAsync("matches.querySelector('button').click()");
        await Until(() => shell.pending == null && shell.active.file == result && shell.active.painted,
                    "open search match in new tab");
        await CheckJS(shell.active, "raw&&cm.getSelection()==='跨标签检索' && cm.getCursor().line===2",
                      "search selects matching line in new tab");
        await shell.SwitchAsync(this);
        await CheckJS(this, "!raw&&lastDirty&&area().querySelectorAll('img').length===2",
                      "original editor preserved when opening another match");
        await editorPage.ExecuteScriptAsync("matches.querySelector('button').click()");
        await Until(() => shell.active.file == result, "reuse result");
        await CheckJS(shell.active, "raw&&cm.getSelection()==='跨标签检索'", "search reuses existing tab");
        Confirm(shell.tabs.Count(t => t.file == result) == 1, "only one result tab");
    }
    async Task AuditPanels()
    {
        await shell.SwitchAsync(this);
        shell.ClientSize = new Size(784, 508);
        await editorPage.ExecuteScriptAsync("hidePicker();applyTheme('light');act('files')");
        await Task.Delay(320);
        await Snapshot(this, "compactWriter");
        foreach (var panel in new[] { "quick", "table", "prefs", "keyGuide", "imagePrefs", "storage",
                                      "history", "about", "exportCenter", "replace", "stats" })
        {
            await editorPage.ExecuteScriptAsync(panel == "storage" ? "openSettings('storage')"
                                                                   : "act('" + panel + "')");
            if (panel == "exportCenter")
                await CheckJS(this, "exportBox.open&&!!selectedOutput&&!pluginBusy",
                              "compact export choices");
            await Snapshot(this, "compact-" + panel);
            if (panel == "exportCenter")
            {
                await editorPage.ExecuteScriptAsync("$('#exportTabs').children[1].click()");
                await Snapshot(this, "compact-plugins");
            }
            var metrics = await editorPage.ExecuteScriptAsync(@"(()=>{
                let d=document.querySelector('dialog[open]')||document.querySelector('#replace:not([hidden]),#metrics:not([hidden])');
                if(!d)return 'nothing visible';
                const boxes=Array.from(d.querySelectorAll('button:not([hidden]),input')).filter(b=>b.offsetWidth&&b.offsetHeight);
                const cut=boxes.filter(b=>{const r=b.getBoundingClientRect();return r.left<0||r.right>innerWidth+1||r.bottom>innerHeight||r.top<0});
                const r=d.getBoundingClientRect();
                return [innerWidth,innerHeight,d.id,Math.round(r.width),Math.round(r.height),d.scrollWidth-d.clientWidth,d.scrollHeight-d.clientHeight,cut.map(b=>(b.title||b.textContent||b.id).slice(0,8))];
            })()");
            File.AppendAllText(log, "audit " + panel + " " + metrics + "\n");
            await editorPage.ExecuteScriptAsync("document.querySelector('dialog[open]')?.close();" +
                                                "hideFind();statsBox.hidden=true;closeMenu()");
            await Task.Delay(70);
        }
        await editorPage.ExecuteScriptAsync("openMenu($('header').lastChild.lastChild)");
        await Snapshot(this, "compact-menu");
        await editorPage.ExecuteScriptAsync("closeMenu()");
        shell.ClientSize = new Size(1536, 960);
    }
}
