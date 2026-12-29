using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    async Task CaptureDocument(string kind, string target)
    {
        string bounds = await editorPage.ExecuteScriptAsync("prepareImageCapture()");
        var size = json.Deserialize<int[]>(bounds);
        if (size == null || size.Length != 3 || size[0] < 1 || size[1] < 1 || size[1] > 30000)
            throw new IOException("长图高度超过限制，请分段导出或改用 PDF。");
        var args =
            new { format = kind, captureBeyondViewport = true, fromSurface = true,
                  clip = new { x = size[2], y = 0, width = size[0], height = size[1], scale = 1.0 } };
        string response =
            await core.CallDevToolsProtocolMethodAsync("Page.captureScreenshot", json.Serialize(args));
        string data = json.Deserialize<Dictionary<string, string>>(response)["data"];
        await Task.Run(() => File.WriteAllBytes(target, Convert.FromBase64String(data)));
    }
    async Task WriteExport(OutputKind fmt, string content, string path)
    {
        string tmp =
            Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + "." + fmt.ext);
        try
        {
            if (fmt.mode != "native")
                await Task.Run(() => ConvertFormat(fmt, content, tmp));
            else if (fmt.id == "png" || fmt.id == "jpeg")
                await CaptureDocument(fmt.id, tmp);
            else if (fmt.id == "pdf")
            {
                if (!await core.PrintToPdfAsync(tmp))
                    throw new IOException("无法导出 PDF。");
            }
            else
                await Task.Run(() => File.WriteAllText(tmp, content, new UTF8Encoding(false)));
            if (!File.Exists(tmp) || (new FileInfo(tmp).Length == 0 && content.Length > 0))
                throw new IOException("输出为空，未覆盖目标文件。");
            ReplaceFile(tmp, path);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
    async Task ExportFile(string id, string content)
    {
        var fmt = outputs.Single(f => f.id == id);
        using (var dialog =
                   new SaveFileDialog { Filter = fmt.title + "|*." + fmt.ext, DefaultExt = fmt.ext,
                                        FileName = Path.GetFileNameWithoutExtension(NameOfDoc()) +
                                                   (fmt.ext == "md" || fmt.ext == "txt" ? "-导出" : "") +
                                                   "." + fmt.ext,
                                        RestoreDirectory = true })
        {
            if (dialog.ShowDialog(shell) != DialogResult.OK)
                return;
            if (!Path.GetExtension(dialog.FileName)
                     .Equals("." + fmt.ext, StringComparison.OrdinalIgnoreCase))
                throw new IOException("请选择 ." + fmt.ext + " 文件。");
            if (shell.FindDoc(dialog.FileName) != null)
                throw new IOException("请另选导出文件，避免覆盖原文档。");
            Send(new { type = "working", text = "正在导出 " + fmt.title + "…" });
            await WriteExport(fmt, content, dialog.FileName);
            Send(new { type = "tip", text = "已导出 " + Path.GetFileName(dialog.FileName) });
        }
    }
}
