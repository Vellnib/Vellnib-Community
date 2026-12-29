using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    async Task ImportDoc()
    {
        using (var d = new OpenFileDialog { Filter = "Word 与网页文档|*.docx;*.html;*.htm;*.rtf;*.odt",
                                            RestoreDirectory = true })
        {
            if (d.ShowDialog(shell) != DialogResult.OK)
                return;
            await ImportFrom(d.FileName);
        }
    }
    async Task ImportFrom(string inFile)
    {
        string format = Path.GetExtension(inFile).TrimStart('.').ToLowerInvariant();
        if (format == "htm")
            format = "html";
        if (!new[] { "docx", "html", "rtf", "odt" }.Contains(format))
            throw new IOException("不支持此文件类型。");
        var start = new ProcessStartInfo(
            GetPandoc(), "--sandbox -f " + format + " -t gfm --wrap=none \"" + inFile +
                             "\"") { CreateNoWindow = true,
                                       UseShellExecute = false,
                                       RedirectStandardOutput = true,
                                       RedirectStandardError = true,
                                       StandardOutputEncoding = Encoding.UTF8,
                                       WorkingDirectory = Path.GetDirectoryName(GetPandoc()) };

        Send(new { type = "tip", text = "正在本机转换文档…" });
        var content =
            await Task.Run(() =>
                           {
                               using (var p = Process.Start(start))
                               {
                                   var text = p.StandardOutput.ReadToEndAsync();
                                   var error = p.StandardError.ReadToEndAsync();
                                   if (!p.WaitForExit(30000))
                                   {
                                       p.Kill();
                                       throw new IOException("导入超时。");
                                   }
                                   if (p.ExitCode != 0)
                                       throw new IOException(
                                           "转换失败，请检查文件格式。" +
                                           error.Result.Substring(0, Math.Min(error.Result.Length, 180)));
                                   string converted = LF(text.Result);
                                   if (String.IsNullOrWhiteSpace(converted))
                                       throw new IOException("未找到可导入的文字。");
                                   return converted;
                               }
                           });
        if (!closing && !IsDisposed)
            OpenCopy(content, "已导入到新标签，请另存为 Markdown 文档。");
    }
}
