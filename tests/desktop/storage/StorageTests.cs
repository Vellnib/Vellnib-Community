using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;
partial class EditorTab
{
    async Task ChooseStorage(int index, string dir)
    {
        selectedStorage.Add(dir);
        Send(new { type = "storagePicked", index = index, path = dir });
        await CheckJS(this, "editStorage[storageKinds[" + index + "]]===" + json.Serialize(dir),
                      "native picker callback " + index);
    }
    async Task OpenStorage()
    {
        await editorPage.ExecuteScriptAsync("openSettings('storage')");
        await CheckJS(this,
                      "settings.open&&!$('#storage').hidden&&storageRows.every(r=>r.usage.textContent!=='" +
                          "计算中…'&&r.output.textContent.length>4)",
                      "storage page and usage");
    }
    async Task ApplyStorageTest()
    {
        await editorPage.ExecuteScriptAsync("form.querySelector('[value=ok]').click()");
        await Task.Delay(250);
        if ("true" == await editorPage.ExecuteScriptAsync("settings.open"))
            throw new Exception("Apply failed " +
                                await editorPage.ExecuteScriptAsync("feedback.innerText"));
    }
    async void RunStorageTests()
    {
        try
        {
            await Until(() => painted, "ready for storage");
            var phase = Environment.GetEnvironmentVariable("VELLNIB_PHASE");
            string testRoot = Path.Combine(check, "storage-tests-" + Path.GetFileName(Anchor), "路径 测试");
            Directory.CreateDirectory(testRoot);
            string home = Path.Combine(testRoot, StorageNames[0]),
                   hist = Path.Combine(testRoot, StorageNames[1]),
                   browser = Path.Combine(testRoot, StorageNames[2]);
            string draft = "draft-2147483646-abcdbbec";
            string doc = Path.Combine(testRoot, "例子.md");
            string conflict = Path.Combine(testRoot, "临时选择", StorageNames[2]);
            if (phase == "storage1")
            {
                await editorPage.ExecuteScriptAsync("act('start');applyTheme('warm');localStorage." +
                                                    "sideWidth='248';localStorage.lastExport='docx'");
                File.WriteAllText(RecentFile, doc);
                File.WriteAllText(PluginSetting, "plugin marker");
                StoreEntry(draft, "暂存", "不要丢失的草稿");
                RememberVersion(doc, "修改前的文本");
                Confirm(Directory.GetFiles(Vault, "version-*.bin").Length == 1,
                        "history written in nested profile");
                await OpenStorage();
                await Snapshot(this, "storage-settings");
                await ChooseStorage(0, home);
                await CheckJS(this, "storageRows[2].output.textContent.endsWith('VellnibCommunity\\\\WebView')",
                              "linked profile");
                await editorPage.ExecuteScriptAsync("form.querySelector('[value=cancel]').click()");
                Confirm(storage.pending == null && !Directory.Exists(home),
                        "cancel creates no data at selected location");
                await OpenStorage();
                Directory.CreateDirectory(conflict);
                File.WriteAllText(Path.Combine(conflict, "leave.txt"), "sentinel");
                await ChooseStorage(2, conflict);
                await editorPage.ExecuteScriptAsync("form.querySelector('[value=ok]').click()");
                await CheckJS(
                    this, "settings.open&&!feedback.hidden&&feedback.textContent.includes('已有其他内容')",
                    "nonempty destination rejected");
                await editorPage.ExecuteScriptAsync("storageRows[2].reset.click()");
                await ChooseStorage(0, home);
                await ChooseStorage(1, hist);
                await ChooseStorage(2, browser);
                await editorPage.ExecuteScriptAsync("$('#defaults').click();$('#undoDefaults').click()");
                await CheckJS(this, "storageRows.every(r=>!r.reset.hidden)", "undo full defaults");
                await Snapshot(this, "storage-changes");
                await editorPage.ExecuteScriptAsync(
                    "imageMode.value='sidecar';form.elements.namedItem('size').value=19");
                await ApplyStorageTest();
                Confirm(storage.pending != null && Data == Anchor, "changes deferred until restart");
            }
            else
            {
                File.AppendAllText(log, "startup: " + storageMessage + "\n");
                Confirm(ReadEntry(EntryFile(draft))[1] == "不要丢失的草稿", "encrypted draft intact");
                Confirm(ReadEntry(Directory.GetFiles(Vault, "version-*.bin").Single())[1] == "修改前的文本",
                        "encrypted history intact");
                Confirm(File.ReadAllText(PluginSetting) == "plugin marker" &&
                            File.ReadAllText(RecentFile) == doc,
                        "plugin setting + recent");
                Confirm(CurrentPlan.mode == "sidecar", "image plan migrated");
                await CheckJS(this,
                              "theme==='warm'&&prefs.size===19&&localStorage.sideWidth==='248'&&" +
                                  "localStorage.lastExport==='docx'",
                              "WebView preferences intact");
                if (phase == "storage2")
                {
                    Confirm(Data == home && Vault == hist && ProfileDir == browser &&
                                storage.pending == null,
                            "three independent folders");
                    await OpenStorage();
                    await editorPage.ExecuteScriptAsync(
                        "clearCacheButton.click();clearCacheButton.click()");
                    await CheckJS(
                        this,
                        "$('#clearResult').textContent.includes('已清理')&&prefs.size===19&&theme==='warm'",
                        "WebView disk cache cleared");
                    Confirm(ReadEntry(EntryFile(draft))[1] == "不要丢失的草稿",
                            "disk cache clear keeps drafts");
                    await editorPage.ExecuteScriptAsync(
                        "storageRows[1].reset.click();storageRows[2].reset.click()");
                    await ApplyStorageTest();
                }
                else if (phase == "storage3")
                {
                    Confirm(Data == home && Vault == Path.Combine(home, "Versions") &&
                                ProfileDir == Path.Combine(home, "WebView"),
                            "history and cache follow data");
                    await OpenStorage();
                    await editorPage.ExecuteScriptAsync("storageRows[0].reset.click()");
                    await ApplyStorageTest();
                }
                else if (phase == "storage4")
                {
                    Confirm(Data == Anchor && ProfileDir == Path.Combine(Anchor, "WebView"),
                            "default paths restored");
                    await OpenStorage();
                    await ChooseStorage(0, home);
                    await ApplyStorageTest();
                    await OpenStorage();
                    await editorPage.ExecuteScriptAsync("$('#storageInfo button').click()");
                    await ApplyStorageTest();
                    Confirm(storage.pending == null, "undo scheduled migration");
                    var unavailable = Path.Combine(testRoot, "已移除", StorageNames[0]);
                    Directory.CreateDirectory(Directory.GetParent(unavailable).FullName);
                    await OpenStorage();
                    await ChooseStorage(0, unavailable);
                    await ApplyStorageTest();
                    Directory.Move(Directory.GetParent(unavailable).FullName,
                                   Path.Combine(testRoot, "已改名"));
                }
                else
                {
                    Confirm(Data == Anchor && storageMessage.Contains("未迁移") && storage.pending == null,
                            "failed move keeps active profile");
                    Confirm(File.ReadAllText(Path.Combine(conflict, "leave.txt")) == "sentinel",
                            "unrelated data untouched");
                    var retry = Path.Combine(testRoot, "写入失败");
                    Directory.CreateDirectory(retry);
                    var move = new Locations { data = Path.Combine(retry, StorageNames[0]) };
                    var interrupted = false;
                    using (var busy = new FileStream(EntryFile(draft), FileMode.Open, FileAccess.Read,
                                                     FileShare.None))
                    {
                        try
                        {
                            MigrateLocations(move);
                        }
                        catch (IOException)
                        {
                            interrupted = true;
                        }
                    }
                    Confirm(interrupted && Data == Anchor && File.ReadAllText(RecentFile) == doc &&
                                ReadEntry(EntryFile(draft))[1] == "不要丢失的草稿" &&
                                !File.Exists(Path.Combine(move.data, "recent.txt")),
                            "interrupted copy rolls back and preserves original");
                    File.AppendAllText(log, "STORAGE OK");
                }
            }
            shell.EndTest();
        }
        catch (Exception e)
        {
            Fail(e.ToString());
        }
    }
}
