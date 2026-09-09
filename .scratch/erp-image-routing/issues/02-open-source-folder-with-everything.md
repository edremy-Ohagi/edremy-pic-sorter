# 02 — 选择源文件夹并通过 Everything 显示图片结果

**What to build:** 用户可以选择一个源文件夹，由 Sanso-Chan 连接或启动 Everything，并取得该文件夹及其子文件夹中的图片结果。顶部同时提供受 Sanso-Chan 安全边界约束的 Everything 高级搜索。

**Blocked by:** 01 — 启动纯便携 Sanso-Chan

**Status:** ready-for-agent

- [ ] Sanso-Chan 首先探测 Everything 1.4 或 1.5 默认实例的 IPC，并在已经可用时直接连接。
- [ ] IPC 不可用时，Sanso-Chan 依次尝试用户保存的位置、已安装位置和标准位置，并在找到后以后台方式启动 Everything、等待 IPC 就绪。
- [ ] 自动查找或启动失败时，用户可以重新选择 Everything 可执行文件，并看到足以修正问题的错误信息。
- [ ] Everything Lite、多个实例和非默认实例不被支持；Sanso-Chan 不下载、安装或捆绑 Everything，也不回退到自己的磁盘扫描。
- [ ] 用户可以通过 Windows 文件夹选择器选择一个本机源文件夹，顶部显示当前源文件夹路径。
- [ ] 当前结果递归包含源文件夹及其子文件夹中的受支持图片类型，不包含非图片文件。
- [ ] 搜索框接受 Everything 高级查询语法，但最终查询始终被限制在当前源文件夹和受支持图片类型内。
- [ ] 查询中、空结果、连接失败和源文件夹失效都有清楚且不混淆的界面状态。
- [ ] Everything 契约测试使用真实 IPC 验证连接、查询、启动等待和失败行为；完整会话测试可以使用可控的索引替身。
