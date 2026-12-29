#if MOTION
using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using WindowsRuntimeMarshal = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeMarshal;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;

partial class EditorTab
{
    async Task TestSwitchBurst(FrameMeter meter, EditorTab top)
    {
        meter.stage = "switch-burst";
        var timings = new List<int>();
        for (int i = 0; i < 30; i++)
        {
            var t = shell.tabs[i % 5];
            if (t == shell.active)
                throw new Exception("switch skipped");
            var w = Stopwatch.StartNew();
            await shell.SwitchAsync(t);
            timings.Add((int)w.ElapsedMilliseconds);
            await ConfirmFront(t);
            await Task.Delay(40);
        }
        timings.Sort();
        File.AppendAllText(log, "30 resumed tabs; median " + timings[timings.Count / 2] + " ms, p95 " +
                                    timings[28] + " ms, max " + timings.Last() + " ms\n");
        meter.stage = "fast-keys";
        for (int i = 0; i < 4; i++)
        {
            // Rapid requests supersede obsolete ones. A late frame must not take focus back.
            await top.editorPage.ExecuteScriptAsync(
                "key('Tab','Tab');key('Tab','Tab');key('Tab','Tab',true)");
            await Until(() => shell.pending == null && shell.active == this, "latest forward request");
            await Task.Delay(145);
            await ConfirmFront(this);
            await editorPage.ExecuteScriptAsync(
                "key('Tab','Tab',true);key('Tab','Tab',true);key('Tab','Tab')");
            await Until(() => shell.pending == null && shell.active == top, "latest reverse request");
            await Task.Delay(145);
            await ConfirmFront(top);
        }
        await CheckJS(top, "raw && cm.getCursor().line===58 && cm.getScrollInfo().top>50",
                      "fast keys keep last target, source position and scroll");
    }
    async Task ConfirmFront(EditorTab t)
    {
        if (shell.pending != null || !await shell.FrontIs(t))
            throw new Exception("unexpected page in front or background page interactive");
    }
    async Task TestEditorFrames(FrameMeter meter)
    {
        meter.stage = "editor";
        var dir = Path.Combine(check, "页签切换", Guid.NewGuid().ToString("N").Substring(0, 6));
        Directory.CreateDirectory(dir);
        string[] docs =
            Enumerable.Range(1, 5).Select(i => Path.Combine(dir, "文档 " + i + ".md")).ToArray();
        foreach (var path in docs)
            File.WriteAllText(path, "# 日记\n\n" +
                                        String.Concat(Enumerable.Repeat("今天写一点新内容。\n\n", 70)));
        shell.OpenMany(docs, "");
        await Until(() => shell.pending == null && shell.tabs.Count == 5 &&
                          shell.tabs.All(t => t.painted) && shell.active.file == docs[4],
                    "five editors");
        await Task.Delay(200);
        var top = shell.active;
        await top.editorPage.ExecuteScriptAsync(
            "act('codeMode');cm.setCursor(58,3);cm.scrollIntoView({line:58,ch:3},40)");
        await CheckJS(top, "raw&&cm.getCursor().line===58&&cm.getScrollInfo().top>50",
                      "source position set");
        await TestSwitchBurst(meter, top);
        meter.stage = "switch-close";
        // Ctrl+Tab and close arrive in the same DOM turn. The page initially in front must survive.
        await top.editorPage.ExecuteScriptAsync("key('Tab','Tab');key('Tab','Tab'); key('KeyW','w')");
        await Until(() => shell.tabs.Count == 4 && shell.pending == null, "immediate close after switch");
        Confirm(shell.FindDoc(docs[1]) == null && shell.active.file == docs[2] &&
                    shell.FindDoc(docs[4]) == top,
                "switch then immediate close targets requested page");
        shell.Open(docs[1], null);
        await Until(() => shell.pending == null && shell.active.file == docs[1] && shell.active.painted,
                    "recover early close fixture");
        await shell.SwitchAsync(top);
        meter.stage = "background";
        await top.editorPage.ExecuteScriptAsync("tabList.lastElementChild.lastChild.click()");
        await Until(() => shell.tabs.Count == 4, "close background editor");
        await CheckJS(top, "raw&&cm.getCursor().line===58&&cm.getScrollInfo().top>50&&tabRows.length===4",
                      "background close preserves source");
        await top.editorPage.ExecuteScriptAsync("cm.replaceSelection('不丢失');update()");
        await Until(() => top.dirty, "cancel close fixture");
        meter.stage = "cancel";
        await top.editorPage.ExecuteScriptAsync("act('close')");
        await Until(() => cancelPromptCount == 1, "cancel prompt");
        await CheckJS(top, "value().includes('不丢失')&&lastDirty&&tabRows.length===4",
                      "cancel retains unsaved source");
        await top.editorPage.ExecuteScriptAsync("act('save')");
        await Until(() => !top.dirty && !top.busy, "saved source");
        meter.stage = "middle";
        await top.editorPage.ExecuteScriptAsync("tabList.children[1].firstChild.click()");
        await Until(() => shell.active == shell.tabs[1], "middle active");
        await Task.Delay(100);
        await shell.active.editorPage.ExecuteScriptAsync(
            "tabList.querySelector('.selected').lastChild.click()");
        await Until(() => shell.tabs.Count == 3 && shell.active.file == docs[3], "close active middle");
        await Task.Delay(150);
        meter.stage = "to-source";
        await shell.active.editorPage.ExecuteScriptAsync("key('KeyW','w')");
        await Until(() => shell.tabs.Count == 2 && shell.active == top, "return to source");
        await CheckJS(top, "raw&&cm.getCursor().line===58&&cm.getScrollInfo().top>50",
                      "caret and scroll after active close");
        meter.stage = "source-close";
        await top.editorPage.ExecuteScriptAsync("key('KeyW','w')");
        await Until(() => shell.tabs.Count == 1 && shell.active == this, "one editor");
        await Task.Delay(150);
        meter.stage = "final-close";
        await editorPage.ExecuteScriptAsync("act('codeMode');act('close')");
        await Until(() => file == null && Home && shell.active == this, "last document returns home");
        await CheckJS(this,
                      "!homePage.hidden&&tabLine.hidden&&!raw&&!value()&&!lastDirty&&recentNotes.length>=5",
                      "last close leaves a clean start page");
        await Task.Delay(180);
        meter.stage = "reopen";
        await editorPage.ExecuteScriptAsync("key('KeyT','t',true)");
        await Until(() => shell.pending == null && shell.active.file == docs[0], "reopen last");
        await CheckJS(shell.active, "value().startsWith('# 日记')&&tabRows.length===2",
                      "reopen after final tab");
        await shell.active.editorPage.ExecuteScriptAsync("act('light')");
        await Task.Delay(250);
        meter.stage = "rapid";
        shell.OpenMany(docs.Skip(1), null);
        await Until(() => shell.tabs.Count == 6 && shell.pending == null && shell.tabs.All(t => t.painted),
                    "rapid opened");
        for (int i = 5; i > 0; i--)
        {
            await shell.active.editorPage.ExecuteScriptAsync("key('KeyW','w')");
            await Until(() => shell.tabs.Count == i && shell.active != null && shell.active.painted &&
                              shell.pending == null,
                        "rapid close " + i);
        }
        await CheckJS(this, "!homePage.hidden&&tabLine.hidden&&tabRows.length===1",
                      "rapid closing left home intact");
        await Task.Delay(260);
    }
    async void RunMotionTests()
    {
        try
        {
            await Until(() => painted, "motion boot");
            int width;
            if (Int32.TryParse(Environment.GetEnvironmentVariable("VELLNIB_FRAME_WIDTH"), out width) &&
                width >= 840 && width <= 2800)
                shell.ClientSize = new System.Drawing.Size(width, width < 1200   ? 655
                                                                  : width > 2000 ? 1300
                                                                                 : 960);
            await Task.Delay(450);
            await editorPage.ExecuteScriptAsync(@"window.homePosition=()=>{
              const r=document.querySelector('.cover').getBoundingClientRect();
              return [r.left,r.top,r.width,r.height].map(v=>Math.round(v*10)).join(',')
            };window.homeOrigin=homePosition()");
            int gaps = 0;
            await core.ExecuteScriptAsync(@"window.surfaceGaps=0;
                new MutationObserver(()=>{
                  const front=pages.querySelectorAll('iframe.front:not([inert])');
                  if(front.length!==1 || document.elementFromPoint(5,5)!==front[0])window.surfaceGaps++;
                }).observe(pages,{childList:true,subtree:true,attributes:true,attributeFilter:['class','inert']})");
            var samples = new List<Sample>();
            using (var meter = new FrameMeter(shell))
            {
                await Task.Delay(400);
                if (meter.error != null)
                    throw new Exception(meter.error);
                File.AppendAllText(log, "start " + meter.Count + " frames; origin " + meter.x + "," +
                                            meter.y + "\n");
                for (int i = 0; i < 8; i++)
                {
                    meter.stage = "open-" + i;
                    await editorPage.ExecuteScriptAsync("act('help')");
                    await Until(() => shell.pending == null && shell.active.kind == "help" &&
                                      shell.active.painted,
                                "open guide");
                    var guide = shell.active;
                    await Task.Delay(160);
                    meter.stage = "back-" + i;
                    await guide.editorPage.ExecuteScriptAsync(
                        "tabList.firstElementChild.firstElementChild.click()");
                    await Until(() => shell.active == this && shell.pending == null, "back home");
                    await Task.Delay(160);
                    if (i == 0)
                    {
                        await CheckJS(
                            this,
                            @"!tabLine.hidden && homePage.getBoundingClientRect().top>=tabLine.getBoundingClientRect().bottom-1 &&
                            Array.from(tabList.children).every(t=>[t.firstChild,t.lastChild].every(b=>{
                                let r=b.getBoundingClientRect();return b.contains(document.elementFromPoint(r.x+r.width/2,r.y+r.height/2))
                            }))",
                            "home tabs visible and hit tested");
                        await CheckJS(this, "homePosition()===homeOrigin && !$('#files').hidden",
                                      "cover and buttons stable on returning home");
                        await Snapshot(this, "homeTabs");
                    }
                    meter.stage = "forward-" + i;
                    await editorPage.ExecuteScriptAsync("act('help')");
                    await Until(() => shell.active == guide && shell.pending == null, "return guide");
                    await Task.Delay(160);
                    meter.stage = "close-" + i;
                    await guide.editorPage.ExecuteScriptAsync(
                        i % 2 == 0 ? "tabList.lastElementChild.lastElementChild.click()"
                                   : "key('KeyW','w')");
                    await Until(() =>
                                    shell.tabs.Count == 1 && shell.active == this && shell.pending == null,
                                "close guide");
                    await Task.Delay(190);
                    await CheckJS(this, "homePosition()===homeOrigin && tabLine.hidden && !homePage.hidden",
                                  "cover stable after close " + i);
                    if (i == 3)
                    {
                        meter.stage = "dark";
                        await editorPage.ExecuteScriptAsync("applyTheme('dark')");
                        await Task.Delay(400);
                    }
                    if (meter.error != null)
                        throw new Exception(meter.error);
                }
                await TestEditorFrames(meter);
                gaps = Int32.Parse(await core.ExecuteScriptAsync("window.surfaceGaps"));
                lock (meter.values) samples.AddRange(meter.values);
            }
            File.WriteAllLines(
                Path.Combine(check, "frames.csv"),
                new[] { "ms,stage,logo,contrast,mean,w,h" }.Concat(samples.Select(
                    v => String.Join(",", v.ms, v.stage, v.brand, v.contrast, v.mean, v.w, v.h))));
            int blanks = samples.Count(v => v.brand < 40 || v.contrast < 30);
            File.AppendAllText(log, "frames " + samples.Count + "; empty surfaces " + gaps +
                                        "; logo missing " + blanks + "\n");
            if (Enumerable.Range(0, 8).Any(i => !samples.Any(v => v.stage == "close-" + i)))
                throw new Exception("Missing close samples");
            if (samples.Count < 32)
                throw new Exception("Insufficient frames");
            if (gaps > 0 || blanks > 0)
                throw new Exception("Visual gaps during transitions");
            File.AppendAllText(log, "MOTION OK");
            shell.EndTest();
        }
        catch (Exception e)
        {
            Fail(e.ToString());
        }
    }
}
#endif
