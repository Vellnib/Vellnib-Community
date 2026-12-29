# Vellnib Community

**Windows 桌面 Markdown 编辑器** · 1.2.0 正式版 · 社区版 · x64

**Windows x64 安装包（2.82 MiB）**

[**Gitee 国内下载**](https://gitee.com/wang_junliang/Vellnib-Community/releases/download/v1.2.0/Vellnib-Community-1.2.0-Setup-x64.exe) · [**GitHub 下载**](https://github.com/Vellnib/Vellnib-Community/releases/download/v1.2.0/Vellnib-Community-1.2.0-Setup-x64.exe) · [版本说明与 SHA-256 校验值](https://github.com/Vellnib/Vellnib-Community/releases/tag/v1.2.0)

Vellnib 直接打开电脑里的 `.md` 和 `.txt` 文件。你可以像写普通文档一样编辑正文，也可以随时切到 Markdown 源码。多份笔记在同一个窗口里分标签打开，每个标签保留自己的阅读位置和编辑模式。

![Vellnib 排版视图，左侧是章节大纲，右侧是骑行计划的路线图和表格](docs/screenshots/editor.png)

## 第一次使用

双击安装包，按向导完成安装。程序会为当前用户创建快捷方式，保留已有的 `.md` 默认打开方式。运行需要 .NET Framework 4.8 和 Microsoft Edge WebView2，如缺少组件，请按安装提示从微软官网下载。

安装包尚未进行代码签名，Windows 可能显示“未知发布者”。请核对上方版本说明中的文件名和 SHA-256 校验值。

<details>
<summary>从源码构建（可选）</summary>

在 Windows x64 上准备 Node.js 22、.NET Framework 4.8 和 WebView2，进入项目根目录后运行以下命令。首次构建需要联网获取依赖。

```powershell
npm.cmd ci --ignore-scripts
npm.cmd run check
npm.cmd run build
& .\bin\checks\app\VellnibCommunity.exe
```

如需生成安装包或运行测试，请参阅[构建说明](docs/development.md#构建)。

</details>

1. **新建或打开。** 在起始页选择「空白文档」，或从日常随笔、会议纪要、任务清单开始。已有笔记可按 `Ctrl+O` 多选，或直接把文件拖进窗口。
2. **给正文分段。** 选中一行，按 `Ctrl+1` 设为一级标题，按 `Ctrl+2` 设为二级标题。左侧切到「大纲」，点击标题就能跳到相应段落。
3. **保存到本地。** 按 `Ctrl+S` 选择文件名和目录。默认手动保存，若想自动写回已命名的文档，可在「设置 → 文件与保存」开启自动保存。

<details>
<summary>查看起始页和三个内置模板</summary>

![起始页提供空白文档、打开文件、三种模板和入门指南](docs/screenshots/home.png)

</details>

## 从排版切到源码

点击右上角的「排版」或「源码」，也可以按 `Ctrl+/` 来回切换。两种视图编辑同一份文档。排版模式适合直接编辑表格、列表和图片。要保留原有空行或表格对齐方式，建议在源码模式编辑并保存。

以开头的骑行计划为例，选择「格式 → Mermaid 流程图」，切到源码修改方括号内的站点名，再切回排版就能看到更新后的路线。下图是同一份笔记的深色主题源码视图。

![深色主题下的源码视图，展示同一路线图的 Mermaid 代码、表格和任务清单](docs/screenshots/source.png)

## 在多份文档间切换

| 想做什么 | 操作 |
| --- | --- |
| 管理整个笔记目录 | 在左侧「文件」点击「打开文件夹」，按 `Ctrl+Shift+3` 查看文件树 |
| 按文件名找笔记 | 按 `Ctrl+P` 打开「快速打开」 |
| 在文件夹中查找正文 | 按 `Ctrl+Shift+F` 搜索已保存的文件 |
| 在当前文档查找或替换 | 按 `Ctrl+F` 查找，按 `Ctrl+H` 替换 |
| 切换标签 | 点击标签，或按 `Ctrl+Tab` 前进、`Ctrl+Shift+Tab` 后退 |
| 重新打开刚关闭的文件 | 按 `Ctrl+Shift+T` |
| 暂时隐藏侧栏 | 按 `Ctrl+Shift+L`，再按一次恢复 |

## 图片、草稿和历史

点击右上角的设置图标，或按 `Ctrl+,` 打开设置。

- **图片。** 默认把插图放在文档旁的 `assets` 文件夹。想把每篇笔记单独打包，可在「图片」选择「每篇文档单独存放」。例如 `骑行日志.md` 的新图片会写入 `骑行日志.assets`。复制笔记时请带上这个文件夹。
- **存储。** 可分别更改应用数据、草稿与历史、编辑器缓存的位置。点击「应用」后，退出全部窗口再打开，程序会校验副本并保留旧目录。清理网页磁盘缓存会保留草稿、历史和编辑偏好。
- **找回修改。** 按 `Ctrl+Shift+H` 打开「历史与恢复」，选中一个版本，点击「恢复为新文档」。在新标签中核对内容后再另存。草稿用于意外中断后的恢复，平时仍要保存原文件。

## 导出和分享

点击右上角「导出」或按 `Ctrl+Shift+E`，选中格式，再点击右下角的导出按钮选择保存位置。

![导出文档窗口，常用分类下可选择 PDF、HTML、长图、纯文本和 Markdown 副本](docs/screenshots/export.png)

**内置 7 种导出选项。** 打印或保留版式可选 PDF，在浏览器阅读可选 HTML，分享长图可选 PNG 或 JPEG。还可导出无样式 HTML、纯文本或 Markdown 副本。

**另有 18 种选项需要 Pandoc 3 或更高版本。** 导出 Word、PowerPoint 或 EPUB 时，如果提示缺少组件，点击「官方下载」。安装后回到导出窗口点击「重新检测」。使用免安装版时，点击「选择程序」指定 `pandoc.exe`。

## 许可与分发

社区版使用独立的用户数据目录，可直接打开普通 Markdown 文档。程序不含内置更新服务，请从 [Gitee 发行版](https://gitee.com/wang_junliang/Vellnib-Community/releases) 或 [GitHub Releases](https://github.com/Vellnib/Vellnib-Community/releases) 手动下载新版本。

项目原创源码采用 [Mozilla Public License 2.0](LICENSE)。第三方组件和字体沿用各自许可，详见[第三方声明](THIRD_PARTY.md)。

---

按 `F1` 可在独立标签中打开[使用指南](src/ui/help/guide.md)。也可以查看 [Markdown 语法示例](src/ui/help/examples.md)或[开发与测试说明](docs/development.md)。
