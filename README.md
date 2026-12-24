<div align="center">

# Gaea 3 简体中文维护包

**按中文找节点，按英文对照教程。**

[![下载 v1.1.12](https://img.shields.io/badge/下载-v1.1.12-f0b429?style=flat-square)](https://github.com/jiudaimu/gaea3-chinese-localization/releases/download/v1.1.12/Gaea-3.0.0.3000-zh-CN-v1.1.12.zip)
[![兼容版本](https://img.shields.io/badge/Gaea-3.0.0.3000-25343d?style=flat-square)](#兼容性与安全边界)
[![自动检查](https://img.shields.io/github/actions/workflow/status/jiudaimu/gaea3-chinese-localization/validate.yml?branch=main&style=flat-square&label=自动检查)](https://github.com/jiudaimu/gaea3-chinese-localization/actions)

[版本说明与校验](https://github.com/jiudaimu/gaea3-chinese-localization/releases/tag/v1.1.12) · [安装说明](docs/使用说明.md) · [源码与构建](docs/构建说明.md)

<img src="docs/screenshots/node-mountain.png" width="345" alt="节点图中的山体（Mountain），输入和输出端口保留中文">

</div>

## 节点汉化效果

节点名先显示中文，括号内保留英文原名。英文略小、颜色较浅，长名称会自动换行。你给节点起的名字保持原样，菜单和参数仍以简体中文为主。

![基础与地形分类中的双语节点，包括三维细胞噪声、山体和山脉](docs/screenshots/node-library.png)

在节点图按 **Tab**，输入「侵蚀」可以看到侵蚀、高级侵蚀和热侵蚀等节点。也可以输入 `ero` 或 `ERO`，再按回车创建节点。

<table>
<tr><th width="55%">按中文搜索</th><th>按英文片段搜索</th></tr>
<tr>
<td><img src="docs/screenshots/node-search.png" alt="输入侵蚀，显示六个相关节点和英文原名"></td>
<td><img src="docs/screenshots/node-wrapping.png" alt="搜索 PlAnAr，三平面位移的英文名自动换行"><br><br>输入 <code>PlAnAr</code> 也能找到三平面位移。英文原名较长时会另起一行。</td>
</tr>
<tr><th>山体属性</th><th>悬停查看构建状态</th></tr>
<tr>
<td><img src="docs/screenshots/node-properties.png" alt="属性标题为山体（Mountain），参数为尺度、下切、平衡坡度"></td>
<td align="center"><img src="docs/screenshots/node-tooltip.png" width="235" alt="悬停卡片中的双语名称、类型和中文状态"></td>
</tr>
</table>

词典覆盖 176 个文档节点。上面的六张[节点实机截图](docs/截图来源.md)来自 v1.1.6，实际可用节点由 Gaea 版本和授权决定。

## v1.1.12 实机效果

二维视图右下角的菜单可保存图像、开关标尺与测量工具、选择蒙版配色。右侧节点属性栏的「添加修改器」菜单提供 14 个选项。下图均来自 Gaea 3.0.0.3000 社区版的独立测试副本。

本版本修复了 `合并（Combine）` 使用第二种节点标题模板时标题跑到卡片外的问题，并对 176 个节点的两种标题模板共 352 个用例完成布局检查。

| 二维视图菜单 | 添加修改器 |
| --- | --- |
| <img src="docs/screenshots/view2d.png" width="206" alt="二维视图中的保存图像、标尺、测量工具和蒙版配色"> | <img src="docs/screenshots/modifiers.png" width="206" alt="添加修改器菜单中的十四个选项"> |

在「工具 → 选项 → 节点」中，名称列显示中文和英文原名，默认码与自定义快捷码按原样显示。

![节点快捷码设置页](docs/screenshots/settings-shortcodes.png)

[查看此次实测范围与限制](docs/evidence/v1.1.12-regression.json)

## 其他界面示例

「执行构建」下方的节点树也能中英对照。旧版地形中的「卫星贴图（SatMap）」保留原名，自己修改过的节点名称按原样显示。

<img src="docs/screenshots/build-tree.png" width="454" alt="构建节点树中的山体、高级侵蚀、卫星贴图和合并等双语节点">

锁定预览后，山体属性栏会用两行中文提示当前更改是否可见。

<img src="docs/screenshots/preview-lock.png" width="683" alt="山体（Mountain）的属性栏提示：此节点不在锁定节点的下游。当前预览不会显示这里的更改。">

打开旧版地形，在 **项目 → 显示迁移报告** 中查看变更。输入「合并」或 `Combine` 都能找到合并节点，再加 `#699` 可以定位到具体记录。

![迁移报告中的双语节点、属性变更和迁移去向](docs/screenshots/migration-nodes.png)

<details>
<summary>查看迁移报告总览和筛选栏</summary>

![迁移报告的版本信息、六项统计、说明与筛选按钮](docs/screenshots/migration-report.png)

</details>

关闭有未保存更改的地形时，确认框沿用 Gaea 的深色样式。

<img src="docs/screenshots/save-dialog-zh.png" width="624" alt="保存地形？保存、不保存、取消三个按钮">

## 安装

1. 确认使用 **Gaea 3.0.0.3000**，关闭 Gaea 和相关构建任务。
2. [下载 v1.1.12 安装包](https://github.com/jiudaimu/gaea3-chinese-localization/releases/download/v1.1.12/Gaea-3.0.0.3000-zh-CN-v1.1.12.zip) 并解压。升级旧版也可使用此包。
3. 以管理员身份运行 `安装或修复中文.cmd`，从 **Gaea 3（中文）** 快捷方式启动。
4. 使用 **Gaea 3 中文帮助** 查看指南。需要检查安装或切回英文时，分别运行 `检查安装.cmd` 或 `恢复英文.cmd`。

[安装说明](docs/使用说明.md) · [文件校验值](release/SHA256SUMS-v1.1.12.txt) · [测试记录](docs/evidence/v1.1.12-regression.json)


## 兼容性与安全边界

- 当前版本严格面向 `Gaea 3.0.0.3000`；
- 启动器会校验 Gaea 3 核心文件哈希，官方版本变更后会拒绝加载；
- 中文帮助放在 `Localization\Docs.zh-CN\guide.zh-CN.html`；
- 原生 `Resources\Documentation\guide.html` 保持不变；
- 本项目不携带 Gaea 原版程序，不替代 Gaea 许可证，也不提供破解；
- 机器翻译和中文帮助仅供参考，涉及许可证、法律和技术支持时以原版英文内容为准。

## 仓库结构

```text
catalog/       中文词典、覆盖率和翻译状态
src/           启动器、诊断工具、探针和构建脚本源码
docs/          安装说明、中文帮助、截图和验证记录
release/       当前版本的校验元数据
.github/       GitHub Actions 自动检查
```

发布 ZIP 作为 GitHub Release Asset 提供，不直接提交到仓库文件树。

## 源码与构建

构建环境为 Windows、.NET 8 SDK 和 PowerShell。先阅读 [构建说明](docs/构建说明.md)，再根据需要构建四个 .NET 项目。仓库中的自动检查会验证 JSON 文件格式、项目文件、`.NET` 构建和当前版本校验值。

## 许可证

本项目原创脚本、构建工具和文档使用 [MITNC-1.0](LICENSE)。Gaea 软件、名称、图标、原始资源和相关权利归其各自权利人所有；本许可证不授予使用 Gaea 原版软件的权利。

## 免责声明

本项目是个人或社区维护的非官方简体中文本地化补充。使用前请备份个人项目文件，并确认自己拥有合法的 Gaea 安装。使用者自行承担安装、使用和版本兼容风险。
