using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task TestGuide()
    {
        await Until(() => painted, "first frame");
        await CheckJS(this, "!homePage.hidden&&tabLine.hidden", "start on home page");
        await editorPage.ExecuteScriptAsync("act('outline')");
        await CheckJS(this, "!homePage.hidden && !$('#tree').hidden && !lastDirty",
                      "outline on home does not create a new file");
        await editorPage.ExecuteScriptAsync("$('aside [data-do=help]').click()");
        await Until(() => shell.tabs.Count == 2, "guide from home");
        var welcomeGuide = shell.tabs.Last();
        Confirm(!welcomeGuide.painted && shell.active == this && await shell.FrontIs(this),
                "home still in front while loading");
        await CheckJS(this, "!homePage.hidden&&tabLine.hidden", "home layout unchanged underneath");
        await Until(() => shell.active == welcomeGuide && welcomeGuide.painted, "first guide painted");
        await CheckJS(
            welcomeGuide,
            "homePage.hidden&&!tabLine.hidden&&tabRows.length===2&&value().includes('Vellnib 使用指南')",
            "first guide and tabs ready");
        await CheckJS(welcomeGuide, "!$('#tree').hidden && $('#tree').childElementCount>0",
                      "outline restored on guide");
        await welcomeGuide.editorPage.ExecuteScriptAsync("act('close')");
        await Until(() => shell.tabs.Count == 1 && shell.active == this, "close first guide");
        await CheckJS(this, "!homePage.hidden&&tabLine.hidden", "back to home with no layout residue");
        await editorPage.ExecuteScriptAsync(
            "act('start');setRich('# 我的笔记\\n\\n保留这段未保存的文字');update();applyTheme('dark')");
        await Until(() => dirty, "dirty before help");
        await editorPage.ExecuteScriptAsync("$('aside [data-do=help]').click()");
        await Until(() => shell.tabs.Count == 2, "new guide");
        var guide = shell.tabs.Last();
        Confirm(!guide.painted && shell.active == this && await shell.FrontIs(this),
                "old surface stays in front while guide loads");
        await editorPage.ExecuteScriptAsync("act('help');act('help')");
        await Until(() => shell.active == guide && guide.painted, "guide frame ready");
        await CheckJS(
            guide,
            "loaded&&theme==='dark'&&value().includes('Vellnib 使用指南')&&tabList.children.length===2",
            "guide content ready without duplicate");
        await guide.editorPage.ExecuteScriptAsync("area().scrollTop=250;act('help')");
        await Task.Delay(180);
        await CheckJS(guide, "area().scrollTop>100&&tabRows.length===2", "repeated guide keeps scroll");
        await Snapshot(guide, "guideDark");
        await shell.SwitchAsync(this);
        await CheckJS(this, "value().includes('未保存的文字')&&lastDirty", "guide preserves unsaved text");
        await editorPage.ExecuteScriptAsync("act('help')");
        await Until(() => shell.active == guide && shell.tabs.Count == 2, "reuse existing guide");
        await guide.editorPage.ExecuteScriptAsync("applyTheme('light');act('keyGuide')");
        await CheckJS(
            guide,
            @"settings.open&&!$('#keys').hidden&&(()=>{const " +
            @"b=$('#defaults'),s=getComputedStyle(b);return s.paddingLeft===s.paddingRight && " +
            @"b.clientWidth>=b.scrollWidth && b.querySelector('svg').getBoundingClientRect().width>10})()",
            "balanced reset button");
        await guide.editorPage.ExecuteScriptAsync("settings.querySelector('.pages').scrollTop=1000");
        await Snapshot(guide, "prefsKeys");
        await guide.editorPage.ExecuteScriptAsync(
            "pageOf('write');form.elements.namedItem('size').value='21';$('#defaults').click()");
        await CheckJS(guide,
                      "$('#undoDefaults').hidden===false&&form.elements.namedItem('size').value==='16'&&" +
                      "settings.querySelector('.pages').scrollTop===0",
                      "reset is staged");
        await guide.editorPage.ExecuteScriptAsync("$('#undoDefaults').click()");
        await CheckJS(guide, "form.elements.namedItem('size').value==='21'", "reset undo");
        await guide.editorPage.ExecuteScriptAsync("form.querySelector('.bottom [value=cancel]').click()");
        await CheckJS(guide, "!settings.open && prefs.size===16", "cancel settings");
        await guide.editorPage.ExecuteScriptAsync(
            "act('keyGuide');form.elements.namedItem('key-quick').value='Ctrl+Alt+X';form.querySelector('" +
            "[value=ok]').click()");
        await CheckJS(guide,
                      "!settings.open && $('.menuEnd kbd').textContent==='Ctrl Alt X' && $('.menuEnd " +
                      "[data-do=prefs]').title.includes('Ctrl+Alt+S')",
                      "assigned shortcuts in toolbar");
        await guide.editorPage.ExecuteScriptAsync(
            "act('keyGuide');$('#defaults').click();form.querySelector('[value=ok]').click()");
        await CheckJS(guide, "!settings.open && $('.menuEnd kbd').textContent==='Ctrl P'",
                      "default shortcuts restored in toolbar");
        await shell.SwitchAsync(this);
        await editorPage.ExecuteScriptAsync("setRich('');update()");
        await Until(() => !dirty, "reset content");
    }

    async Task TestSourceViewport()
    {
        await shell.SwitchAsync(this);
        await editorPage.ExecuteScriptAsync("applyTheme('light');act('help')");
        await Until(() => shell.active != this && shell.pending == null, "view guide");
        var t = shell.active;
        await t.editorPage.ExecuteScriptAsync("act('codeMode');cm.scrollTo(0,0);update()");
        await CheckJS(t,
                      "raw&&document.querySelectorAll('button[data-do=side]:not(header " +
                      "*)').length===1&&!$('footer [data-do=mode],footer [data-do=history]')",
                      "single action controls");
        foreach (int width in new[] { 1840, 940, 784 })
        {
            shell.ClientSize = new Size(width, 768);
            await Task.Delay(380);
            foreach (bool collapsed in new[] { false, true })
            {
                await t.editorPage.ExecuteScriptAsync(
                    "if(body.classList.contains('collapsed')!==" + (collapsed ? "true" : "false") +
                    ")$('#toggleSide').click()");
                await Task.Delay(220);
                var metrics = await t.editorPage.ExecuteScriptAsync(@"(()=>{
                  const scroll=$('.CodeMirror-vscrollbar').getBoundingClientRect(),line=$('#source .CodeMirror-line').getBoundingClientRect(),main=$('main').getBoundingClientRect();
                  return [innerWidth,scroll.right,scroll.width,main.left,line.left,line.right,cm.getScrollInfo().height,document.body.scrollWidth,document.body.clientWidth];
                })()");
                File.AppendAllText(log, "source " + metrics + "\n");
                await CheckJS(t,
                              "$('.CodeMirror-vscrollbar').offsetWidth>0&&Math.abs($('.CodeMirror-" +
                              "vscrollbar').getBoundingClientRect().right-$('main')." +
                              "getBoundingClientRect().right)<1.5&&body.scrollWidth<=body.clientWidth+1",
                              "source scrollbar pinned " + width + "/" + collapsed);
                if (width == 1840 && !collapsed)
                {
                    await Snapshot(t, "source-edge");
                    await t.editorPage.ExecuteScriptAsync("cm.scrollTo(0,cm.getScrollInfo().height)");
                    await CheckJS(
                        t,
                        "cm.getScrollInfo().height-cm.getScrollInfo().top-cm.getScrollInfo()." +
                        "clientHeight<3 && getComputedStyle($('.CodeMirror-scroll')).clipPath!=='none'",
                        "source reaches bottom with native bar clipped");
                    await t.editorPage.ExecuteScriptAsync("cm.scrollTo(0,0)");
                    await CheckJS(t, "!document.getElementById('updates') && !form.elements.namedItem('updateDaily')",
                                  "community settings only");
                }
            }
        }
        shell.ClientSize = new Size(1536, 960);
        await t.editorPage.ExecuteScriptAsync("act('side');act('writeMode')");
        await Task.Delay(200);
        await shell.SwitchAsync(this);
    }
}
