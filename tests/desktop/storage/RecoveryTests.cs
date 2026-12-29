using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task TestNonDestructiveCopies()
    {
        await shell.SwitchAsync(this);
        var path = file;
        var disk = File.ReadAllText(path);
        int count = shell.tabs.Count;
        await editorPage.ExecuteScriptAsync("act('codeMode');cm.replaceRange('原稿未保存',{line:0,ch:0});" +
                                            "cm.setCursor(0,3);update();act('history')");
        await CheckJS(
            this,
            "vaultBox.open&&timeline.children.length>0&&$('#excerpt').textContent.includes('测试图片')",
            "old version available");
        await editorPage.ExecuteScriptAsync("$('#restoreOne').click()");
        await Until(() => shell.tabs.Count == count + 1 && shell.pending == null && shell.active != this &&
                          shell.active.painted,
                    "restore in new tab");
        var recovered = shell.active;
        await CheckJS(
            recovered,
            "lastDirty&&!currentPath&&value().includes('测试图片')&&!value().includes('原稿未保存')",
            "version opens independently");
        await shell.SwitchAsync(this);
        await CheckJS(this, "raw&&lastDirty&&value().includes('原稿未保存')&&cm.getCursor().ch===3",
                      "original caret and changes after recovery");
        var sample = Path.Combine(Path.GetDirectoryName(path), "示例 导入.html");
        File.WriteAllText(
            sample, "<!doctype html><meta charset='UTF-8'><h1>本机导入</h1><p>转换后不覆盖原稿。</p>");
        if (!await Task.Run(() => DetectPlugin(PluginLocations())))
            throw new Exception("Missing Pandoc for import checks");
        await ImportFrom(sample);
        await Until(() => shell.tabs.Count == count + 2 && shell.pending == null && shell.active != this &&
                          shell.active.painted,
                    "import new tab");
        await CheckJS(shell.active,
                      "!currentPath&&lastDirty&&value().includes('转换后不覆盖原稿')&&area()." +
                      "querySelector('h1').textContent.includes('本机导入')",
                      "real Pandoc import as new draft");
        Confirm(shell.active.TabLabel != recovered.TabLabel && File.ReadAllText(path) == disk,
                "distinct unsaved titles and source on disk unchanged");
        await shell.SwitchAsync(this);
        await CheckJS(this, "lastDirty&&raw&&value().includes('原稿未保存')&&cm.getCursor().ch===3",
                      "source remains intact after import");
    }
}
