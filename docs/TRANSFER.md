# 换电脑使用与继续开发

本文适用于另一台 Windows x64 电脑或本机另一个目录。应用目前依赖 Windows/WPF 和 Everything；其他系统可以阅读源码和文档，实际构建及桌面验收请使用 Windows。

## 直接使用

1. 从 [v0.1.0 预发布](https://github.com/edremy-Ohagi/edremy-pic-sorter/releases/tag/v0.1.0) 下载 `Edremy.PicSorter-win-x64.zip` 和同名 `.sha256` 文件。GitHub 的 Source code 压缩包是源码，不是可运行程序。
2. 可用 `Get-FileHash .\Edremy.PicSorter-win-x64.zip -Algorithm SHA256` 核对校验文件。解压**整个 ZIP** 到自己可写的目录，例如 `D:\Apps\PicSorter`，不要只复制 EXE。应用包含所需 .NET 运行时，无需安装开发 SDK。
3. 在新电脑准备并运行支持 IPC 的 Everything 普通版或便携版，等待图片所在本机磁盘索引完成。应用不自带 Everything；首版不自动寻找或启动它。
4. 启动 `Edremy.PicSorter.exe`，选择来源并配置目标目录。外部文件变化后按 F5。Windows 11、干净无运行时系统和完整 DPI 矩阵仍待实测，见 [验收记录](MANUAL-TESTS.md)。

如果需要保留旧设置，先关闭旧程序，再自行备份并复制 **EXE 旁的整个 `data/`** 到新程序旁。Git 和发布 ZIP 都不包含它。来源、目标、最近/收藏及操作记录中的路径不会自动适配新的盘符或目录，需要在新电脑核对。图片文件本身也不会随设置或程序迁移。

如果启动时提示存在未完成操作，先核对实际文件和原机器的记录，不要因盘符变化直接重试或丢弃记录。程序的单步撤销不是跨电脑的整理历史；无法访问的旧路径不能作为新电脑上的有效撤销依据。若希望新环境从空白设置开始，可直接使用未复制 `data/` 的新解压目录，原数据备份保留。

## 在新环境继续开发

准备 Windows x64、Git、PowerShell 7 和已登录的 Codex。Python 3.13 或更新版本仅用于合成 UI/容量 fixtures 和部分辅助校验，普通 C# 构建和测试无需 Python。PowerShell 脚本按新电脑已有执行策略运行；不要为了本项目修改系统全局环境或执行策略。

在 PowerShell 7 中，进入希望保存源码的父目录，执行：

```powershell
git clone https://github.com/edremy-Ohagi/edremy-pic-sorter.git
Set-Location edremy-pic-sorter
pwsh -NoProfile -File ./scripts/bootstrap.ps1
pwsh -NoProfile -File ./scripts/build.ps1
pwsh -NoProfile -File ./scripts/test.ps1
```

`bootstrap.ps1` 下载并校验 `global.json` 固定的官方 ZIP SDK；不要求安装 Visual Studio 或全局 .NET SDK。第一次还原依赖需要网络。SDK、NuGet 缓存、临时文件、编译和发布全部留在项目 `.artifacts/`。开发先预留约 2–3 GB，十万张测试文件等证据另计。更多命令见 [DEVELOPMENT](DEVELOPMENT.md)。

默认测试跳过真实跨盘和回收站两项；有相应条件时才运行 `pwsh -NoProfile -File ./scripts/test.ps1 -CrossVolume -Recycle`。所有测试必须只用本次新生成、带标记的隔离文件，不能操作电脑原有图片，不能清空回收站。

如果新电脑下载依赖困难，可在关闭程序和开发进程后，自行复制原目录的 `.artifacts/sdk/` 与 `.artifacts/nuget/` 到新仓库的对应位置。它们是可重建缓存，不含 Codex 登录；新电脑的 GitHub/Codex 登录需自行完成。不要复制构建目录代替重新构建，也无需搬运十万张测试 fixtures。

如果通过移动硬盘复制整个项目目录，必须包含隐藏的 `.git/`、`.scratch/`、`.agents/` 和根目录文档；复制后先运行 `git status`、`git remote -v`。推荐通过 Git 克隆获取开发文件，运行数据另行私下备份。`data/`、SDK、缓存和测试证据不会因 `git push` 自动上传。

## 交给 Codex

在 Codex 中把新克隆的仓库根目录作为工作目录打开，再新建对话。项目约束保存在根目录 `AGENTS.md`，不依赖旧对话的记忆或本机全局技能。可直接粘贴：

```text
继续开发 edremy's Pic Sorter。先读取 AGENTS.md、docs/HANDOFF.md、
CONTEXT.md、docs/PLAN.md、docs/DEVELOPMENT.md、docs/MANUAL-TESTS.md
以及 .scratch/pic-sorter/ 中的规格和相关 issue。先检查 Git 分支、未提交修改
和本机环境，再按文档准备项目内 SDK、构建并运行普通测试。
保留已经确认的完整目标区、崩溃恢复、会话和诊断；17/18 仍为延期项。
下一步先核对新电脑的使用情况和可执行的兼容验收，不要擅自扩展功能。
文件操作测试只能使用新生成、带标记的隔离文件，不能动本机已有图片，
不能清空回收站。每阶段同步 HANDOFF、CHANGELOG 和相关 issue，
明确区分已实现、已验证与待验证。
```

本机 computer use 授权和旧环境测试记录在文档中有日期；新电脑没有执行过的验收不能继承为“已通过”。如果新环境需要桌面接管，按当次用户授权和工具权限执行。

## 离开一台电脑前

关闭应用并保留 `data/` 的私下备份；提交并推送需要同步的源码/文档。检查 `git status`，再用 `git log -1` 和 `git ls-remote origin refs/heads/main` 核对远程提交。若使用开发分支，比较并推送对应分支。未推送的修改不会出现在另一台电脑。

迁移参考：OpenAI 的 [项目指令指南](https://developers.openai.com/codex/guides/agents-md) 和 [桌面入口](https://developers.openai.com/codex/app/)。本项目的需求、进度和操作约束以仓库中的 Markdown 为准。
