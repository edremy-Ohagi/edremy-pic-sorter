# edremy's Pic Sorter 图片路由规格

Status: ready-for-agent

## Problem Statement

用户有大量图片分散在一个文件夹及其多层子文件夹中，希望像使用 Everything 一样，在打开文件夹后几乎立即看到所有图片，并连续完成浏览、挑选和归类。现有图片查看器通常偏向逐张查看，文件管理器的递归缩略图、多选和固定分类目标又不够顺手；功能更完整的媒体管理软件往往附带视频解码、OCR、编辑或插件体系，体积和复杂度超出了这个需求。

用户需要的是一个轻量、纯便携、只专注“路由图片”的 Windows 工具：快速取得 Everything 已有的索引结果，在一个虚拟化缩略图网格中持续多选，把图片送到多个常用目标文件夹或一次性的临时目标，并以安全、可恢复的方式移动或移入回收站。同时，快速预览必须与批量选择相互独立，尤其不能因为双击一张图片而打开或解码所有选中的图片。

项目正式名称为 edremy's Pic Sorter，产品核心用途是“路由图片”。

## Solution

edremy's Pic Sorter 是一款供个人使用的 Windows 图片整理工具。用户选择一个源文件夹后，edremy's Pic Sorter 通过 Everything IPC 查询该文件夹及全部子文件夹中的图片，并在可调大小的虚拟化缩略图网格中显示当前列表。用户可以用普通单击持续切换选择、范围选择、拖框和全选等方式组成一批选中的图片，同时始终保留一张独立的当前图片用于预览或默认软件打开。

用户可以保存多个全局共用的目标文件夹，为其中最多九个目标绑定数字快捷键，并把目标按钮区域放在窗口底部或右侧。选中的图片可以批量移动到任一保存目标，也可以通过“移到其他文件夹……”临时选择一个不保存的目标。快速预览中则只处理当前图片，方便逐张查看 GIF、缩放、平移和快速分类。

edremy's Pic Sorter 只依赖 Everything 提供索引，不维护第二套文件索引。首版只连接已运行的默认 Everything 实例；自动寻找和启动延期到任务 17。文件移动、同名冲突、回收站删除、部分失败、关闭期间的进行中操作以及异常退出后的核对都采用不覆盖用户文件、不降级为永久删除的安全策略。

首个正式版本使用 .NET 10 与 WPF，支持 Windows 10 Pro 22H2 x64 和 Windows 11 x64，以自包含的便携文件夹及 ZIP 发布。edremy's Pic Sorter 不安装自身、不写注册表或用户的应用数据目录、不自动联网更新，也不捆绑 Everything 或额外的 HEIC/HEIF 解码组件。

## User Stories

1. As an edremy's Pic Sorter 用户, I want 解压便携 ZIP 后直接启动 edremy's Pic Sorter, so that 我无需安装程序或预装 .NET Desktop Runtime。
2. As an edremy's Pic Sorter 用户, I want 把 edremy's Pic Sorter 和它的数据整体放在自己选择的可写目录中, so that 我可以直接复制、备份或迁移应用。
3. As an edremy's Pic Sorter 用户, I want 选择一个源文件夹, so that 我可以整理其中及其所有子文件夹里的图片。
4. As an edremy's Pic Sorter 用户, I want 把文件夹拖入 edremy's Pic Sorter 来切换源文件夹, so that 我可以快速开始新的整理任务。
5. As an edremy's Pic Sorter 用户, I want 从最近使用和收藏列表重新打开源文件夹, so that 我可以减少重复选择。
6. As an edremy's Pic Sorter 用户, I want 重启后恢复上次源文件夹, so that 我可以继续上次的工作位置。
7. As an edremy's Pic Sorter 用户, I want 第二次启动 edremy's Pic Sorter 时唤醒现有窗口, so that 两个实例不会同时操作文件。
8. As an edremy's Pic Sorter 用户, I want 携带路径的第二次启动请求切换现有窗口的源文件夹, so that 我可以从外部快速打开指定位置。
9. As an edremy's Pic Sorter 用户, I want 复用 Everything 已有索引, so that 我可以快速取得递归图片列表。
10. As an edremy's Pic Sorter 用户, I want edremy's Pic Sorter 在 Everything 尚未运行时自动查找并启动它, so that 我不用反复手动准备。
11. As an edremy's Pic Sorter 用户, I want 在设置中指定 Everything 可执行文件, so that 我可以使用便携版或非标准安装位置。
12. As an edremy's Pic Sorter 用户, I want Everything 无法连接时看到清楚的原因和重新选择入口, so that 我可以自行修正配置。
13. As an edremy's Pic Sorter 用户, I want 在顶部看到当前源文件夹路径, so that 我始终知道当前列表来自哪里。
14. As an edremy's Pic Sorter 用户, I want 使用 Everything 高级查询语法过滤图片, so that 我可以灵活缩小当前列表。
15. As an edremy's Pic Sorter 用户, I want 搜索始终受源文件夹、图片类型和目标排除规则限制, so that 搜索不会越过当前工作范围。
16. As an edremy's Pic Sorter 用户, I want 看到常见静态图片、WebP、GIF、TIFF 和 HEIC/HEIF, so that 我可以整理常用图片格式。
17. As an edremy's Pic Sorter 用户, I want 系统无法解码 HEIC/HEIF 时仍能看到并操作该文件, so that 显示能力不会阻止文件归类。
18. As an edremy's Pic Sorter 用户, I want 无法解码的图片显示占位图和明确说明, so that 我能区分文件不存在与当前无法显示。
19. As an edremy's Pic Sorter 用户, I want 在一个缩略图网格中浏览整个当前列表, so that 我可以同时比较多张图片。
20. As an edremy's Pic Sorter 用户, I want 调整缩略图大小, so that 我可以在内容清晰度和浏览密度之间切换。
21. As an edremy's Pic Sorter 用户, I want 悬停时看到完整路径、尺寸、大小和修改时间, so that 我不用打开详情页就能判断文件。
22. As an edremy's Pic Sorter 用户, I want 按修改时间、文件名、完整路径或文件大小排序, so that 列表顺序能适应不同任务。
23. As an edremy's Pic Sorter 用户, I want 十万级当前列表仍可滚动、选择和操作, so that 我能整理很大的图片目录。
24. As an edremy's Pic Sorter 用户, I want edremy's Pic Sorter 只加载可见区域附近的缩略图, so that 大列表不会耗尽内存。
25. As an edremy's Pic Sorter 用户, I want edremy's Pic Sorter 复用 Windows 共享缩略图缓存, so that 已生成的缩略图能够更快显示。
26. As an edremy's Pic Sorter 用户, I want 普通单击即可切换一张图片是否选中, so that 我不必一直按住 Ctrl。
27. As an edremy's Pic Sorter 用户, I want 单击同时把图片设为当前图片, so that 预览目标符合我刚刚点击的位置。
28. As an edremy's Pic Sorter 用户, I want 用 Shift 加单击选择连续范围, so that 我可以快速选中相邻图片。
29. As an edremy's Pic Sorter 用户, I want 用鼠标拖框选择多张图片, so that 我可以按视觉区域批量挑选。
30. As an edremy's Pic Sorter 用户, I want Ctrl+A 只选择当前结果, so that 全选不会越过当前筛选范围。
31. As an edremy's Pic Sorter 用户, I want Esc 取消全部选择, so that 我可以快速重新开始挑选。
32. As an edremy's Pic Sorter 用户, I want 排序和自动刷新后保留仍存在的选择, so that 背景变化不会破坏我的工作。
33. As an edremy's Pic Sorter 用户, I want 搜索或源文件夹改变时清除选择并收到短提示, so that 隐藏的旧选择不会被误操作。
34. As an edremy's Pic Sorter 用户, I want 当前图片与选中的图片保持独立, so that 单张预览和批量操作不会混淆。
35. As an edremy's Pic Sorter 用户, I want 按 Space 快速预览当前图片, so that 我可以不启动外部软件就看清图片。
36. As an edremy's Pic Sorter 用户, I want GIF 只在快速预览中播放, so that 网格保持轻量而我仍能检查动画。
37. As an edremy's Pic Sorter 用户, I want 快速预览始终只解码当前图片, so that 大量多选不会撑爆内存。
38. As an edremy's Pic Sorter 用户, I want 预览支持适应窗口、滚轮缩放和放大后拖拽平移, so that 我可以查看整图和局部细节。
39. As an edremy's Pic Sorter 用户, I want 用左右方向键按当前排序浏览图片, so that 我可以连续预览且不改变已有多选。
40. As an edremy's Pic Sorter 用户, I want 双击只用默认软件打开鼠标指向的那一张图片, so that 其他选中的图片不会一起打开。
41. As an edremy's Pic Sorter 用户, I want Enter 只打开当前图片, so that 键盘打开行为也是明确的单张操作。
42. As an edremy's Pic Sorter 用户, I want 保存多个目标文件夹并自定义名称、路径和顺序, so that 常用分类位置始终一键可达。
43. As an edremy's Pic Sorter 用户, I want 所有源文件夹共用同一份目标文件夹列表, so that 切换来源后不用重复配置。
44. As an edremy's Pic Sorter 用户, I want 保存超过九个目标文件夹, so that 分类数量不受数字键限制。
45. As an edremy's Pic Sorter 用户, I want 为最多九个目标分别绑定唯一的 1–9 数字键, so that 我可以高速键盘分流。
46. As an edremy's Pic Sorter 用户, I want 调整按钮顺序时保留原数字绑定, so that 我的肌肉记忆不会被改变。
47. As an edremy's Pic Sorter 用户, I want 把目标按钮放在窗口底部或右侧, so that 布局可以适应屏幕和习惯。
48. As an edremy's Pic Sorter 用户, I want 通过“移到其他文件夹……”选择一次性目标, so that 偶尔使用的位置不会污染保存列表。
49. As an edremy's Pic Sorter 用户, I want 不可访问的目标显示禁用状态, so that edremy's Pic Sorter 不会擅自创建目录或送错文件。
50. As an edremy's Pic Sorter 用户, I want 源文件夹内的目标及其子文件夹被当前列表排除, so that 已归类图片不会再次出现。
51. As an edremy's Pic Sorter 用户, I want 网格中的目标按钮或数字键移动全部选中的图片, so that 我可以一次归类一批图片。
52. As an edremy's Pic Sorter 用户, I want 快速预览中的目标动作只移动当前图片并显示下一张, so that 我可以连续逐张分流。
53. As an edremy's Pic Sorter 用户, I want 移动后的图片直接进入目标根目录, so that 分类结果不保留原来的多层结构。
54. As an edremy's Pic Sorter 用户, I want 目标存在同名文件时自动添加序号且绝不覆盖, so that 批量移动无需逐项确认也不会丢文件。
55. As an edremy's Pic Sorter 用户, I want 成功移动的图片立即从当前列表消失, so that 界面无需等待 Everything 刷新。
56. As an edremy's Pic Sorter 用户, I want 批量操作部分失败时保留失败项选择并显示摘要, so that 我可以继续处理问题文件。
57. As an edremy's Pic Sorter 用户, I want 跨磁盘移动确认复制成功后才移除源文件, so that 中途失败不会造成文件丢失。
58. As an edremy's Pic Sorter 用户, I want 最近一次移动提供十秒提示和单步撤销, so that 我可以快速纠正误分类。
59. As an edremy's Pic Sorter 用户, I want 撤销遇到原位置同名文件时拒绝覆盖并继续其他项目, so that 一处冲突不会破坏整批恢复。
60. As an edremy's Pic Sorter 用户, I want Delete 永远只把图片移入 Windows 回收站, so that edremy's Pic Sorter 不会永久删除文件。
61. As an edremy's Pic Sorter 用户, I want “删除是否二次提醒”默认开启且可以关闭, so that 我可以自行平衡安全与速度。
62. As an edremy's Pic Sorter 用户, I want 网格 Delete 只处理选中的图片, so that 删除范围与批量选择一致。
63. As an edremy's Pic Sorter 用户, I want 快速预览 Delete 只处理当前图片且不二次确认, so that 逐张清理保持流畅。
64. As an edremy's Pic Sorter 用户, I want 无法使用回收站时拒绝删除, so that edremy's Pic Sorter 不会危险地降级为永久删除。
65. As an edremy's Pic Sorter 用户, I want 操作中关闭 edremy's Pic Sorter 时选择继续等待或取消剩余项目后退出, so that 我能安全控制退出时机。
66. As an edremy's Pic Sorter 用户, I want 异常退出后核对已完成、未完成和状态不确定的项目, so that 我能理解真实文件状态并主动重试。
67. As an edremy's Pic Sorter 用户, I want 外部程序改变图片后当前列表自动刷新, so that 界面能够跟上磁盘变化。
68. As an edremy's Pic Sorter 用户, I want 按 F5 手动刷新, so that 自动刷新异常时仍有简单兜底。
69. As an edremy's Pic Sorter 用户, I want 重启后恢复排序、缩略图大小、目标布局和目标文件夹, so that 我不必每次重设工作环境。
70. As an edremy's Pic Sorter 用户, I want 重启后不恢复搜索、当前图片和选中的图片, so that 旧的临时状态不会造成误操作。
71. As an edremy's Pic Sorter 用户, I want edremy's Pic Sorter 不收集遥测且不自动上传日志, so that 我的图片整理活动保持私密。
72. As an edremy's Pic Sorter 用户, I want 本地日志有数量和总大小上限, so that 便携目录不会持续膨胀。
73. As an edremy's Pic Sorter 用户, I want 默认不联网检查更新, so that 便携应用不会产生意外网络活动。
74. As an edremy's Pic Sorter 用户, I want 覆盖程序文件升级时保留现有数据, so that 更新不需要安装器也不会丢失设置。
75. As an edremy's Pic Sorter 用户, I want Windows 10 Pro 22H2 x64 和 Windows 11 x64 都能运行 edremy's Pic Sorter, so that 当前机器不用升级系统。
76. As an edremy's Pic Sorter 用户, I want 常见 DPI 缩放下主要操作不被截断, so that 高分屏上的功能保持可用。
77. As an edremy's Pic Sorter 用户, I want 查询和首屏体验接近 Everything 并允许适度开销, so that 图片整理能力不会明显牺牲速度。
78. As an edremy's Pic Sorter 用户, I want 使用清楚朴素的 Windows 界面, so that 性能成本优先用于列表、缩略图和文件操作。

## Implementation Decisions

### 产品边界

- 首版仅供单个用户在 Windows 上使用，不考虑跨平台、多人协作或独立维护文件索引。
- 首版必须支持 Windows 10 Pro 22H2 x64（Build 19045），并支持 Windows 11 x64；不能把升级到 Windows 11 作为使用 edremy's Pic Sorter 的前置条件。
- 一次只打开一个源文件夹，并显示其中及其子文件夹内的图片。
- 可以保存最近使用和收藏的源文件夹。
- edremy's Pic Sorter 只允许一个实例运行。再次启动时唤醒现有窗口；若新启动携带源文件夹路径，则由现有窗口切换源文件夹。
- edremy's Pic Sorter 的定位是轻量、快速的文件分拣工具。首版只处理图片；远期可以扩展为通用文件快速分拣器，但不发展成带视频播放、OCR、图片编辑或插件生态的媒体管理套件。

### Everything 集成

- 通过官方 SDK 的 IPC 接口连接 Everything 1.4 或 1.5 的默认实例。
- 不支持缺少 IPC 的 Lite 版，不支持多个 Everything 实例，也不提供自建索引或慢速文件扫描后备方案。
- 首版探测已运行默认实例的 IPC，连接失败时提示原因并允许重试。
- 自动寻找、配置可执行文件和启动 Everything 延期到任务 17。
- 不下载、安装或捆绑 Everything。

### 图片范围

- 首版支持 `jpg`、`jpeg`、`png`、`webp`、`gif`、`bmp`、`tif`、`tiff`、`heic` 和 `heif`。
- 首版不支持相机 RAW、PSD 或 SVG。
- GIF 在网格中显示静态封面，只在快速预览中播放动画。
- edremy's Pic Sorter 不捆绑 HEIC/HEIF 读取组件。Windows 无法读取某个 HEIC/HEIF 文件时，edremy's Pic Sorter 仍将它列出，并允许选择、移动、移入回收站或调用默认软件打开；缩略图使用占位图，快速预览明确提示当前系统无法显示该图片。
- 若目标文件夹位于源文件夹内部，当前列表会排除这个目标文件夹及其子文件夹。

### 源文件夹与筛选

- 顶部显示当前源文件夹路径，并提供 Windows 文件夹选择器、最近/收藏下拉菜单和文件夹拖入切换入口。
- 首版不安装资源管理器右键菜单。
- 顶部搜索框开放 Everything 高级查询语法。
- 搜索只能缩小当前列表；不能跳出源文件夹、绕过目标文件夹排除规则或显示非图片文件。
- 不搜索文件内容。

### 主视图与容量

- 首版只提供虚拟化缩略图网格，不提供详细信息表格或文件夹树。
- 缩略图大小可调；卡片显示文件名，悬停时显示完整路径、尺寸、文件大小和修改时间。
- 只解码可见区域及其前后缓冲区内的缩略图，并设置明确的内存缓存上限。
- 单个源文件夹以约 10 万张图片仍可选择、滚动和操作为容量目标。
- 默认按修改时间从新到旧排序，并支持按修改时间、文件名、完整路径和文件大小升序或降序排列。

### 缩略图获取与缓存

- edremy's Pic Sorter 使用 Windows 的共享缩略图缓存，不建立自己的磁盘缩略图数据库。
- 可见区域先以仅查缓存方式快速请求缩略图；未命中项再由低优先级后台任务提取。
- 只预取可见区域前后的有限项目，离开缓冲范围的未完成任务可以取消。
- edremy's Pic Sorter 只维护有明确上限的进程内缩略图缓存，退出后释放。
- Windows 可能因 edremy's Pic Sorter 的请求更新系统全局缩略图缓存；该缓存由操作系统管理，不属于 edremy's Pic Sorter 的便携配置或持久数据。

### 视觉与显示

- 性能和操作清晰度优先，视觉精致度不作为首版目标。
- 使用标准 Windows 标题栏和尽量接近 WPF 默认行为的控件，不实现透明、毛玻璃、自定义窗口边框或非必要动画。
- 选中状态使用清晰的实线边框和勾选标记，不能只依赖颜色或动画。
- 高 DPI 属于功能正确性要求；主要操作在 100%、125%、150% 和 200% 缩放下不得截断，但不为视觉装饰增加额外渲染成本。

### 多选

- 普通单击切换图片的选中状态，同时把它设为当前图片。连续单击不需要按住 `Ctrl`。
- `Shift + 单击` 选择连续范围；鼠标拖框可一次选中多张；`Ctrl+A` 全选当前结果；`Esc` 取消全部选择。
- 双击只使用 Windows 默认软件打开鼠标指向的那张图片，不打开其他选中的图片。
- 改变排序和自动刷新时保留仍然存在的选择。
- 改变搜索内容或切换源文件夹时取消全部选择，并显示短提示，但不弹确认对话框。

### 快速预览

- `Space` 快速预览当前图片；再次按 `Space` 或按 `Esc` 关闭。
- `Enter` 或双击使用 Windows 默认软件打开当前图片。
- 左右方向键按当前排序浏览图片，但始终只解码一张大图，也不改变已经选中的图片。
- 默认以适应窗口显示；滚轮以鼠标位置为中心缩放，放大后可用鼠标拖拽平移。切换图片时恢复适应窗口。
- GIF 在快速预览中自动播放，并支持缩放和平移。
- 网格中的数字快捷键会移动所有选中的图片；快速预览中的数字快捷键只移动当前图片，然后显示下一张。
- 快速预览中的 `Delete` 只删除当前图片，然后显示下一张，不弹出二次确认。界面需要明确提示这是单张操作。

### 目标文件夹与布局

- 所有源文件夹共用同一份目标文件夹列表。
- 用户可保存多个有自定义名称、路径、顺序和数字快捷键的目标文件夹。
- 目标文件夹数量可以超过 9 个，按钮区域在空间不足时滚动；最多 9 个目标可以分别绑定唯一的数字键 `1-9`，未绑定数字的目标仍可点击使用。调整按钮顺序不会自动改变数字绑定。
- 选中图片后，目标文件夹显示为移动按钮。另有“移到其他文件夹…”按钮，用于偶尔使用且不保存的文件夹。
- 用户可以把移动按钮放在窗口底部或右侧。
- 数字快捷键 `1-9` 只在 edremy's Pic Sorter 窗口内生效，不是系统全局快捷键。
- 如果目标文件夹是源文件夹的子文件夹，当前列表会排除它及其子文件夹。如果目标文件夹就是当前源文件夹，只禁用对应移动按钮，不隐藏当前列表。
- 保存的目标文件夹被外部删除、改名或暂时无法访问时，对应按钮标记为不可用并禁止移动；用户可以重新选择路径或删除该目标，edremy's Pic Sorter 不自动重新创建原路径。

### 文件操作

- 首版面向用户的文件操作只有移动和移入回收站，不提供复制、手动重命名或批量重命名；下述同名冲突自动加序号只是移动过程中的安全处理，不属于重命名功能。
- 移动只处理图片文件；来自不同子文件夹的图片全部直接进入目标文件夹根部，不保留原目录层级。
- 目标中出现同名文件时绝不覆盖，也不逐个弹窗；自动添加序号改名，并在完成摘要中报告改名数量。
- 移动成功后立即从当前网格移除对应项，不等待 Everything 更新索引。
- 最近一次移动提供 10 秒提示条和应用内单步撤销；edremy's Pic Sorter 记录每个文件移动前后的实际路径。
- 撤销移动时，如果原路径已经存在同名文件，edremy's Pic Sorter 绝不覆盖或自动改名；该图片留在移动后的目标位置并记为撤销失败，其他没有冲突的图片继续撤销，完成后显示冲突文件清单。
- 删除始终表示移入 Windows 回收站，不提供永久删除。
- 网格中按 `Delete` 只处理选中的图片。设置项“删除是否二次提醒”默认开启；开启时删除前显示图片数量并要求确认，关闭时直接移入回收站。这个设置不影响快速预览中的单张删除。
- 某个位置不支持回收站时拒绝删除，不降级为永久删除。删除后可打开回收站，但不承诺应用内自动恢复。
- 批量操作部分失败时，成功项正常完成并移出，失败项保留选中，同时显示错误摘要。
- 支持本机固定磁盘和可移动磁盘之间的跨磁盘移动；复制完成前不得把源文件视为已经成功移除。
- 可移动目标盘未连接时禁用对应目标，不根据相同盘符或文件夹名称自动创建替代目标。
- 首版不支持 UNC、NAS 或其他网络路径作为源文件夹或目标文件夹。

### 文件操作崩溃恢复

- 批量操作开始前，在便携数据区的操作记录中创建进行中状态。
- 通过 Windows 文件操作的逐项完成通知记录每个文件的实际结果、目标路径和冲突改名结果。
- 移动或删除尚未完成时，用户关闭 edremy's Pic Sorter 不会直接结束进程；界面提供“继续等待”和“取消剩余项目后退出”。取消只停止尚未开始的项目，当前正在处理的单个文件安全结束后再退出，已经完成的项目不自动回滚，并完整记录实际结果。
- edremy's Pic Sorter 异常退出后，下次启动核对记录中的源路径和目标路径，并将项目分为已完成、未完成和状态不确定。
- 用户可以主动重试未完成项；edremy's Pic Sorter 不自动恢复或回滚已完成项，避免覆盖崩溃期间发生的外部文件变化。
- 正常完成后清理进行中记录，只保留最近一次移动所需的单步撤销信息。

### 刷新

- 自身移动/删除立即更新界面。
- 首版外部变化按 F5 重新查询，保留仍存在的选择及当前图片。
- 外部自动刷新延期至任务 18，包含防抖、监听失效、移动盘断开及索引延迟处理。

### 会话恢复

- 重启后恢复上次源文件夹、排序方式、缩略图大小、移动按钮位置和目标文件夹。
- 不恢复选中的图片、当前图片或搜索内容。
- 上次源文件夹不存在时显示空白页，要求重新选择。

### 日志与隐私

- edremy's Pic Sorter 不收集使用遥测，不联网发送日志或崩溃信息，也不实现自动上传。
- 运行日志仅在便携数据区内轮转保存，必须设置文件数量和总大小上限。
- 设置页提供“打开日志目录”和“复制诊断信息”，只有用户主动操作时才导出诊断内容。

### 技术与发布

- 使用 C#、.NET 10 LTS 和 WPF 构建。
- Windows 10 Pro 22H2 虽不在微软当前的 .NET 10 常规支持矩阵内，仍由 edremy's Pic Sorter 项目作为实测支持平台；发布不能只依赖框架厂商的支持声明。
- 不使用缺少 Windows 10 兼容后备的 Windows 11 专属 API。
- 每次正式发布前，必须在 Windows 10 Pro 22H2 x64 的干净环境验证启动、Everything IPC、缩略图显示、GIF 预览、移动和回收站删除。
- 首发产物为 `win-x64` 自包含便携文件夹及 ZIP，不要求目标机器预装 .NET 10 Desktop Runtime，也不首发单文件 EXE。
- edremy's Pic Sorter 是纯便携应用：设置、日志和其他持久数据位于程序目录内统一的便携数据区，不写注册表或用户的应用数据目录。
- 程序目录不可写时明确报错，不静默改用系统目录。
- 后续可以追加依赖预装 .NET 10 Desktop Runtime 的小体积发布版本，作为自包含便携版之外的可选产物。

### 更新分发

- 首版不实现自动更新，也不在后台联网检查版本。
- 新版本以新的便携 ZIP 发布；用户关闭 edremy's Pic Sorter 后，将新版程序文件覆盖到现有程序目录。
- 发布包不得包含会覆盖现有便携数据的文件，升级必须保留用户设置、目标文件夹、操作记录和日志。
- 设置格式需要升级时，edremy's Pic Sorter 必须先在便携数据区创建备份，再执行版本化迁移；迁移失败时保留原始数据并停止启动。
- 后续可以增加由用户主动触发的“检查更新”，但默认仍不联网，也不首发自更新程序。

### 性能验收

- 十万级列表可持续滚动、选择、操作，缩略图后台加载不冻结界面。
- 内存缓存有明确上限，连续滚动/切换目录后内存趋于稳定。
- 记录本机启动、查询、首屏及内存实测，针对明显卡顿优化，不要求与 Everything 精确倍率对照。
- 当前大图与批量多选独立，始终只解码当前图片。

## Testing Decisions

- 好测试只验证用户可观察到的行为、真实文件结果和持久化结果，不断言 WPF 控件树、私有类、缓存容器或异步任务数量等实现细节。
- 主要测试边界只有一个：一次完整的“图片整理会话”。测试从选择源文件夹、收到 Everything 查询结果、操作选择和当前图片、触发移动或删除，一直观察到当前列表变化、操作摘要和会话持久化。Everything、时间、设置、缩略图和 Windows 文件操作在这个边界外由可替换适配器提供。
- 通过主要测试边界覆盖源文件夹切换、搜索约束、目标排除、排序、选择保持与清除、当前图片独立性、网格批量动作、预览单张动作、部分失败、撤销、F5 刷新和会话恢复。优先用少量完整场景覆盖多条规则，不为每个内部模块建立新的测试入口。
- Everything 适配器需要独立契约测试，验证 1.4/1.5 IPC 查询、默认实例连接、启动后等待、失败诊断、高级查询组合、路径范围和目标排除。契约测试必须使用真实 Everything，不能只验证模拟对象。
- Windows 文件操作适配器需要在真实文件系统上验证同盘移动、跨盘移动、同名自动编号、逐项完成结果、取消剩余项目、回收站删除、不支持回收站时拒绝，以及默认软件只收到单个路径。会修改文件的测试必须使用隔离的临时目录和专用测试文件。
- 崩溃恢复测试要构造操作记录与真实磁盘状态的不同组合，验证已完成、未完成和状态不确定的分类，以及重试不会覆盖已有文件。关闭期间取消测试要证明当前单项安全结束、未开始项停止、已完成项得到保留。
- 缩略图适配器测试要覆盖缓存命中、缓存未命中、后台提取、取消、占位图、HEIC/HEIF 无解码能力和 GIF 静态封面。进程内缓存测试只断言达到容量后内存不持续增长，不锁定具体缓存算法。
- 快速预览测试要证明任何时刻只保留当前图片的大图解码资源，左右切换会替换资源，网格多选不会引发额外大图解码；GIF 播放、缩放中心、平移和切图复位通过可观察状态与人工交互测试共同验证。
- WPF 界面只做关键交互测试和人工冒烟测试：普通单击切换选择、Shift 范围选择、拖框、Ctrl+A、Esc、Space、Enter、Delete、双击命中单张、数字键作用范围、目标区底部/右侧布局，以及操作中的退出选择。
- 高 DPI 验收在 100%、125%、150% 和 200% 下检查顶部路径与搜索、缩略图网格、选择标记、目标按钮、设置和错误摘要，主要操作不得被截断或无法触达。
- 性能测试记录固定硬件和自行生成的图片数据集、Everything 索引状态、查询、排序及缩略图尺寸。分别记录冷启动、查询到首屏可操作、已有缩略图缓存的首屏完成、无缓存时的交互响应、十万结果滚动和内存峰值。
- 正式发布前必须在干净的 Windows 10 Pro 22H2 x64 环境验证启动、Everything IPC、缩略图、GIF 预览、移动、撤销和回收站删除，并在 Windows 11 x64 重复核心流程。
- 便携性测试要验证程序只在自身便携数据区产生持久文件，覆盖升级不删除用户数据，设置迁移先备份，目录不可写时明确失败，并且没有后台更新或遥测网络请求。
- 当前仓库还没有应用实现或现有测试套件可复用。现有 ADR 确定的 Everything IPC、.NET 10/WPF 和 Windows 10 22H2 支持决定，以及本规格中的完整会话测试边界，将作为首批测试的先例。

## Out of Scope

- 不维护 edremy's Pic Sorter 自己的文件索引，也不提供 Everything 不可用时的慢速递归扫描。
- 不下载、安装或捆绑 Everything，不支持 Everything Lite、多个实例或非默认实例选择。
- 不支持 macOS、Linux、移动端、多人协作或云同步。
- 首版不处理视频、音频、文档、相机 RAW、PSD 或 SVG；未来的通用文件快速分拣方向不属于本规格。
- 不提供视频播放、OCR、图片编辑、格式转换、标签数据库、人脸识别、重复图片分析或插件生态。
- 不提供复制、手动重命名或批量重命名；移动同名时自动加序号只是安全冲突处理。
- 不提供永久删除，也不保证应用内恢复已移入回收站的文件。
- 不支持 UNC、NAS 或其他网络路径。
- 首版不提供详细信息表格、文件夹树或资源管理器右键菜单。
- 不为 HEIC/HEIF 捆绑解码器；系统无法读取时只提供占位状态和文件操作能力。
- 首版不提供自动更新、后台更新检查或自更新程序。
- 首版不发布安装版、单文件 EXE 或只依赖预装运行时的唯一产物。
- 不追求复杂主题、透明效果、毛玻璃、自定义窗口边框或装饰性动画。

## Further Notes

- GitHub 同类软件调研没有发现同时具备 Everything 递归索引、虚拟化缩略图网格、持续多选、多个目标文件夹、临时目标、安全回收站删除和纯便携发布的现成成品。最接近的 Fast Media Sorter 体积和功能范围明显更大；Everything 1.5 与 void Image Viewer 的组合仍然需要在两个程序之间切换。
- 产品应始终使用领域词汇“源文件夹”“当前列表”“选中的图片”“当前图片”“目标文件夹”。不要用“选择集”“焦点图片”或“固定目标”等替代词。
- 性能门槛是首个原型前的暂定验收线，目的在于让 edremy's Pic Sorter 接近 Everything 的体感并允许图片界面带来的合理成本，而不是脱离真实机器追求不现实的绝对数字。
- 规格已综合此前全部产品讨论，并按本地 Issue 追踪规则标记为 `ready-for-agent`，可以直接用于后续拆分实现票据。

## 2026-12-12 实施与测试约束

- 完整修订方案见 ../../docs/PLAN.md；与旧措辞冲突时以本节和 PLAN 为准。
- 故事 10/11（自动寻找/启动 Everything）及 67（外部自动刷新）延期到任务 17/18；其余首版范围保留。
- computer use 和人工 UI 测试延后集中执行，记录 docs/MANUAL-TESTS.md，不得写成已验证。
- 移动、删除、回收站、撤销测试只能使用测试程序新生成的合成文件和标记隔离目录，禁止使用或修改电脑上其他图片。
- SDK/缓存/构建/发布在项目 .artifacts/；清理保护 SDK 和 data，显式可选清缓存/SDK。
