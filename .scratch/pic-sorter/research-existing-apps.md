# edremy's Pic Sorter 同类软件调研

调研日期：2026-08-24

## 结论先说

GitHub 上没有找到一个同时满足下面全部要求、而且可以直接下载使用的成品：

- 借用 Everything 索引，瞬间列出一个文件夹及全部子文件夹中的图片；
- 在同一个缩略图网格中舒服地持续多选；
- 把选中图片一键移动到多个预设目标文件夹，或者移动到临时选择的文件夹；
- 删除只进回收站，移动可撤销；
- GIF 可预览，双击只打开被点中的图片；
- 轻量、纯便携。

最接近的是 **Fast Media Sorter for Windows**，值得在开发 edremy's Pic Sorter 前先实际试用。最实用的零开发替代方案则是 **Everything 1.5 + void Image Viewer**。不过两者都缺少 edremy's Pic Sorter 最核心的组合：“递归缩略图网格 + 持续多选 + 多个固定目标按钮”。因此，edremy's Pic Sorter 仍然有明确的开发价值。

## 快速对比

| 项目 | 可直接下载 | 递归图片集合 | 缩略图网格多选 | 多个固定目标 | Everything | 回收站/撤销 | 主要问题 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Fast Media Sorter | 是，便携 ZIP | 主查看器支持 | 有，但网格本身只读当前层 | 10 个 | 否 | 有，最多撤销 50 次 | 最接近，但约 508 MB，且递归与批量网格没有合在一起 |
| Everything 1.5 + void Image Viewer | 是，均便携 | 是 | Everything 中可以 | Viewer 有 Move to/Copy to 菜单 | 原生 | 不等同 edremy's Pic Sorter | 两个程序来回用，没有 edremy's Pic Sorter 式固定目标面板 |
| HotkeyImageSorter | 是，便携 EXE | 未见明确支持 | 虚拟列表可多选，不是缩略图墙 | A-Z 目标热键 | 否 | 有 | 更偏“看一张、分一张” |
| PhotoSift | 是，但 GitHub 无 Release | 是，递归收集 | 否 | 键盘映射目标 | 否 | 删除支持，可撤销 | 老旧、一次看一张 |
| PicView | 是 | 目录图库 | 有图库，但不以批量路由为核心 | 否 | 否 | 可删除 | 很好的查看器，不是批量分图器 |
| apicpreview | 否，需自行构建 | 全盘搜索 | 否 | 否 | 是 | 未见 | 有 Everything 接入，但只是搜索/逐张查看原型 |
| eralston/image-sorter | GitHub 无 Release | Organize 模式支持 | 有网格，但多选仍在路线图 | 1-9 子文件夹 | 否 | 移动可撤销 | 两个模式割裂；递归网格主要用于排序后复制导出 |

“未见”只表示项目自己的 README、Release 和所查源码没有说明，不把它当成绝对不存在。

## 1. Fast Media Sorter for Windows：最值得先试

项目：[SerZhyAle/FastMediaSorter_Lite](https://github.com/SerZhyAle/FastMediaSorter_Lite)；[最新 Release](https://github.com/SerZhyAle/FastMediaSorter_Lite/releases/tag/v26.8.19.0130)。

它与 edremy's Pic Sorter 重合最多：

- README 明确提供移动、复制、重命名、删除、缩略图面板，以及数字 `1..9/0` 对应 10 个目标文件夹。
- 64 位版基于 .NET 10，自带运行环境；支持 GIF、动态 WebP、HEIC/HEIF/AVIF。
- `DEL` 进回收站，`U` 可撤销最近 50 次移动、复制、重命名和删除。
- 最新版本为 `26.8.19.0130`；便携 ZIP 是 `508,395,581` 字节，约 508 MB。体积大主要因为还带了 VLC、OCR、移动端共享等 edremy's Pic Sorter 不需要的内容。[Release 列表](https://github.com/SerZhyAle/FastMediaSorter_Lite/releases)

源码核对发现两个关键限制：

- 主查看器确实能按设置递归读取子文件夹，见 [`Main_Form.FileScanning.vb`](https://github.com/SerZhyAle/FastMediaSorter_Lite/blob/dfce86c4de435575beafa5f3ac7e04587a96d5f2/src/Main_Form.FileScanning.vb#L446-L484)。
- 缩略图面板却使用 `Directory.GetFiles(current_Folder_Path)`，只读当前层，见 [`Image_Panel_Form.vb`](https://github.com/SerZhyAle/FastMediaSorter_Lite/blob/dfce86c4de435575beafa5f3ac7e04587a96d5f2/src/Image_Panel_Form.vb#L571-L603)。
- 面板普通单击会清空旧选择，只有 `Ctrl+单击` 才增减选择；它与 edremy's Pic Sorter 已确定的“普通单击直接切换选择”不同，见[选择源码](https://github.com/SerZhyAle/FastMediaSorter_Lite/blob/dfce86c4de435575beafa5f3ac7e04587a96d5f2/src/Image_Panel_Form.vb#L291-L307)。
- 面板能批量移动、复制、删除，但最多同时保留 600 个实际缩略图控件，见[上限说明](https://github.com/SerZhyAle/FastMediaSorter_Lite/blob/dfce86c4de435575beafa5f3ac7e04587a96d5f2/src/Image_Panel_Form.vb#L28-L37)。这和 edremy's Pic Sorter 面向十万结果的虚拟网格不是同一目标。

建议：先下载便携 ZIP，用一批真实图片连续试 30 分钟。如果“逐张查看 + 数字分流”已经舒服，就可能不必开发；如果你最在乎的是“一眼扫很多张，再随手圈选一批”，它仍替代不了 edremy's Pic Sorter。

## 2. Everything 1.5 + void Image Viewer：最轻的现成组合

项目：[voidtools/voidImageViewer](https://github.com/voidtools/voidImageViewer)；[最新 Release 1.0.0.15](https://github.com/voidtools/voidImageViewer/releases/tag/1.0.0.15)。

void Image Viewer 是 Everything 作者做的轻量查看器。README 明确支持 BMP、GIF、ICO、PNG、JPG、TIF、WebP 和 GIF/WebP 动画。x64 便携 ZIP 只有 `190,776` 字节，约 187 KiB。

它的更新记录明确写有：

- Everything 搜索和 `/everything` 命令行选项；
- `Move to` / `Copy to` 菜单；
- 动画控制、缩放、预加载和便携改进。

来源：[README](https://github.com/voidtools/voidImageViewer/blob/master/README.md)、[Changes.txt](https://github.com/voidtools/voidImageViewer/blob/master/Changes.txt#L78-L106)。

可行用法是：在 Everything 1.5 中限定文件夹和图片扩展名，使用缩略图视图完成递归浏览与多选，再交给 void Image Viewer 预览动画或使用它的移动菜单。Everything 的官方缩略图说明见 [View 文档](https://www.voidtools.com/support/everything/view/#view_thumbnails)。

致命差异：这仍是两个程序拼起来；固定目标不以可见按钮常驻在缩略图旁边，选择、预览、分流不能像 edremy's Pic Sorter 一样在一个窗口内连续完成。

## 3. HotkeyImageSorter：键盘分图很强，但不是图片墙

项目：[Sucotasch/HotkeyImageSorter](https://github.com/Sucotasch/HotkeyImageSorter)；[Releases](https://github.com/Sucotasch/HotkeyImageSorter/releases)。

README 描述了 A-Z 自定义目标、移动撤销/重做、回收站删除、GIF/WebP/AVIF 等格式、虚拟列表以及单张预览。`v0.1.3` 提供便携 EXE，并加入类型筛选和 `Ctrl+A` 选择可见项。[v0.1.3 Release](https://github.com/Sucotasch/HotkeyImageSorter/releases/tag/v0.1.3)

它适合“当前图片看清后按一个键分类”，也能做列表批量操作；但不是 Everything 式递归缩略图墙，没有 Everything 接入，也没有 edremy's Pic Sorter 的固定目标按钮区。

## 4. 其他候选

### PhotoSift

[rlv-dan/PhotoSift](https://github.com/rlv-dan/PhotoSift) 是经典的“看一张、按键移到对应文件夹”工具。README 说明它是 C#/.NET 2.0、便携、预读缓存，并可移动、复制、重命名、删除；从文件夹添加图片时也会递归收集子文件夹。它简单直接，但没有递归缩略图网格、舒服的批量圈选或 Everything 接入；GitHub 仓库也没有 Release 资产。[ReadMe.txt](https://github.com/rlv-dan/PhotoSift/blob/master/ReadMe.txt)

### PicView

[Ruben2776/PicView](https://github.com/Ruben2776/PicView) 是成熟、便携、格式支持广的查看器，支持动态 GIF/WebP、HEIC，并带底部图库和删除等操作；最新 Release 可直接下载。[PicView Releases](https://github.com/Ruben2776/PicView/releases)

它很适合当 edremy's Pic Sorter 的“默认软件打开”对象，也可单独浏览，但主要工作仍是查看和图片处理，并不提供多个固定分流目标与 edremy's Pic Sorter 式批量路由。

### apicpreview

[onlyclxy/apicpreview](https://github.com/onlyclxy/apicpreview) 的 README 明确写了 Everything 集成、自动检测、全盘搜索和格式过滤。这是找到的候选中最直接接 Everything 的一个，但仓库没有 Release，README 要求自行用 .NET 8 构建；搜索结果用左右键逐张浏览，没有看到递归缩略图网格、多选或批量分流设计。[README](https://github.com/onlyclxy/apicpreview/blob/master/README.md)

### eralston/image-sorter

[eralston/image-sorter](https://github.com/eralston/image-sorter) 的 Edit 模式非常像逐张分图：右侧显示目标子文件夹，`1..9` 移动，自动下一张，`Ctrl+Z` 撤销。Organize 模式会递归读取子文件夹并显示缩略图网格，但它的目的主要是拖动排序、排除图片，最后复制并统一编号导出；README 明确把“网格多选”列在未来计划中。仓库目前没有 Release。[README](https://github.com/eralston/image-sorter/blob/main/README.md)

## 最终建议

开发前按这个顺序试用：

1. **Fast Media Sorter**：验证自己是否真的需要“递归网格批量选择”，而不是逐张数字分流。
2. **Everything 1.5 + void Image Viewer**：验证两个轻量工具拼接是否已经够用。
3. **HotkeyImageSorter**：验证 A-Z 热键加虚拟列表是否比固定按钮更顺手。

如果前两种方案都因“必须在递归缩略图墙里持续多选，再一键送往多个常用目标”而卡住，那么 edremy's Pic Sorter 的定位就不是重复造一个普通图片查看器，而是在补一个现成软件确实没有合好的工作流。这个开发理由成立。
