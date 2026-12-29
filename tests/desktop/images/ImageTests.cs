using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task ChooseMode(string mode, string folder, string chosen)
    {
        await editorPage.ExecuteScriptAsync("act('imagePrefs');imageMode.value='" + mode +
                                            "';subdir.value=" + json.Serialize(folder) +
                                            ";changeChoice()");
        if (chosen != null)
        {
            pickedLibrary = chosen;
            Send(new { type = "libraryPicked", path = chosen });
            await CheckJS(this, "imageLibrary===" + json.Serialize(chosen), "native selection callback");
        }
        await editorPage.ExecuteScriptAsync("form.querySelector('[value=ok]').click()");
        await CheckJS(this, "!settings.open&&imagePlan.mode==='" + mode + "'", "applied " + mode);
    }
    async Task TestLocations()
    {
        var root = Path.Combine(check, "图片存放测试", Guid.NewGuid().ToString("N").Substring(0, 6));
        string sourceDir = Path.Combine(root, "文档"), destDir = Path.Combine(root, "副本"),
               library = Path.Combine(root, "固定 图库 #1 (中文)");
        foreach (var dir in new[] { sourceDir, destDir, library })
            Directory.CreateDirectory(dir);
        var doc = Path.Combine(sourceDir, "会议 记录 #1 (周报).md");
        WriteDoc(doc, "# 插入图片\n\n");
        LoadDoc(doc, false);
        await CheckJS(this, "currentPath && value().includes('插入图片')", "image fixture");
        await editorPage.ExecuteScriptAsync("act('imagePrefs')");
        await CheckJS(this, "!$('#images').hidden&&$('#imageDestination').textContent.endsWith('assets')",
                      "default directory preview");
        await Snapshot(this, "imagesPage");
        await editorPage.ExecuteScriptAsync(
            "subdir.value='../forbidden';form.querySelector('[value=ok]').click()");
        await CheckJS(this, "settings.open&&!feedback.hidden&&feedback.classList.contains('error')",
                      "invalid subdirectory blocked");
        await editorPage.ExecuteScriptAsync("form.querySelector('.caption button').click()");
        await CheckJS(this, "!settings.open&&imagePlan.folder==='assets'", "cancel bad path");
        await editorPage.ExecuteScriptAsync(
            "act('imagePrefs');imageMode.value='library';form.querySelector('[value=ok]').click()");
        await CheckJS(this, "settings.open&&!feedback.hidden", "missing library blocked");
        await editorPage.ExecuteScriptAsync("form.querySelector('.bottom [value=cancel]').click()");
        await editorPage.ExecuteScriptAsync(
            @"window.addPicture=async(n=1,action='paste')=>{let c=document.createElement('canvas');c.width=173;c.height=59;let ctx=c.getContext('2d');ctx.fillStyle='#1b7365';ctx.fillRect(0,0,173,59);ctx.fillStyle='white';ctx.font='16px sans-serif';ctx.fillText('图片测试',40,33);
            const blob=await new Promise(r=>c.toBlob(r));const dt=new DataTransfer();for(let i=0;i<n;i++)dt.items.add(new File([blob],'note'+i+'.png',{type:'image/png'}));
            const evt=new Event(action,{bubbles:true,cancelable:true});Object.defineProperty(evt,action==='drop'?'dataTransfer':'clipboardData',{value:dt});area().dispatchEvent(evt)}");
        await editorPage.ExecuteScriptAsync("act('codeMode');cm.setCursor(cm.lastLine(),0);addPicture()");
        await CheckJS(this, "!pasteBusy&&value().includes('assets/vellnib-')", "paste default source");
        await ChooseMode("sidecar", "assets", null);
        await editorPage.ExecuteScriptAsync("cm.replaceSelection('\\n\\n');addPicture()");
        await CheckJS(this, "!pasteBusy&&value().includes('.assets/vellnib-')", "per document");
        await ChooseMode("beside", "assets", null);
        await editorPage.ExecuteScriptAsync("cm.replaceSelection('\\n\\n');addPicture()");
        await CheckJS(this, "!pasteBusy&&value().includes('](vellnib-')", "beside document");
        await ChooseMode("folder", "配图 #2 (原图)", null);
        await editorPage.ExecuteScriptAsync("cm.replaceSelection('\\n\\n');addPicture(2)");
        await CheckJS(this, "!pasteBusy&&value().split('vellnib-').length===6",
                      "multi paste custom directory");
        await ChooseMode("library", "assets", library);
        await editorPage.ExecuteScriptAsync("cm.replaceSelection('\\n\\n');addPicture()");
        await CheckJS(this,
                      "!pasteBusy&&value().includes('file:///')&&value().split('vellnib-').length===7",
                      "absolute library link");
        await editorPage.ExecuteScriptAsync("act('save')");
        await Until(() => File.ReadAllText(doc).Contains("file:///"), "save attachments");
        var saved = File.ReadAllText(doc);
        Confirm(!saved.Contains(".vellnib-media") && !saved.Contains("data:image"), "native Markdown only");
        Confirm(Directory.GetFiles(Path.Combine(sourceDir, "assets")).Length == 1 &&
                    Directory.GetFiles(Path.Combine(sourceDir, "配图 #2 (原图)")).Length == 2 &&
                    Directory
                            .GetFiles(Path.Combine(sourceDir,
                                                   Path.GetFileNameWithoutExtension(doc) + ".assets"))
                            .Length == 1 &&
                    Directory.GetFiles(sourceDir, "*.png").Length == 1 &&
                    Directory.GetFiles(library, "*.png").Length == 1,
                "six actual files in five locations");
        await editorPage.ExecuteScriptAsync("act('writeMode')");
        await Task.Delay(680);
        File.WriteAllText(Path.Combine(check, "images-check.json"),
                          await editorPage.ExecuteScriptAsync(
                              @"[value(),[...area().querySelectorAll('img')].map(i=>[i.getAttribute('src'" +
                              @"),i.getAttribute('srcset'),i.naturalWidth])]"));
        await CheckJS(this,
                      "area().querySelectorAll('img').length===6 && " +
                      "[...area().querySelectorAll('img')].every(i=>i.naturalWidth===173)",
                      "all images render in rich editor");
        await editorPage.ExecuteScriptAsync("act('imagePrefs')");
        await Snapshot(this, "libraryPage");
        await editorPage.ExecuteScriptAsync(
            "$('#defaults').click();form.querySelector('[value=ok]').click()");
        await CheckJS(this, "!settings.open&&imagePlan.mode==='folder'&&imagePlan.folder==='assets'",
                      "reset also restores image preferences");
        imagePlan = null;
        Confirm(CurrentPlan.roots.Contains(library), "approval retained on restart after reset");
        var other = Path.Combine(destDir, Path.GetFileName(doc));
        SaveTo(other, LF(saved));
        Confirm(Directory.GetFiles(destDir, "*.png", SearchOption.AllDirectories).Length == 5 &&
                    File.ReadAllText(other) == saved,
                "save as copies relative pictures, leaves fixed library");
        LoadDoc(other, false);
        await CheckJS(this,
                      "currentPath.includes('副本')&&area().querySelectorAll('img').length===6&&[...area(" +
                      ").querySelectorAll('img')].every(i=>i.naturalWidth===173)",
                      "reopen moved document");
        await editorPage.ExecuteScriptAsync(
            "window.embeddedTest=null;renderExport($('#print'),'html').then(h=>{window.embeddedTest=h." +
            "split('data:image/png').length-1;clearExport()})");
        await CheckJS(this, "window.embeddedTest===6", "all images embedded in HTML");
        await editorPage.ExecuteScriptAsync(
            "window.embeddedTest=null;renderExport($('#print'),'docx').then(h=>{window.embeddedTest=h." +
            "split('data:image/png').length-1;clearExport()})");
        await CheckJS(this, "window.embeddedTest===6", "all images embedded for office");
        await CheckJS(shell.tabs.Last(), "imagePlan.mode==='folder'&&imageVersion>1",
                      "preferences propagated across tabs");
        await editorPage.ExecuteScriptAsync("applyTheme('dark');act('imagePrefs')");
        shell.ClientSize = new Size(830, 620);
        await Task.Delay(450);
        await CheckJS(this,
                      "settings.clientWidth>=settings.scrollWidth-1 && " +
                      "settings.clientHeight>=settings.scrollHeight-1&&$('#defaults')." +
                      "getBoundingClientRect().bottom<innerHeight",
                      "compact preference layout");
        await Snapshot(this, "imageSettingsSmall");
    }
    async Task TestRichImages()
    {
        shell.ClientSize = new Size(1536, 960);
        await editorPage.ExecuteScriptAsync(
            "form.querySelector('.bottom [value=cancel]').click();applyTheme('light')");
        await Task.Delay(260);
        string parent = Path.GetDirectoryName(file);
        var library = CurrentPlan.roots.Single();
        await ChooseMode("library", "assets", library);
        var rich = Path.Combine(parent, "排版模式.md");
        WriteDoc(rich, "测试图片\n");
        LoadDoc(rich, false);
        await CheckJS(this, "!raw&&value().includes('测试图片')", "rich test document");
        await editorPage.ExecuteScriptAsync(
            "area().focus();getSelection().collapse(area().querySelector('p').firstChild,2);addPicture()");
        await CheckJS(
            this,
            "!pasteBusy&&value().includes('file:///')&&area().querySelector('img')?.naturalWidth===173",
            "rich paste renders library image");
        await CheckJS(
            this,
            "$('#toast button')?.textContent==='打开位置'&&$('#toast').textContent.includes('固定 图库')",
            "quick open image folder");
        await editorPage.ExecuteScriptAsync("act('save')");
        await Until(() => File.ReadAllText(rich).Contains("file:///"), "rich roundtrip");
        Confirm(!File.ReadAllText(rich).Contains("vellnib-media"),
                "saved links independent of internal origin");
        await editorPage.ExecuteScriptAsync(
            "act('codeMode');cm.replaceRange('文',{line:0,ch:0});act('writeMode')");
        await CheckJS(this, "area().querySelector('img')?.naturalWidth===173&&value().includes('file:///')",
                      "rich/source roundtrip");
        var rename = Path.Combine(parent, "另存为.md");
        var oldFile = Directory.GetFiles(library, "*.png").First();
        string name = Path.GetFileName(oldFile), docText = "![图片](" + name + ")";
        var otherRoot = Path.Combine(parent, "同名测试");
        Directory.CreateDirectory(otherRoot);
        File.Copy(oldFile, Path.Combine(parent, name));
        File.WriteAllText(Path.Combine(otherRoot, name), "keep");
        var conflictPath = Path.Combine(otherRoot, "保留.md");
        bool blocked = false;
        try
        {
            SaveTo(conflictPath, docText);
        }
        catch (IOException)
        {
            blocked = true;
        }
        Confirm(blocked && !File.Exists(conflictPath) &&
                    File.ReadAllText(Path.Combine(otherRoot, name)) == "keep",
                "no silent overwrite on conflict");
        var unapproved = new Uri(Path.Combine(parent, name)).AbsoluteUri;
        var remote = new Uri("https://" + Host + MediaRoute + "?file=" + Uri.EscapeDataString(unapproved));
        Confirm(ResolveImage(remote, rename, CurrentPlan) == null, "reject file outside chosen library");
        Confirm(LocalImage(parent, @"..\image.png") == null, "reject parent traversal");
        await editorPage.ExecuteScriptAsync("act('examples');act('examples')");
        await Until(() => shell.active.kind == "examples" && shell.active.painted, "examples visible");
        var examples = shell.active;
        await CheckJS(examples, "value().includes('Markdown 语法示例')&&tabRows.length===3&&!lastDirty",
                      "example opens once without replacing editor");
        await shell.SwitchAsync(this);
        await CheckJS(
            this,
            "!raw&&value().startsWith('文')&&lastDirty&&area().querySelector('img')?.naturalWidth===173",
            "unsaved rich edit survives switch");
        await editorPage.ExecuteScriptAsync("act('new')");
        await Until(() => shell.active != this && shell.active.kind == "new" && shell.active.painted,
                    "untitled tab");
        var blank = shell.active;
        await blank.editorPage.ExecuteScriptAsync(
            @"area().focus();getSelection().collapse(area().firstElementChild,0);
            const canvas=document.createElement('canvas');canvas.width=43;canvas.height=12;host('pasteImage',canvas.toDataURL(),'')");
        await CheckJS(
            blank,
            "!currentPath&&value().includes('file:///')&&area().querySelector('img')?.naturalWidth===43",
            "untitled paste to fixed library");
        await blank.editorPage.ExecuteScriptAsync("act('imagePrefs')");
        await CheckJS(blank, "$('#imageDestination').textContent.includes('固定 图库')",
                      "library preview for untitled");
        await blank.editorPage.ExecuteScriptAsync("form.querySelector('.bottom [value=cancel]').click()");
        await blank.ChooseMode("folder", "新文档配图", null);
        string newNote = Path.Combine(parent, "未命名后保存.md"),
               newImages = Path.Combine(parent, "新文档配图");
        blank.testSaveChoice = "";
        await blank.editorPage.ExecuteScriptAsync("host('pasteImage',canvas.toDataURL(),'')");
        await Until(() => blank.testSaveChoice == null && !blank.busy, "cancel first save dialog");
        await CheckJS(blank,
                      "!currentPath&&$('#toast').textContent.includes('已取消插图')&&area()." +
                      "querySelectorAll('img').length===1",
                      "cancel keeps original draft");
        Confirm(!File.Exists(newNote) && !Directory.Exists(newImages),
                "cancel leaves no attachment or document");
        blank.testSaveChoice = newNote;
        await blank.editorPage.ExecuteScriptAsync("host('pasteImage',canvas.toDataURL(),'')");
        await CheckJS(blank,
                      "currentPath&&value().includes('/" +
                      "vellnib-')&&area().querySelectorAll('img').length===2&&[...area()." +
                      "querySelectorAll('img')].every(i=>i.naturalWidth===43)",
                      "first save followed by image insert");
        await blank.editorPage.ExecuteScriptAsync("act('save')");
        await Until(
            () =>
                File.Exists(newNote) &&
                File.ReadAllText(newNote).Split(new[] { "vellnib-" }, StringSplitOptions.None).Length == 3,
            "mixed paths saved");
        Confirm(Directory.GetFiles(newImages, "*.png").Length == 1 &&
                    File.ReadAllText(newNote).Contains("file:///"),
                "first attachment placement and earlier library path");
        await shell.SwitchAsync(this);
        await CheckJS(this, "imagePlan.mode==='folder'&&imagePlan.folder==='新文档配图'",
                      "updated setting shared with first tab");
        await editorPage.ExecuteScriptAsync("act('codeMode');cm.setCursor(cm.lastLine(),0);cm." +
                                            "replaceSelection('\\n\\n');addPicture(1,'drop')");
        await CheckJS(this,
                      "!pasteBusy&&value().split('vellnib-').length===3&&value().includes(" +
                      "encodeURIComponent('新文档配图')+'/vellnib-')",
                      "drop respects newly selected folder");
        await editorPage.ExecuteScriptAsync("act('writeMode')");
        await CheckJS(this,
                      "area().querySelectorAll('img').length===2&&[...area().querySelectorAll('img')]." +
                      "every(i=>i.naturalWidth===173)",
                      "dropped images visible in rich view");
    }

    async Task TestDistinctImages()
    {
        string dir = Path.Combine(check, "同名文档检查");
        string[] labels = { "海边", "山间" };
        int[] widths = { 83, 117 };
        var paths = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            var root = Path.Combine(dir, labels[i]);
            var sub = Directory.CreateDirectory(Path.Combine(root, "配图"));
            using (var bmp = new Bitmap(widths[i], 39))
            {
                using (var g = Graphics.FromImage(bmp)) g.Clear(i == 0 ? Color.Teal : Color.Orange);
                bmp.Save(Path.Combine(sub.FullName, "封面.png"), ImageFormat.Png);
            }
            paths.Add(Path.Combine(root, "周报.md"));
            File.WriteAllText(paths.Last(),
                              "# " + labels[i] + "\n\n![同名配图](配图/封面.png)\n\n" +
                                  String.Concat(Enumerable.Repeat("只有这篇文档中的段落。\n\n", 75)) +
                                  "END-" + widths[i] + "\n");
        }
        shell.OpenMany(paths, null);
        await Until(() => shell.active.file == paths[1] && shell.pending == null &&
                          shell.tabs.All(t => t.painted),
                    "open same-name documents");
        foreach (int i in new[] { 0, 1, 0 })
        {
            var t = shell.FindDoc(paths[i]);
            await shell.SwitchAsync(t);
            Confirm(await shell.FrontIs(t), "one interactive frame " + i);
            await CheckJS(
                t,
                "area().querySelector('img')?.naturalWidth===" + widths[i] +
                    " && value().includes('配图/封面.png') && !value().includes('vellnib-community.invalid')",
                "independent relative image " + i);
            await t.editorPage.ExecuteScriptAsync(
                "window.staged=false;renderExport($('#print'),'pdf').then(()=>window.staged=true)");
            await CheckJS(t,
                          "window.staged && parent.document.querySelector('#print img')?.naturalWidth===" +
                              widths[i] +
                              " && parent.document.getElementById('print').textContent.includes('END-" +
                              widths[i] + "')",
                          "print layout owner " + i);
            if (!await core.PrintToPdfAsync(Path.Combine(check, "relative" + i + ".pdf")))
                throw new Exception("PDF multipage " + i);
            await t.editorPage.ExecuteScriptAsync("clearExport()");
            await CheckJS(t, "!parent.document.getElementById('print').childElementCount",
                          "clear print layout " + i);
        }
        await shell.active.editorPage.ExecuteScriptAsync("act('close')");
        await Until(() => shell.FindDoc(paths[0]) == null && shell.active.file == paths[1],
                    "remove iframe on close");
        var n = await core.ExecuteScriptAsync("document.querySelectorAll('iframe').length");
        Confirm(n == shell.tabs.Count.ToString(), "no orphan editor after close");
        await CheckJS(shell.active, "area().querySelector('img')?.naturalWidth===117",
                      "remaining image correct");
    }
}
