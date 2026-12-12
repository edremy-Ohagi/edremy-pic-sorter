# 02 — 选择源文件夹并通过 Everything 显示图片结果

**What to build:** 用户可以选择一个源文件夹，由 edremy's Pic Sorter 连接已运行的默认 Everything 实例，并取得该文件夹及其子文件夹中的图片结果。顶部同时提供受 edremy's Pic Sorter 安全边界约束的 Everything 高级搜索。

**Blocked by:** 01 — 启动纯便携 edremy's Pic Sorter

**Status:** ready-for-human

- [x] edremy's Pic Sorter 首先探测 Everything 1.4 或 1.5 默认实例的 IPC，并在已经可用时直接连接。
- [x] Everything Lite、多个实例和非默认实例不被支持；edremy's Pic Sorter 不下载、安装或捆绑 Everything，也不回退到自己的磁盘扫描。
- [x] 用户可以通过 Windows 文件夹选择器选择一个本机源文件夹，顶部显示当前源文件夹路径。
- [x] 当前结果递归包含源文件夹及其子文件夹中的受支持图片类型，不包含非图片文件。
- [x] 搜索框接受 Everything 高级查询语法，但最终查询始终被限制在当前源文件夹和受支持图片类型内。
- [x] 查询中、空结果、连接失败和源文件夹失效都有清楚且不混淆的界面状态。
- [ ] Everything 契约测试使用真实 IPC 验证连接、查询和失败行为（启动等待延期至 17）；完整会话测试可以使用可控的索引替身。

## Comments

2026-12-12：用户确认自动寻找/启动延期至 17，失败时提示启动 Everything 后重试。高级语法保留。

2026-12-12 实施交接：0.1.0 已有对应实现；本机自动测试与桌面实测见 [验收记录](../../../docs/MANUAL-TESTS.md)。已核验条目已勾选，空框保留为待验，不代表尚无代码。Windows 11、干净环境和硬件/权限场景需后续实机验收；未提交/推送源码或正式发布。
