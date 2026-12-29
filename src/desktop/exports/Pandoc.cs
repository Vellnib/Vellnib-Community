using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    static string PluginSetting
    {
        get {
            return Path.Combine(Data, "pandoc-path.txt");
        }
    }
    string activePandoc = null, pluginVersion = "";
    HashSet<string> writers = new HashSet<string>();
    static string QueryPandoc(string exe, string option)
    {
        using (var p = Process.Start(new ProcessStartInfo(exe, option) {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(exe)
        }))
        {
            var result = p.StandardOutput.ReadToEndAsync();
            var errors = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(6000))
            {
                p.Kill();
                throw new IOException("组件检测超时。");
            }
            if (p.ExitCode != 0)
                throw new IOException("Pandoc 不可用。" +
                                      errors.Result.Substring(0, Math.Min(errors.Result.Length, 150)));
            return result.Result;
        }
    }
    static IEnumerable<string> PluginLocations()
    {
        if (File.Exists(PluginSetting))
            yield return File.ReadAllText(PluginSetting).Trim();
        foreach (string root in new[] {
                     Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                 })
        {
            if (!String.IsNullOrEmpty(root))
                yield return Path.Combine(root, "Pandoc", "pandoc.exe");
        }
    }
    bool DetectPlugin(IEnumerable<string> paths)
    {
        activePandoc = null;
        pluginVersion = "";
        writers.Clear();
        foreach (string candidate in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!File.Exists(candidate) ||
                    !Path.GetFileName(candidate).Equals("pandoc.exe", StringComparison.OrdinalIgnoreCase))
                    continue;
                var m = Regex.Match(QueryPandoc(candidate, "--version"),
                                    @"^pandoc(?:\.exe)?\s+((\d+)(?:\.\d+)+)", RegexOptions.IgnoreCase);
                if (!m.Success || int.Parse(m.Groups[2].Value) < 3)
                    continue;
                var found = QueryPandoc(candidate, "--list-output-formats")
                                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (!found.Contains("docx"))
                    continue;
                writers = new HashSet<string>(found);
                activePandoc = candidate;
                pluginVersion = m.Groups[1].Value;
                return true;
            }
            catch (Exception)
            {
            }
        }
        return false;
    }
    void SendFormats()
    {
        Send(new { type = "catalog", formats = outputs, version = pluginVersion,
                   available = writers.ToArray() });
    }
    async Task CheckPlugin(bool choose)
    {
        if (choose)
        {
            using (var d = new OpenFileDialog { Filter = "Pandoc 程序|pandoc.exe",
                                                Title = "选择从官网安装或解压的 pandoc.exe",
                                                RestoreDirectory = true })
            {
                if (d.ShowDialog(shell) != DialogResult.OK)
                {
                    SendFormats();
                    return;
                }
                string exe = d.FileName;
                if (MessageBox.Show(shell, "将调用以下程序转换文档，请确认它来自可信来源。\n" + exe,
                                    AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Information,
                                    MessageBoxDefaultButton.Button2) != DialogResult.OK)
                {
                    SendFormats();
                    return;
                }
                if (await Task.Run(() => DetectPlugin(new[] { exe })))
                    File.WriteAllText(PluginSetting, exe);
                else
                    Send(new { type = "tip", text = "请使用 Pandoc 3.x 或更新版本。" });
            }
        }
        if (!choose || activePandoc == null)
            await Task.Run(() => DetectPlugin(PluginLocations()));
        SendFormats();
    }
    string GetPandoc()
    {
        if (activePandoc == null || !File.Exists(activePandoc))
        {
            if (!DetectPlugin(PluginLocations()))
                throw new IOException(
                    "未找到 Pandoc 3 或更高版本。请在「文件 → 导出」中选择扩展格式并安装组件。");
        }
        return activePandoc;
    }
    void ConvertFormat(OutputKind fmt, string content, string target)
    {
        var exe = GetPandoc();
        if (!writers.Contains(fmt.id))
            throw new IOException("当前 Pandoc 不支持此格式，请更新后重试。");
        string reader = fmt.mode == "rich" ? "html" : "markdown-raw_html-raw_tex-yaml_metadata_block";
        string extra = fmt.id == "epub3" ? " --metadata=lang:zh-CN"
                       : (fmt.id == "latex" || fmt.id == "opml" || fmt.id == "rtf") ? " --standalone"
                                                                                    : "";
        var start = new ProcessStartInfo(exe, "--sandbox --from=" + reader + " --to=" + fmt.id + extra +
                                                  " --output=\"" + target + "\"") {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardInput = true,
            RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(exe)
        };
        using (var p = Process.Start(start))
        {
            var errors = p.StandardError.ReadToEndAsync();
            byte[] bytes = new UTF8Encoding(false).GetBytes(content);
            var input = p.StandardInput.BaseStream.WriteAsync(bytes, 0, bytes.Length)
                            .ContinueWith(t =>
                                          {
                                              p.StandardInput.Close();
                                              t.GetAwaiter().GetResult();
                                          });
            if (!p.WaitForExit(90000))
            {
                p.Kill();
                throw new IOException("转换超时，请检查图片大小或分段导出。");
            }
            if (p.ExitCode != 0)
                throw new IOException(fmt.title + " 转换失败。\n" +
                                      errors.Result.Substring(0, Math.Min(380, errors.Result.Length)));
            input.GetAwaiter().GetResult();
        }
    }
}
