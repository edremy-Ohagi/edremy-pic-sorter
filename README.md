# edremy's Pic Sorter

edremy's Pic Sorter 是一款供个人使用的 Windows 图片整理工具。它使用 Everything 的索引快速显示一个源文件夹及其子文件夹中的图片，并支持快速预览、多选、移动归类和移入回收站。

当前已发布 **[0.1.0 预发布试用版](https://github.com/edremy-Ohagi/edremy-pic-sorter/releases/tag/v0.1.0)**，提供便携 ZIP 和 SHA-256。本机 Windows 10 22H2 上的自动测试、跨盘/回收站及桌面主流程已通过；Windows 11、干净无运行时环境及完整 DPI 矩阵仍待验收，详见 [验收记录](docs/MANUAL-TESTS.md)。

## 开始使用

直接使用可从上述 Release 下载 `Edremy.PicSorter-win-x64.zip`，完整解压到可写目录后运行 `Edremy.PicSorter.exe`；不要下载 Source code 包代替可运行程序。

自行构建后的入口是 .artifacts/publish/Edremy.PicSorter-win-x64/Edremy.PicSorter.exe；ZIP 和校验文件位于 .artifacts/packages/。

先运行 Everything，再启动程序、选择一个本机源文件夹，点击“管理目标”配置分类目录。外部文件变化后按 F5 刷新；自身移动和回收立即更新列表。同名移动自动加序号，失败项保留；不会覆盖目标文件。

| 操作 | 快捷键或方式 |
| --- | --- |
| 连续挑选 / 范围 / 框选 | 单击切换，Shift+单击选范围，从空白处拖框 |
| 全选 / 清空选择 | Ctrl+A / Esc |
| 快速预览 / 关闭 | Space / Space 或 Esc |
| 预览上一张、下一张 | 左右方向键 |
| 默认软件打开当前单张 | 双击或 Enter |
| 分类到已绑定目标 | 数字 1–9；预览里只处理当前一张 |
| 移入回收站 | Delete；网格默认二次确认 |
| 撤销最近一次移动 | Ctrl+Z；回收站删除不由程序撤销 |

预览支持 GIF 动画、滚轮缩放和拖动平移。超过预览资源预算的图片会提示改用默认软件；HEIC/HEIF 等解码能力取决于系统已安装的组件。回收站不可用时报告失败，不切换成直接删除。

## 开发与接手

完整确认方案在 [PLAN.md](docs/PLAN.md)，产品变化在 [CHANGELOG.md](CHANGELOG.md)，当前进度、Git/发布状态和下一步在 [HANDOFF.md](docs/HANDOFF.md)，本地 SDK、构建、测试、打包及清理命令在 [DEVELOPMENT.md](docs/DEVELOPMENT.md)。换电脑使用、迁移设置和让 Codex 接手见 [TRANSFER.md](docs/TRANSFER.md)。所有开发依赖和产物集中在忽略提交的 .artifacts/ 下。

Everything 自动寻找/启动和外部变化自动刷新分别记录于本地任务 17、18，首版保留手动启动 Everything 和 F5。

## 发布方式

首个正式版本采用 `win-x64` 自包含发布，并同时提供便携文件夹和对应的 ZIP 压缩包：

- edremy's Pic Sorter 随包携带所需的 .NET 10 运行时，目标机器无需预装 .NET Desktop Runtime。
- 解压后即可运行，不要求执行安装程序。
- edremy's Pic Sorter 是纯便携应用：设置、日志和其他由 edremy's Pic Sorter 持久保存的数据都位于程序目录内的 `data/` 子目录，不写入注册表或用户的 `%AppData%` 目录。
- 程序目录必须可写；edremy's Pic Sorter 不会在目录不可写时悄悄把数据改存到系统中的其他位置。
- 首版不发布单文件 EXE，避免单文件捆绑带来的额外体积和启动成本。
- edremy's Pic Sorter 不捆绑或安装 Everything；用户仍需提供 Everything 1.4 或 1.5 的普通版或便携版，Lite 版因缺少 IPC 而不受支持。

后续可以增加框架依赖发布版本，以减小 edremy's Pic Sorter 自身的下载和磁盘体积。该版本将要求目标机器预先安装兼容的 .NET 10 Desktop Runtime，并作为自包含便携版之外的可选产物，而不是直接替代它。

## 更新方式

首版不自动更新，也不在后台联网检查版本。新版本以新的便携 ZIP 发布：关闭 edremy's Pic Sorter 后，将新版程序文件覆盖到现有程序目录即可。

发布包不会包含或覆盖现有的 `data/` 内容，因此用户设置、目标文件夹、操作记录和日志会继续保留。若新版本需要升级设置格式，edremy's Pic Sorter 会先在 `data/` 内创建备份，再执行迁移。后续可以增加由用户主动触发的“检查更新”，但默认仍不联网。
