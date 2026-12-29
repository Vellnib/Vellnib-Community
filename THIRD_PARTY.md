# 第三方组件与许可

Vellnib Community 的原创源码适用 [MPL-2.0](LICENSE)。下列组件依各自许可使用。构建脚本会把运行时许可复制到程序的 `licenses` 目录，可通过「帮助 → 关于 Vellnib 与隐私 → 查看许可文件」访问。

| 组件 | 用途 | 许可文件 |
| --- | --- | --- |
| Vditor、CodeMirror、Lucide、DOMPurify | 编辑、源码视图、图标和 HTML 过滤 | 构建时从各组件的 LICENSE 复制 |
| Lute、Mermaid | Markdown 解析和图表 | [Lute](notices/Lute.txt)、[Mermaid](notices/Mermaid.txt) |
| KaTeX 及字体 | 数学公式 | [KaTeX](notices/KaTeX.txt)、[字体](notices/KaTeX-Fonts.txt) |
| highlight.js | 代码高亮 | 构建时从 Vditor 所带的组件复制 |
| Microsoft.Web.WebView2 | 嵌入式编辑界面 | 构建时从 SDK 复制 LICENSE.txt 和 NOTICE.txt |

构建工具包括 @resvg/resvg-js、NSIS 和 Windows SDK。Pandoc 与 WebView2 Runtime 由用户单独安装。构建依赖及版本见 [package-lock.json](package-lock.json)。重新分发二进制文件时请保留相关许可和声明，并按相应许可提供源代码。
