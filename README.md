<div align="center">

# Gaea 3 简体中文维护包

**按中文找节点，按英文对照教程。**

[![下载 v1.1.6](https://img.shields.io/badge/下载-v1.1.6-f0b429?style=flat-square)](https://github.com/jiudaimu/gaea3-chinese-localization/releases/download/v1.1.6/Gaea-3.0.0.3000-zh-CN-v1.1.6.zip)
[![兼容版本](https://img.shields.io/badge/Gaea-3.0.0.3000-25343d?style=flat-square)](#兼容性与安全边界)
[![自动检查](https://img.shields.io/github/actions/workflow/status/jiudaimu/gaea3-chinese-localization/validate.yml?branch=main&style=flat-square&label=自动检查)](https://github.com/jiudaimu/gaea3-chinese-localization/actions)

[版本说明与校验](https://github.com/jiudaimu/gaea3-chinese-localization/releases/tag/v1.1.6) · [安装说明](docs/使用说明.md) · [源码与构建](docs/构建说明.md)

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

以上均为 [v1.1.6 实机截图](docs/截图来源.md)。词典覆盖 176 个文档节点；本次测试的社区版节点库展示了 171 个按钮，全部已核对。实际可用节点由 Gaea 决定。

## 安装

1. 确认使用 **Gaea 3.0.0.3000**，关闭 Gaea 和相关构建任务。
2. [下载 v1.1.6 安装包](https://github.com/jiudaimu/gaea3-chinese-localization/releases/download/v1.1.6/Gaea-3.0.0.3000-zh-CN-v1.1.6.zip) 并解压。升级旧版也可使用此包。
3. 以管理员身份运行 `安装或修复中文.cmd`，从 **Gaea 3（中文）** 快捷方式启动。
4. 使用 **Gaea 3 中文帮助** 查看指南。需要检查安装或切回英文时，分别运行 `检查安装.cmd` 或 `恢复英文.cmd`。

[安装说明](docs/使用说明.md) · [文件校验值](release/SHA256SUMS-v1.1.6.txt) · [测试记录](docs/evidence/v1.1.6-regression.json)


## 兼容性与安全边界

- 当前版本 严格面向 `Gaea 3.0.0.3000`；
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
release/       当前版本 的校验元数据
.github/       GitHub Actions 自动检查
```

发布 ZIP 作为 GitHub Release Asset 提供，不直接提交到仓库文件树。

## 源码与构建

构建环境为 Windows、.NET 8 SDK 和 PowerShell。先阅读 [构建说明](docs/构建说明.md)，再根据需要构建四个 .NET 项目。仓库中的自动检查会验证 JSON 文件格式、项目文件、`.NET` 构建和当前版本 校验值。

## 许可证

本项目原创脚本、构建工具和文档使用 [MITNC-1.0](LICENSE)。Gaea 软件、名称、图标、原始资源和相关权利归其各自权利人所有；本许可证不授予使用 Gaea 原版软件的权利。

## 免责声明

本项目是个人或社区维护的非官方简体中文本地化补充。使用前请备份个人项目文件，并确认自己拥有合法的 Gaea 安装。使用者自行承担安装、使用和版本兼容风险。
