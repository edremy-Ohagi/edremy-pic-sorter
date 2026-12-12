# 开发交接

更新时间：2026-12-13。接手阅读顺序：AGENTS → 本文件 → CONTEXT → PLAN → 当前 issue。产品变化见根目录 [CHANGELOG.md](../CHANGELOG.md)，换电脑和 Codex 接手见 [TRANSFER](TRANSFER.md)。桌面主流程和性能于 2026-12-12 实测；2026-12-13 重跑自动测试、核验全新克隆与最终 ZIP 启动，并完成 GitHub 预发布。

## 当前交付

完整确认方案已保存于 [PLAN.md](PLAN.md)，首版代码、项目内环境和构建/测试/发布脚本已实现，版本 0.1.0 已作为 [GitHub 预发布试用版](https://github.com/edremy-Ohagi/edremy-pic-sorter/releases/tag/v0.1.0) 交付。使用入口和快捷键见 README，复现命令在 [DEVELOPMENT.md](DEVELOPMENT.md)，真实通过与待验情况在 [MANUAL-TESTS.md](MANUAL-TESTS.md)。

- 技术栈：C#/.NET 10/WPF；SDK 10.0.405 下载后通过官方 SHA-512 校验，位于 .artifacts/sdk/dotnet/。缓存、编译、发布、测试证据均集中于 .artifacts/，不改变全局环境配置。
- 已实现：Everything 受限高级查询、递归/内部目标排除、十万条可见区域绘制网格、有界 Windows 缩略图缓存、多选与独立当前图片、GIF/单张预览、完整目标管理及数字绑定、移动/撤销/回收站、进行中记录与恢复、来源会话、单实例、便携设置/日志/诊断。
- 便携入口：.artifacts/publish/Edremy.PicSorter-win-x64/Edremy.PicSorter.exe；ZIP：.artifacts/packages/Edremy.PicSorter-win-x64.zip。包含运行时、Everything SDK DLL 和第三方许可；不包含 Everything 程序、HEIF 组件、默认 data 或用户数据。
- 最新完整自动测试：2026-12-13 重跑 30/30，通过命令 scripts/test.ps1 -CrossVolume -Recycle；包含实际 C→D 往返及真实回收站文件内容核验。测试能力开关执行后恢复，普通测试不主动启用这两项。
- Windows 10 22H2 开发机桌面验收：查询、选择/拖框、默认单张打开、GIF/缩放/平移、单张移动/回收、冲突与撤销、12 个以上目标编辑/排序/布局、重启偏好、来源转交、F5、恢复核对/重试/不确定禁用。
- 独立生成的十万 PNG 查询 0.78 秒，F5 0.71 秒，全选连状态采集约 302 ms。短时浏览私有内存约 233–270 MiB、工作集约 286–324 MiB。详见验收记录，不以这些结果推断所有图片格式和长期压力都已通过。
- 清理脚本已在隔离副本验证 WhatIf、默认清理、显式缓存/SDK 清理、保护 data、拒绝目录联接。普通清理保留 SDK、依赖缓存和 tests 证据。

## 已解决的问题与接手注意

- 选中勾号必须绘制在缩略图之后；当前便携包已通过可见截图确认。
- 取消离屏请求、共享缩略图结果、串行大图读取解码、批量恢复一次更新列表已实现并有相关回归测试。超出预览预算时允许默认软件打开。
- 恢复重试保留同一批次的所有先前完成项，原子检查点消除截断末行污染后续重试；连续取消/重启和截断日志已有自动回归测试。系统阻止检查点替换时不继续新操作，原记录保留，可主动再试。
- 旧测试副本约 33–55% 单核空闲占用已定位到 sky/UIA 连接。仅断开连接、应用保持可见，两次五秒采样为 0%。独立网格空闲布局测试也通过；不要为工具开销重写网格。
- Windows“运行”框截断了早先超长来源转交命令。--short fixture 加完整输入核对后，同一窗口成功切换来源，无第二主窗口。
- Everything 1.4 的硬链接 fixture 不适合作容量基准，弃用其结果；有效目录为 .artifacts/tests/performance-fab679eabbb44408a05c4c4eb5fcae5e/。
- 恢复 UI 证据：ui-4bd110438d4e4dc3984a9f32d429b8f0 为主动重试；ui-5a12918f 为不确定状态、短路径 IPC、F5、勾号回归。均在 .artifacts/tests/ 内且有 .pic-sorter-test 标记。

## 待验与延期

实现与验收分开记录。本地 issues 01–16 已补充实施状态；未验证条目继续保留空框。下一步是本人试用与兼容环境验收，不能重新按旧提案砍掉目标区、恢复、会话或诊断。

- Windows 11、干净 Windows 10/11 无运行时环境、多档 DPI、真实移动盘断开/不支持回收的硬件场景、权限限制环境、网络观察和较长时间真实大图压力尚未完成。
- Everything 1.5 及不可用/Lite 的现场验收仍需环境。当前真实 IPC 结果仅代表本机正在运行的实例。
- Everything 自动寻找/启动为任务 17；外部变化自动刷新为任务 18。当前使用手动启动 Everything 与 F5，自身操作即时更新列表。
- 0.1.0 已公开预发布；完整兼容矩阵仍未通过，不能据此改称稳定版。

## Git、发布与新对话接手

2026-12-13 已按用户要求完成 Git 提交/推送和预发布。远程为 `edremy-Ohagi/edremy-pic-sorter`，分支 `main`；实现与发布构建提交为 `e3fbff807d46d942ebfbabc67fa1a34c9e4dea3f`，已推送标签 `v0.1.0`。主分支后续文档提交补充发布结果，不移动发布标签；新环境用 `git log -1` 获取当前主分支提交。

- 源码、脚本、文档、本地规格/issues 和原有仓库技能均已纳入 Git；旧 `.scratch/erp-image-routing/` 已迁至 `.scratch/pic-sorter/`，历史仍可在 Git 中查询。
- [Release](https://github.com/edremy-Ohagi/edremy-pic-sorter/releases/tag/v0.1.0) 为已发布、非草稿的预发布试用版。资产为 ZIP（63,411,782 字节）和 `.sha256`；公开匿名下载及 SHA-256 均已核验。ZIP 校验值：`96586f53491150aa497985e89bb8344c84d0b89726703f7f4479b4c2783f3be8`。
- 全新 GitHub 克隆已验证：在 `.artifacts/tests/transfer-d2f71449/checkout` 复用 SDK ZIP，bootstrap 重新核对官方 SHA-512 并解压到该克隆自己的 `.artifacts/`；依赖独立还原、构建零警告/零错误，普通测试 28 通过、2 默认跳过。它仍在原 Windows 10 开发机，不能算新系统兼容验收。
- 同一隔离目录的 `application/` 从最终 ZIP 全新解压，computer use 确认无来源空白启动、默认排序和删除确认；已正常退出并断开自动化，未使用个人文件。
- 新电脑只需克隆 Git 并按 TRANSFER/DEVELOPMENT 准备本地环境。`.artifacts/`、所有便携 `data/`、个人图片和 Codex/GitHub 凭据均不随 Git 同步；运行数据需用户另行私下迁移，旧绝对路径需核对。
- 当前相关任务为 [16 — 发布自包含便携文件夹和 ZIP](../.scratch/pic-sorter/issues/16-publish-self-contained-portable-zip.md)；兼容性待验见任务 15 和 MANUAL-TESTS；延期任务为 17/18。
- 下一步先在新环境试用并补兼容验收；不要重做已实现功能或重新精简确认范围。完成每阶段后更新交接、CHANGELOG 和相关 issue，提交/推送需要带到其他环境的内容。

## 安全与远程

用户最初要求延后 computer use，随后于 2026-12-12 明确授权；后续可继续桌面验收。所有文件操作测试只能用新生成、带标记的隔离文件，禁止用户原有图片，禁止清空回收站。清理必须校验绝对边界、拒绝重解析点并保留所有 data/。

GitHub 已更名为 edremy-Ohagi/edremy-pic-sorter，origin 已同步；本地目录仍为 Picture-Sorter。SDK、缓存和发布产物不提交到仓库。
