using System;

partial class EditorTab
{
    class OutputKind
    {
        public string id { get; set; }
        public string title { get; set; }
        public string ext { get; set; }
        public string group { get; set; }
        public string mode { get; set; }
        public OutputKind(string group, string id, string title, string ext, string mode)
        {
            this.id = id;
            this.title = title;
            this.ext = ext;
            this.group = group;
            this.mode = mode;
        }
    }
    static readonly OutputKind[] outputs =
        new[] { new OutputKind("常用", "pdf", "PDF 文档", "pdf", "native"),
                new OutputKind("常用", "html", "HTML 网页", "html", "native"),
                new OutputKind("常用", "bare", "HTML 无样式", "html", "native"),
                new OutputKind("常用", "png", "PNG 长图", "png", "native"),
                new OutputKind("常用", "jpeg", "JPEG 长图", "jpg", "native"),
                new OutputKind("常用", "plain", "纯文本", "txt", "native"),
                new OutputKind("常用", "source", "Markdown 副本", "md", "native"),
                new OutputKind("办公与出版", "docx", "Word 文档", "docx", "rich"),
                new OutputKind("办公与出版", "odt", "OpenDocument", "odt", "rich"),
                new OutputKind("办公与出版", "rtf", "富文本", "rtf", "rich"),
                new OutputKind("办公与出版", "pptx", "PowerPoint", "pptx", "rich"),
                new OutputKind("办公与出版", "epub3", "EPUB 电子书", "epub", "rich"),
                new OutputKind("办公与出版", "latex", "LaTeX 源文件", "tex", "text"),
                new OutputKind("办公与出版", "typst", "Typst 源文件", "typ", "text"),
                new OutputKind("大纲与标记", "opml", "OPML 大纲", "opml", "text"),
                new OutputKind("大纲与标记", "org", "Org Mode", "org", "text"),
                new OutputKind("大纲与标记", "rst", "reStructuredText", "rst", "text"),
                new OutputKind("大纲与标记", "textile", "Textile", "textile", "text"),
                new OutputKind("大纲与标记", "asciidoc", "AsciiDoc", "adoc", "text"),
                new OutputKind("大纲与标记", "gfm", "GitHub Markdown", "md", "text"),
                new OutputKind("Wiki 与数据", "mediawiki", "MediaWiki", "wiki", "text"),
                new OutputKind("Wiki 与数据", "dokuwiki", "DokuWiki", "txt", "text"),
                new OutputKind("Wiki 与数据", "jira", "Jira Wiki", "txt", "text"),
                new OutputKind("Wiki 与数据", "json", "Pandoc JSON", "json", "text"),
                new OutputKind("Wiki 与数据", "ipynb", "Jupyter Notebook", "ipynb", "rich") };
}
