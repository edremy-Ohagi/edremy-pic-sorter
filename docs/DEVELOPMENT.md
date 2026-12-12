# 开发指南

完整确认方案见 [PLAN.md](PLAN.md)。Windows x64、C#/.NET 10/WPF。SDK 解压到 `.artifacts/sdk/dotnet/`，入口脚本显式调用，不依赖全局 SDK。缓存、临时目录、编译、发布、ZIP、隔离测试都在 `.artifacts/`。

## 测试硬约束

- 文件操作测试只能用新生成的合成图片/文件及带标记的随机隔离目录。禁止操作用户已有图片、桌面、下载目录或 Everything 返回的个人文件。
- 操作和清理前校验绝对路径、目录边界、标记，拒绝重解析点。不得清空回收站。
- 用户已于 2026-12-12 授权 computer use；已执行与未执行的项目见 [MANUAL-TESTS.md](MANUAL-TESTS.md)。
- 构建成功不代表真实 UI、跨盘或系统兼容性通过。跨盘测试仅在另一个固定盘新建 .PicSorterSyntheticTests/synthetic-随机ID；测试会验证标记和边界后清理自己创建的目录。

## 命令

在项目根目录用 PowerShell 7 执行。环境变量由脚本仅为本进程及子进程设置，不改变系统全局配置。

| 命令 | 用途 |
| --- | --- |
| ./scripts/bootstrap.ps1 | 安装 global.json 固定的 SDK，校验官方 SHA-512 |
| ./scripts/build.ps1 | 构建应用及测试项目 |
| ./scripts/run.ps1 [-SourceFolder 本机路径] | 运行开发构建，可传入来源 |
| ./scripts/test.ps1 | 普通隔离自动测试；不主动操作真实回收站 |
| ./scripts/test.ps1 -CrossVolume -Recycle | 显式运行真实跨盘、真实回收站测试，仅操作自生成文件 |
| ./scripts/publish.ps1 | 自包含 win-x64 发布、排除 data 后打 ZIP，并生成 SHA-256 文件 |
| ./scripts/verify_tooling.ps1 | 在隔离工具副本中验证清理和数据保护 |
| python ./scripts/create_fixtures.py --published | 生成合成图片、目标及独立便携验收副本 |
| python ./scripts/create_fixtures.py --published --short --recovery | 生成短路径的中断记录；--uncertain 可另建不确定状态 |
| python ./scripts/create_performance_fixtures.py | 生成独立的十万张小 PNG（耗时且会增加目录项） |
| ./scripts/measure_idle.ps1 -ProcessId PID | 采样五秒空闲 CPU；采样前退出动画、查询和 UIA 连接 |

SDK、下载包在 .artifacts/sdk/，NuGet 在 .artifacts/nuget/，编译/临时文件在 .artifacts/build/，便携程序在 .artifacts/publish/，ZIP 在 .artifacts/packages/，测试证据在 .artifacts/tests/。测试不需要 Pillow 等第三方 Python 库。

## 数据与清理

持久数据在 EXE 旁 `data/`。普通清理不删 SDK、缓存和任何 `data/`；清缓存/SDK 独立选择，含用户数据的发布目录不可整目录删除。

- ./scripts/clean.ps1 -WhatIf：先查看将清理的内容。
- ./scripts/clean.ps1：清 build/publish/packages，但跳过所有 data/。
- 增加 -Dependencies、-Sdk、-Downloads 可分别清依赖、SDK、原始下载包。
- 默认不清 tests；桌面/容量 fixtures 作为验收证据保留。不可对整个 .artifacts 直接递归删除而遗漏其中的便携 data/。
- 重新 publish 保留输出目录已有 data，ZIP 始终排除它。SDK、缓存可重建，程序设置和操作记录应单独备份。

## 已知验收陷阱

- Everything 1.4 的硬链接索引不适合容量基准；十万条 fixture 使用独立生成的 PNG，不使用硬链接结果冒充基准。
- Windows“运行”框会截断过长命令。单实例参数验收使用 create_fixtures.py --short，并在启动前读取输入框确认参数完整。
- 保持 sky/UIA 连接会导致被测 WPF 进程 CPU 偏高。退出动画和操作、断开 node_repl 会话后，两次五秒采样为 0% 单核；不要把自动化连接开销当作应用空闲占用。
- 恢复重试使用同一批次并原子检查点，保留先前完成项。若系统暂时阻止替换记录，当前批次不开始新文件操作，证据保留，可重新核对再主动重试。
- 普通测试默认不操作真实回收站；-CrossVolume/-Recycle 的选择只在本次脚本执行生效并恢复原环境变量。

## 交接

每阶段更新 HANDOFF 和当前 issue。需求在 spec/issues，决定在 ADR，陷阱及复现命令在本文件。明确验证状态，记录关键失败及下一步，不写凭据。

换电脑、迁移便携 data 和 Codex 新对话的完整步骤见 [TRANSFER](TRANSFER.md)。发布说明保存在 `docs/releases/`，发布后在 CHANGELOG 归档版本并更新 HANDOFF 的真实远程状态。
