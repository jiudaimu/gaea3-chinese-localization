<div align="center">

<img src="docs/assets/hero-gaea3.png" alt="Gaea 3 简体中文维护包主视觉图" width="100%">

# Gaea 3 简体中文维护包

面向 **Gaea 3.0.0.3000** 的非官方简体中文界面、帮助与安装维护工具

[![当前版本](https://img.shields.io/github/v/release/jiudaimu/gaea3-chinese-localization?display_name=tag&style=flat-square&color=f0b429)](https://github.com/jiudaimu/gaea3-chinese-localization/releases/tag/v1.1.5)
[![兼容版本](https://img.shields.io/badge/Gaea-3.0.0.3000-25343d?style=flat-square)](#兼容性)
[![自动检查](https://img.shields.io/github/actions/workflow/status/jiudaimu/gaea3-chinese-localization/validate.yml?branch=main&style=flat-square&label=自动检查)](https://github.com/jiudaimu/gaea3-chinese-localization/actions)

<p>
<a href="https://github.com/jiudaimu/gaea3-chinese-localization/releases/tag/v1.1.5">下载 v1.1.5</a>
&nbsp;·&nbsp;
<a href="docs/使用说明.md">安装说明</a>
&nbsp;·&nbsp;
<a href="#节点汉化效果">查看节点截图</a>
&nbsp;·&nbsp;
<a href="docs/构建说明.md">源码与构建</a>
</p>

</div>

> 这是社区制作的非官方本地化补充，与 QuadSpinner 无隶属关系。汉化包不包含 Gaea 原版程序、许可证或破解内容；使用者必须自行拥有合法的 Gaea 安装。

## 当前发布

| 项目 | 内容 |
| --- | --- |
| 汉化包版本 | `v1.1.5` |
| Gaea 原版版本 | `3.0.0.3000` |
| 语言 | `zh-CN` |
| Release 资产 | `Gaea-3.0.0.3000-zh-CN-v1.1.5.zip` |
| 安装方式 | 外置词典、启动器和诊断工具，不修改 Gaea 原版文件 |

前往 [GitHub Releases](https://github.com/jiudaimu/gaea3-chinese-localization/releases) 下载发布包。Release 中同时提供 SHA-256 校验文件；ZIP 内部仍保留完整的简体中文包名称。

## 这份维护包包含什么

- Gaea 3 UI 词典：4700 条 UI 词条；
- 节点名称、节点说明和中文帮助文档；
- 中文启动器、诊断工具和安装维护脚本；
- Gaea 3.0.0.3000 核心文件 SHA-256 校验；
- 安装中文、检查安装、恢复英文和 `.terrain` 文件关联管理；
- 版本不匹配时拒绝加载汉化并回退英文环境。

词典以本机 Gaea 3 资源提取、既有 Gaea 2 中文术语和确定性翻译规则为基础。47 个技术标识、文件格式、节点 ID、API 名称和错误代码按原样保留；普通英文未翻译项为 0。

## 安装

1. 关闭 Gaea 3。
2. 下载 Release 中的 `Gaea-3.0.0.3000-zh-CN-v1.1.5.zip` 并解压。
3. 以管理员身份运行 `安装或修复中文.cmd`。
4. 使用桌面或开始菜单中的 **Gaea 3（中文）** 启动。
5. 中文帮助可从 **Gaea 3 中文帮助** 快捷方式打开。

如果需要恢复英文，运行 `恢复英文.cmd`。需要确认安装结果时，运行 `检查安装.cmd`。

详细步骤、版本限制和恢复行为见 [安装说明](docs/使用说明.md)。

## 节点汉化效果

这里重点展示 Gaea 3.0.0.3000 的节点汉化：节点库分类、节点名称、工作台菜单和节点设置均来自软件内实际截图。部分技术标识会保留英文，这是为了避免改变原始参数含义。

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/node-workbench-zh.jpeg" alt="Gaea 3 中文节点工作台"></td>
    <td width="50%"><img src="docs/screenshots/node-library-zh.jpeg" alt="Gaea 3 中文节点库"></td>
  </tr>
  <tr>
    <td align="center">Gaea 3 中文节点工作台</td>
    <td align="center">节点库分类与节点名称</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/node-settings-zh.jpeg" alt="Gaea 3 中文节点设置"></td>
    <td width="50%"><img src="docs/screenshots/main-zh.jpeg" alt="Gaea 3 中文主界面与节点库"></td>
  </tr>
  <tr>
    <td align="center">节点设置页</td>
    <td align="center">中文工作台与节点库</td>
  </tr>
</table>

## 兼容性与安全边界

- 当前 Release 严格面向 `Gaea 3.0.0.3000`；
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
release/       当前 Release 的校验元数据
.github/       GitHub Actions 自动检查
```

发布 ZIP 作为 GitHub Release Asset 提供，不直接提交到仓库文件树。

## 源码与构建

构建环境为 Windows、.NET 8 SDK 和 PowerShell。先阅读 [构建说明](docs/构建说明.md)，再根据需要构建四个 .NET 项目。仓库中的自动检查会验证 JSON 文件格式、项目文件、`.NET` 构建和当前 Release 校验值。

## 许可证

本项目原创脚本、构建工具和文档使用 [MITNC-1.0](LICENSE)。Gaea 软件、名称、图标、原始资源和相关权利归其各自权利人所有；本许可证不授予使用 Gaea 原版软件的权利。

## 免责声明

本项目是个人或社区维护的非官方简体中文本地化补充。使用前请备份个人项目文件，并确认自己拥有合法的 Gaea 安装。使用者自行承担安装、使用和版本兼容风险。
