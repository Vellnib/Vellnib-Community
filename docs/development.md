# Vellnib Community 开发与测试

[返回项目介绍](../README.md) · [用户指南](../src/ui/help/guide.md)

## 构建

在 Windows x64 上使用 Node.js 22、Windows PowerShell 5.1、.NET Framework 4.8 和 WebView2 Evergreen。首次构建需要联网下载 WebView2 SDK 1.0.3405.78。扩展格式与完整测试需要 Pandoc 3 或更高版本，本项目使用 3.8.3 验证。

在仓库根目录运行以下命令。日常调试建议使用独立调试进程，它把测试资料写到自己的构建目录。

```powershell
npm.cmd ci --ignore-scripts
npm.cmd run check
npm.cmd run build:pilot
& .\bin\checks\pilot\VellnibPilot.exe
```

默认输出目录是 `bin`。设置环境变量 `VELLNIB_OUT` 可指定独立目录。下表中的路径都相对于该输出目录。请为新版本使用干净输出目录，避免混入上次构建的文件。

| 命令 | 用途 | 输出 |
| --- | --- | --- |
| `npm run build` | 社区版主程序 | `checks/app/VellnibCommunity.exe` |
| `npm run build:pilot` | 独立配置的交互测试版 | `checks/pilot/VellnibPilot.exe` |
| `npm run build:portable` | 便携启动程序 | `Vellnib-Community-1.2.0-Portable-x64.exe` |
| `npm run package:windows` | 编译并制作 NSIS 安装程序 | `Vellnib-Community-1.2.0-Setup-x64.exe` |
| `npm run package:store` | 编译并制作商店测试包 | `Vellnib-Community-1.2.0-x64-unsigned.msix` |

安装程序使用 `MAKENSIS` 指向 NSIS Unicode 的 `makensis.exe`，商店打包使用 `MAKEAPPX` 指向 Windows SDK x64 的 `makeappx.exe`。已验证的工具版本为 electron-builder NSIS 3.0.4.1 和 Microsoft.Windows.SDK.BuildTools 10.0.26100.9457。两个打包命令都在仓库根目录运行。

## 从哪里改起

| 需求 | 页面或脚本 | 桌面端 |
| --- | --- | --- |
| 起始页、模板、最近文档 | [home](../src/ui/home)、[navigation](../src/ui/navigation) | [documents](../src/desktop/documents) |
| 排版、源码、查找和表格 | [editor](../src/ui/editor) | [文档命令](../src/desktop/web/DocumentCommands.cs) |
| 菜单、多标签、窗口切换 | [shell](../src/ui/shell)、[window](../src/ui/window) | [windows](../src/desktop/windows) |
| 目录与全文检索 | [navigation](../src/ui/navigation) | [workspace](../src/desktop/workspace) |
| 插图、图片库 | [图片设置](../src/ui/settings/images.html)、[插图](../src/ui/editor/images.js) | [images](../src/desktop/images) |
| 草稿、历史、数据迁移 | [history](../src/ui/history)、[存储设置](../src/ui/settings/storage.js) | [storage](../src/desktop/storage) |
| 导入、导出和 Pandoc | [export](../src/ui/export) | [exports](../src/desktop/exports) |

### 页面与资源

[入口模板](../src/ui/index.html)通过 HTML 注释引入子页面。[设置对话框](../src/ui/settings/dialog.html)分别引入编辑器、文件与保存、图片、存储、外观和快捷键页面。模板通过 `include` 组合。

[界面构建器](../build/ui.cjs)按[资源清单](../build/ui-files.json)的顺序合并每组 JS、CSS，保留既有 WebView2 资源地址。脚本共用同一页面的全局作用域。新增页面时，先把 HTML 加入对应模板，再把脚本和样式加入清单，运行 `npm run check` 检查遗漏、重复标识和语法。只修改源码目录中的文件，构建会重写输出目录。

### 窗口与文档

每个窗口有一个 WebView2，各标签使用独立的文档框架。切到尚未就绪的标签时，窗口保留原页面直到目标页完成绘制。关闭多个标签前，先逐一读取正文并询问是否保存。取消操作会中断关闭。

[EditorTab](../src/desktop/app/EditorTab.cs) 和 [WorkspaceWindow](../src/desktop/windows/WorkspaceWindow.cs) 使用 C# 部分类，按功能拆分。页面消息从 [MessageRouter](../src/desktop/web/MessageRouter.cs) 进入。窗口命令、文档命令、剪贴板和格式转换各有处理方法。绘制确认与草稿通知可在普通命令等待期间处理。桌面端新增的 C# 文件会由[编译脚本](../build/compiler.cjs)收集。

文本读写保留 UTF-8 BOM 和换行约定。图片库路径来自文件夹选择器。跨目录另存时，只复制应用管理的相对路径图片。草稿与历史使用当前 Windows 账户加密，历史最多每篇 20 版、合计约 96 MB。迁移在下次启动、创建 WebView2 前执行。位置记录留在原应用数据目录。社区版的数据目录使用 VellnibCommunity 前缀。

## 回归测试

`npm test` 先检查项目结构，再串行运行五组隔离测试。桌面测试需要可交互的 Windows 会话。测试进程使用独立的 WebView2 配置，结果保存在输出目录下的 `checks` 中。

| 单独运行 | 核心场景 | 报告 |
| --- | --- | --- |
| `npm run check` | 页面引用、脚本语法、社区版功能边界、文档链接 | 控制台 |
| `npm run test:smoke` | 异常重启恢复、保存、历史、25 种导出样例 | `result.txt` |
| `npm run test:tabs` | 多文件、关闭与恢复、表格控件、流程图 | `tabs-result.txt` |
| `npm run test:details` | 指南、图库、另存、搜索、窄窗口和设置 | `details-result.txt` |
| `npm run test:storage` | 五次启动、迁移校验、清理缓存与失败回退 | `storage-result.txt` |
| `npm run test:motion` | 切换标签与关闭时检查空白帧和可交互页面数 | `motion-result.txt`、`frames.csv` |

存储和图库测试模拟文件夹选择结果。帧测试使用 Windows.Graphics.Capture 和 D3D11，只采集测试窗口。可用 `VELLNIB_FRAME_WIDTH` 调整采样窗口宽度，范围为 840 至 2800。测试程序和本机配置不参与分发。

## 社区版的安装与数据

Windows 安装包将主程序直接放在安装目录，使用单独的程序名、注册标识和快捷方式。安装程序只把 Vellnib Community 添加为可选的 Markdown 打开方式。卸载时保留应用数据。建议在独立测试用户下验证安装及卸载流程。

社区版不请求版本清单，也不下载或执行软件补丁。仓库中的源码按 [MPL-2.0](../LICENSE) 发布。若对外分发编译产物，请向接收者说明如何取得对应源代码并一同提供第三方许可。

## 同步到 Gitee

GitHub 是社区版的发布源。工作流 `Sync Community to Gitee` 在更新 `main`、推送版本标签、发布或编辑正式版时执行，每六小时补查一次。同步限于公开社区仓库、`main`、`v主版本.次版本.修订号` 标签和对应的 Windows x64 安装包。其他分支、预发布版和草稿不会随此流程发布。

1. 在社区仓库的 GitHub Actions 配置中，将 Gitee 仓库所有者设为变量 `GITEE_OWNER`，将有仓库写权限的专用令牌设为密钥 `GITEE_TOKEN`。不要将令牌放在变量、脚本或远端地址里。缺少令牌时只读检查。
2. 在 GitHub 创建正式发行版，附上 `Vellnib-Community-版本号-Setup-x64.exe`。流程从公开发行页下载并核对 GitHub 提供的 SHA-256，再发布到 Gitee 同名标签。发布后会重新下载 Gitee 附件核验。如果只同步了标签，可以等下次补查或手动运行。
3. 进入 Actions 中的该工作流，选择 Run workflow 可以重试。勾选 `verify_only` 仅比较分支、标签和附件。分支分叉、标签指向不同或同名文件校验失败时，请人工核查。流程不强推、不删除远端版本、不覆盖已有附件。

离线测试使用 `python -IB .github/scripts/test_mirror.py`。此流程只负责仓库与发行版，不改变客户端的更新方式。
