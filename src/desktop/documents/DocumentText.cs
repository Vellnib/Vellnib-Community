using System.IO;
using System.Linq;
using System.Text;
using System;

internal static class DocumentText
{
    internal const int MaxBytes = 16 * 1024 * 1024;

    internal static string Read(string path, out byte[] bytes, out bool hasBom)
    {
        if (!IsSupported(path))
            throw new IOException("请选择 Markdown 或 TXT 文件。");
        if (new FileInfo(path).Length > MaxBytes)
            throw new IOException("当前版本支持 16 MB 以内的文本文件。");

        bytes = File.ReadAllBytes(path);
        hasBom = bytes.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble());
        int start = hasBom ? 3 : 0;
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            throw new IOException("文件不是有效的 UTF-8 文本，请先转换编码。");
        }
        if (text.Contains('\0'))
            throw new IOException("无法编辑二进制文件或 UTF-16 文本。");
        return text;
    }

    internal static bool IsSupported(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
        case ".md":
        case ".markdown":
        case ".mdown":
        case ".mkd":
        case ".txt":
            return true;
        default:
            return false;
        }
    }

    internal static byte[] Encode(string normalized, string newline, bool includeBom)
    {
        var preamble = includeBom ? Encoding.UTF8.GetPreamble() : new byte[0];
        return preamble.Concat(Encoding.UTF8.GetBytes(normalized.Replace("\n", newline))).ToArray();
    }
}
