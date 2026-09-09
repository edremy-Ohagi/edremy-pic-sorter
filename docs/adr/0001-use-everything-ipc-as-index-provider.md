# 使用 Everything IPC 作为唯一索引来源

Sanso-Chan 通过官方 SDK 的 IPC 接口连接 Everything 1.4 或 1.5 的默认实例，不维护自己的文件索引，也不提供慢速扫描后备方案，以外部依赖换取即时查询和轻量实现。Sanso-Chan 可以查找并启动已安装或由用户指定的普通版、便携版 Everything，但不支持缺少 IPC 的 Lite 版，也不负责下载或安装 Everything。
