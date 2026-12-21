import fs from "node:fs/promises";
import path from "node:path";
import crypto from "node:crypto";
import { bilingualName, localizeNodeHeadings } from "./NodeNames.mjs";

const root = path.resolve(process.argv[2] ?? path.join(import.meta.dirname, "../.."));
const install = process.env.GAEA3_INSTALL ?? "C:\\Program Files\\QuadSpinner\\Gaea 3";
const output = path.join(root, "catalog");
const docsOutput = path.join(root, "docs", "help");
const sourceDocs = path.join(install, "Resources", "Documentation");
const helpPath = path.join(sourceDocs, "Help.json");
const legacyRoot = path.join(root, "official-localization-2.3.1");
const oldNodesPath = path.join(legacyRoot, "payload", "HelpCenter", "Content", "nodes.zh-CN.json");
const oldUiPath = path.join(legacyRoot, "build", "ui.zh-CN.json");

const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
const readJson = async file => JSON.parse(await fs.readFile(file, "utf8"));
const sha256 = data => crypto.createHash("sha256").update(data).digest("hex").toUpperCase();

const oldNodes = await readJson(oldNodesPath);
const oldDescriptions = oldNodes.Descriptions ?? {};
const oldTerms = oldNodes.Terms ?? {};
const currentUi = await readJson(path.join(output, "ui.zh-CN.json"));
const oldUi = await readJson(oldUiPath);

const runtimeUi = {
  "Window": "窗口", "Windows": "窗口列表", "Layout": "布局", "Load Layout": "加载布局",
  "Fullscreen Viewport": "全屏视口", "Fullscreen Terminal": "全屏终端",
  "Reset to Factory Defaults": "恢复出厂设置", "Reset Layout": "重置布局",
  "Reset to default": "恢复默认值", "Plugins": "插件", "Reports": "报告",
  "Build Stack": "构建队列", "User Guide": "用户指南", "Node Reference": "节点参考",
  "Upgrade Guide": "升级指南", "Release Notes": "发行说明", "What's New in Gaea 3": "Gaea 3 新功能",
  "Load License...": "加载许可证...", "Create blank file": "新建空白文件",
  "Open file...": "打开文件...", "Example Explorer...": "浏览示例...",
  "Enter a filename to search...": "输入文件名搜索...", "Open Last": "打开上次的文件",
  "Open Recent": "最近打开", "Share": "分享", "Redo": "重做", "Zoom": "缩放",
  "Graph Surface": "节点图画布", "Move to Tab": "移至标签页", "Cache to Disk": "缓存到磁盘",
  "Screenshot": "截图", "Record Animations": "录制动画", "Presets": "预设",
  "Toggle Underlay": "切换底图", "Ignore Underlay": "忽略底图", "Replace Node": "替换节点",
  "Portals": "门户", "Other Commands": "其他命令", "Empty": "空", "Dismiss": "关闭提示",
  "Build HQ Preview (Up to current node)": "构建高质量预览（截至当前节点）",
  "Toggle 2D Viewport Area": "显示或隐藏二维视口", "Toggle Node Metrics": "切换节点指标",
  "Migration Report": "迁移报告", "Loading migration report…": "正在加载迁移报告…",
  "Show Migration Report": "显示迁移报告", "Set Group Color": "设置组颜色",
  "Set Group Icon": "设置组图标", "Set Connection Color": "设置连线颜色",
  "Engine on. Click to suspend.": "引擎运行中。点击暂停。", "Lock viewport to this node": "将视口锁定到此节点",
  "This node is bypassed and will not be processed.": "此节点已旁路，不参与处理。",
  "This may slow down performance.": "这可能会降低运行速度。",
  "Overlay Detected: NVIDIA Overlay / ShadowPlay": "检测到 NVIDIA Overlay / ShadowPlay 叠加层",
  "Gaea 3.0 (3000) Community": "Gaea 3.0 (3000) 社区版", "3.0.0 (Build 3000)": "3.0.0（版本 3000）",
  "Making use of the quiet weekend.": "享受宁静的周末。", "CPU Performance Warning": "CPU 性能警告",
  "Memory Statistics": "内存统计", "Total Cache": "缓存总量", "Hot Memory": "热数据内存",
  "Warm Memory": "温数据内存", "Other Uses": "其他用途", "Total Memory": "内存总量",
  "Generate": "生成", "Expansive": "广阔", "Imposing": "雄伟", "Standalone": "独立",
  "Gentle": "平缓", "Balance Slope": "平衡坡度", "Scale": "尺度", "Seed": "随机种子",
  "Yes": "是", "No": "否", "Snap To Items": "吸附到对象",
  "Startup": "启动", "Restore the previous window layout": "恢复上次的窗口布局",
  "Populate Recent Projects on startup": "启动时加载最近的项目", "Autosave Interval": "自动保存间隔",
  "Set to 0 to disable periodic autosaves.": "设为 0 可禁用定期自动保存。",
  "Features": "功能", "Warn about orphan variables": "提示孤立变量",
  "Privacy & Diagnostics": "隐私与诊断", "Send anonymous crash reports": "发送匿名崩溃报告",
  "Send anonymous usage statistics": "发送匿名使用统计", "Enable verbose logging": "启用详细日志",
  "Requires a restart and produces substantially larger logs.": "需要重启，并会生成明显更大的日志。",
  "Network & Licensing": "网络与许可", "Maintenance": "维护", "Factory Reset...": "恢复出厂设置...",
  "Default Locations": "默认位置", "Presets, screenshots, and other user-level Gaea files.": "预设、截图及其他用户级 Gaea 文件。",
  "Default folder for Gaea project files.": "Gaea 项目文件的默认文件夹。",
  "Save .bak file when saving Projects": "保存项目时创建 .bak 文件", "Project Thumbnails": "项目缩略图",
  "Store thumbnails": "保存缩略图", "Next to Project": "项目旁边", "File Dialog Shortcuts": "文件对话框快捷位置",
  "Custom locations, one path per line.": "自定义位置，每行一个路径。",
  "Show only custom locations in file dialogs": "文件对话框中仅显示自定义位置",
  "Other locations remain accessible by entering a path or using the breadcrumb bar.": "输入路径或使用面包屑栏仍可访问其他位置。",
  "Panel density": "面板密度", "Compact": "紧凑", "Expanded": "展开", "Graph toolbox": "节点图工具箱",
  "Buttons": "按钮", "Large": "大", "Show toolbox icons": "显示工具箱图标",
  "Left-align labels": "标签左对齐", "Group tools by category": "按类别分组工具",
  "Highlight new and updated nodes": "突出显示新增和更新的节点",
  "Highlight frequently used nodes": "突出显示常用节点", "Pin frequently used nodes": "固定常用节点",
  "Search": "搜索", "Show family name": "显示系列名称", "Show icons": "显示图标",
  "Prioritize nodes with higher usage": "优先显示使用频率更高的节点", "Maximum results": "最大结果数",
  "Grid & Snapping": "网格与吸附", "Show graph grid": "显示节点图网格",
  "Snap nodes to grid": "将节点吸附到网格", "Grid size": "网格大小",
  "Snap nodes to other nodes": "将节点吸附到其他节点", "Item snapping": "对象吸附",
  "Edges + Centers": "边和中心", "Edges": "边", "Centers": "中心", "Interaction": "交互",
  "Limit node shortcuts to the graph": "将节点快捷码限制在当前节点图",
  "Include graph navigation in Undo history": "将节点图导航纳入撤销历史", "Display": "显示",
  "Hide graph tabs": "隐藏节点图标签页", "Hide bookmark shortcuts": "隐藏书签快捷码",
  "Appearance": "外观", "Default size": "默认尺寸", "Show build time": "显示构建时间",
  "Show parameter ticks": "显示参数刻度", "Show node toolbar": "显示节点工具栏",
  "Show selection in bright color": "使用高亮颜色显示选择", "Node icons": "节点图标",
  "Color": "颜色", "Muted": "柔和", "Hidden": "隐藏", "Editing": "编辑",
  "Allow partial node selection": "允许部分节点选择", "Show precise values": "显示精确数值",
  "Commit edits when focus leaves a field": "焦点离开字段时提交编辑", "Connections": "连接",
  "Auto-connect selected output to compatible input": "自动将所选输出连接到兼容输入",
  "Double-click ports to connect": "双击端口进行连接", "Node Shortcodes": "节点快捷码",
  "Overrides only": "仅覆盖项", "Interface": "界面", "Use compact interface": "使用紧凑界面",
  "Prefer dropdowns instead of Option Grids": "优先使用下拉框而不是选项网格",
  "Property Expanders: Expand One at a Time": "属性展开器：一次展开一个",
  "Show on-screen data overlay": "显示屏幕数据叠加层", "Overlay columns": "叠加列数",
  "Default Resolutions": "默认分辨率", "Build output": "构建输出",
  "Conserve memory when displaying high-resolution terrains": "显示高分辨率地形时节省内存",
  "Omit the primary port name from output filenames": "从输出文件名中移除主端口名称",
  "Purge unnecessary cache during builds": "构建期间清理不必要的缓存", "Integration": "集成",
  "Gaea Server timeout": "Gaea 服务器超时", "Cleanup": "清理", "Delete old logs and autosaves after 45 days": "45 天后删除旧日志和自动保存文件",
  "Smart Cache": "智能缓存", "Save cache to disk when closing a project": "关闭项目时将缓存保存到磁盘",
  "Offload inactive cache from RAM to disk": "将不活跃缓存从内存转移到磁盘",
  "Useful with SSD storage. Inactive cache is restored automatically when needed.": "适合 SSD 存储。不活跃缓存会在需要时自动恢复。",
  "Idle threshold": "空闲阈值", "Storage": "存储", "Cache Folder": "缓存文件夹",
  "Store Smart Cache and Cache-to-Disk data centrally": "集中存储智能缓存和磁盘缓存数据",
  "Store baked cache centrally": "集中存储烘焙缓存", "Clear the viewport when no node is selected.": "未选择节点时清空视口",
  "Show grid": "显示网格", "Show compass": "显示罗盘", "Show scale markers": "显示比例标记",
  "Show Ruler in 2D Viewport": "在二维视口中显示标尺", "Overlays": "叠加层",
  "Show region reference image": "显示区域参考图像", "Reference opacity": "参考图像不透明度",
  "Camera & Toolbar": "相机与工具栏", "Field of view": "视野", "Mouse Navigation": "鼠标导航",
  "Rotate": "旋转", "Pan": "平移", "Zoom": "缩放", "Sensitivity": "灵敏度",
  "Keyboard Movement": "键盘移动", "Direction": "方向", "Invert Y axis": "反转 Y 轴",
  "Reverse Q/E vertical pan direction": "反转 Q/E 垂直平移方向", "Invert zoom direction": "反转缩放方向",
  "Hints": "提示", "Show the viewport navigation hint at startup": "启动时显示视口导航提示",
  "Compute Devices": "计算设备", "Native": "原生", "Preview Features": "预览功能",
  "These features are still being evaluated and may change between releases.": "这些功能仍在评估中，可能会随版本变化。",
  "Use Ranked Search Model": "使用排序搜索模型", "Use Expanded Color Picker": "使用扩展颜色选择器",
  "Parameter Editing": "参数编辑", "Allow values beyond declared parameter ranges": "允许超出声明参数范围的值",
  "Allow heightfield values beyond 0.1": "允许高度场值超过 0.1",
  "WARNING! Intended for testing and specialized workflows. Nodes may not behave correctly outside their supported ranges.": "警告！仅用于测试和特殊工作流。超出支持范围时节点可能无法正常工作。",
  "Export Template": "导出模板", "Engine on. Build in progress. DO NOT SUSPEND!": "引擎运行中。正在构建，请勿暂停！",
  "Additional Settings": "附加设置", "Current region: Whole Terrain": "当前区域：整个地形",
  "Area": "区域", "Whole World": "整个世界", "Final size": "最终尺寸", "Single image": "单张图像",
  "Direct processing": "直接处理", "Mode": "模式", "Output": "输出", "Save Terrain": "保存地形",
  "Remove Primary port name in Build output": "在构建输出中移除主端口名称",
  "Gaea could not initialize the optimized JIT CPU backend and is using the slower AOT fallback instead. This may reduce CPU computation performance, but does not affect GPU acceleration. Would you like to generate a diagnostics log to help us investigate the issue?": "Gaea 无法初始化优化的 JIT CPU 后端，已改用速度较慢的 AOT 后端。这可能会降低 CPU 计算性能，但不影响 GPU 加速。\n\n是否生成诊断日志，以便排查问题？",
  "Gaea 3.0 (3000) - Untitled": "Gaea 3.0 (3000) - 未命名",
  "Set Autosave Interval": "设置自动保存间隔", "Set UI Scale": "设置界面缩放",
  "Save Screenshot": "保存截图",
  "Screenshot to Clipboard": "截图到剪贴板",
  "Save Viewport Screenshot as...": "将视口截图另存为...",
  "Greyscale": "灰度",
  "Hot / FLIR": "热成像 / FLIR",
  "Red-White": "红白",
  "Blue-White": "蓝白",
  "Spectrum": "光谱",
  "Node Info": "节点信息",
  "Extents": "范围",
  "Reset Zoom": "重置缩放",
  "Selection": "选择",
  "Snap to Grid": "吸附到网格",
  "Snap to Items": "吸附到项目",
  "Select upstream": "选择上游节点",
  "Select downstream": "选择下游节点",
  "Combine nodes": "合并节点",
  "Clear Color": "清除颜色",
  "Orange": "橙色",
  "LightOrange": "浅橙色",
  "Yellow": "黄色",
  "Lime": "黄绿色",
  "Olive": "橄榄色",
  "Teal": "青绿色",
  "DarkBlue": "深蓝色",
  "Purple": "紫色",
  "Magenta": "品红色",
  "Pink": "粉色",
  "Gray": "灰色",
  "Tan": "黄褐色",
  "DarkYellow": "深黄色",
  "Brown": "棕色",
  "Group/Ungroup": "编组/取消编组",
  "Stack/Unstack": "堆叠/取消堆叠",
  "Bake Required Nodes": "烘焙所需节点",
  "Force load baked cache": "强制加载烘焙缓存",
  "Execute Build": "执行构建",
  "New from template...": "从模板新建...",
  "Open Examples...": "打开示例...",
  "Start Dialog": "开始对话框",
  "When closing file": "关闭文件时",
  "When Idle": "空闲时",
  "Delete Cache": "删除缓存",
  "Set Node Color": "设置节点颜色",
  "Override Resolution": "覆盖分辨率",
  "Do not override": "不覆盖",
  "Flyby": "飞越",
  "Turntable": "转台",
  "Migration": "迁移",
  "Interface Scale (100%)": "界面缩放（100%）",
  "Save Layout...": "保存布局...",
  "Reset Timer": "重置计时器",
  "Update": "更新",
  "CPU Only": "仅使用 CPU",
  "Build HQ": "高质量构建",
  "Terrain Definition": "地形定义",
  "Resolution": "分辨率",
  "Current region : Whole Terrain": "当前区域：整个地形",
  "Autosave": "自动保存",
  "Untitled": "未命名",
  "Primitive": "基础",
  "Cellular": "细胞",
  "Cellular3D": "三维细胞",
  "Start Gaea": "启动 Gaea",
  "Search the guide": "搜索指南",
  "Search nodes, features, and commands": "搜索节点、功能和命令",
  "Guide sections": "指南章节",
  "Gaea 3 Upgrade Guide": "Gaea 3 升级指南",
  "Welcome to Gaea 3.0": "欢迎使用 Gaea 3.0",
  "Please wait, initializing...": "请稍候，正在初始化...",
  "Getting Nvidia Driver versions...": "正在获取 NVIDIA 驱动程序版本...",
  "Matching minimum version...": "正在匹配最低版本...",
  "Version passed!": "版本检查通过！",
  "Creating NVidia profiles...": "正在创建 NVIDIA 配置文件...",
  "Evaluating devices...": "正在评估设备...",
  "Native ready.": "原生后端已就绪。",
  "All devices enabled for Compute. You can edit them anytime in Options.": "所有设备均已启用计算。你可以随时在“选项”中编辑。",
  "The optimized Native CPU backend could not be activated. Gaea is using a fallback implementation, which may reduce CPU performance.": "无法启用优化的原生 CPU 后端。Gaea 正在使用回退实现，可能会降低 CPU 性能。",
};

const isChinese = value => /[\u3400-\u9FFF]/u.test(String(value));
const isUsableOldTranslation = (source, target) => {
  if (typeof target !== "string" || !target.trim()) return false;
  if (target === source) return false;
  if (isChinese(target)) return true;
  return !/[A-Za-z]{2,}/.test(target);
};
const shortSource = source => String(source).trim().split(/\s+/u).length <= 4;

const mergedUi = {};
for (const [source, target] of Object.entries(oldUi)) {
  if (typeof target === "string" && target.trim()) mergedUi[source] = target;
}
for (const [source, target] of Object.entries(currentUi)) {
  const oldTarget = oldUi[source];
  if (!Object.hasOwn(mergedUi, source) ||
      (shortSource(source) && !isUsableOldTranslation(source, oldTarget)) ||
      (!shortSource(source) && !isUsableOldTranslation(source, oldTarget))) {
    mergedUi[source] = target;
  } else if (!shortSource(source)) {
    mergedUi[source] = target;
  }
}
for (const [source, target] of Object.entries(runtimeUi)) {
  for (const key of Object.keys(mergedUi)) {
    if (key.replaceAll("_", "").toLowerCase() === source.toLowerCase()) {
      mergedUi[key] = key.includes("_") ? restoreAccessKey(key, target) : target;
    }
  }
  mergedUi[source] = target;
}

const accessKeySources = [
  "_File", "_New", "_Open...", "_Open Last", "_Save...", "Save _as...",
  "Save in_cremental", "_Import", "_Export", "E_xit", "_Edit", "_Undo",
  "Cu_t", "_Copy", "_Paste", "C_opy Properties", "P_aste Properties",
  "_Rename", "Duplicat_e", "_Delete", "_Graph", "_Node", "_Project",
  "_Build and Export...", "_Tools", "_Artifact Explorer...", "_Options...",
  "_Window", "_Help", "_Shortcut Reference", "_What's new in this version?",
  "_Check for updates", "_Manage License...", "_Diagnostics...", "_About Gaea",
  "_Engine Active", "_Clean Memory", "Clear C_ache", "_Execute Batch Build...",
  "_Execute Network Build...", "S_tatistics", "_Preview",
];
function restoreAccessKey(source, target) {
  const markerIndex = source.indexOf("_");
  const visibleIndex = source.slice(0, markerIndex).replaceAll("_", "").length;
  const cleanTarget = String(target).replaceAll("_", "");
  const contentPositions = [...cleanTarget]
    .map((char, index) => /[\p{L}\p{N}\u3400-\u9FFF]/u.test(char) ? index : -1)
    .filter(index => index >= 0);
  const insertionIndex = contentPositions.length === 0
    ? 0
    : contentPositions[Math.min(visibleIndex, contentPositions.length - 1)];
  return cleanTarget.slice(0, insertionIndex) + "_" + cleanTarget.slice(insertionIndex);
}
for (const source of accessKeySources) {
  const plainSource = source.replaceAll("_", "");
  const target = mergedUi[plainSource];
  if (target) mergedUi[source] = restoreAccessKey(source, target);
}

function addAccessKeyVariants(dictionary) {
  for (const [source, target] of Object.entries({ ...dictionary })) {
    const markerIndex = source.indexOf("_");
    if (markerIndex < 0 || markerIndex === source.length - 1) continue;
    const plainSource = source.replaceAll("_", "");
    if (!plainSource || dictionary[plainSource]) continue;
    dictionary[plainSource] = target.replaceAll("_", "");
  }
  for (const [source, target] of Object.entries({ ...dictionary })) {
    if (!source || source.includes("_")) continue;
    if (!/[A-Za-z]/.test(source) || !target || target === source) continue;
    const accessSource = `_${source}`;
    if (!dictionary[accessSource]) dictionary[accessSource] = `_${target}`;
  }
}
addAccessKeyVariants(mergedUi);
await fs.mkdir(output, { recursive: true });
await fs.writeFile(path.join(output, "ui.zh-CN.json"), JSON.stringify(mergedUi, null, 2), "utf8");

const descriptions = new Map(Object.entries(oldDescriptions));
const terms = new Map(Object.entries(oldTerms));
for (const [source, target] of Object.entries(mergedUi)) {
  if (!terms.has(source)) terms.set(source, target);
  if (!descriptions.has(source)) descriptions.set(source, target);
}

const help = await readJson(helpPath);
const helpNames = new Set();
const helpDescriptions = new Set();
function walk(node) {
  if (!node || typeof node !== "object") return;
  if (typeof node.Name === "string" && node.Name) helpNames.add(node.Name);
  if (typeof node.Description === "string" && node.Description) helpDescriptions.add(node.Description);
  if (Array.isArray(node.Flubs)) node.Flubs.forEach(walk);
}
help.forEach(walk);

// Only Gaea 3 Help.json defines the current catalog. Legacy names are translation hints.
const newNames = {
  Cliffs: "悬崖", Colorize: "地形着色", Construction: "地形组装", DetectEdges: "边缘检测",
  Dummy: "占位节点", Dunes: "沙丘", FloodFill: "区域填充", Flow: "流动纹理",
  Fracture: "断裂", Fuzz: "表面微扰", Glaciation: "冰川作用", Gradient: "渐变",
  Import: "导入", MacroName: "宏名称", Math: "数学运算", Minerals: "矿物纹理",
  Parametric: "参数化形状", Pond: "池塘", RGB: "RGB 通道", Render: "渲染",
  Road: "道路", Rockfield: "岩石群", SRivers: "样条河流", SpectralEmbedder: "频谱嵌入",
  TriplanarDisplacement: "三平面位移", Vector: "矢量绘制",
};
const nodeEntries = {};
const legacyNames = (await readJson(path.join(legacyRoot, "build", "nodes.zh-CN.json"))).Nodes;
for (const { Name } of help) {
  const display = newNames[Name] ?? legacyNames[Name]?.DisplayName;
  if (!display || !isChinese(display)) throw Error(`Missing node translation: ${Name}`);
  nodeEntries[Name] = { DisplayName: bilingualName(Name, display) };
}
const sourceSha256 = sha256(await fs.readFile(helpPath));
await fs.writeFile(path.join(output, "nodes.zh-CN.json"), JSON.stringify({
  Version: "3.0.0.3000", SourceFile: "Resources/Documentation/Help.json", SourceSha256: sourceSha256,
  DocumentedNodeCount: help.length, Nodes: nodeEntries, Terms: oldTerms,
  LegacyOnlyIds: Object.keys(legacyNames).filter(id => !nodeEntries[id]),
}, null, 2));

const cachePath = path.join(output, "machine-translation-cache.json");
let cache = {};
try {
  cache = await readJson(cachePath);
} catch {
  cache = {};
}

let inFlight = 0;
const queue = [];
const maxConcurrent = 5;
async function translate(source) {
  if (!source || !/[A-Za-z]/.test(source)) return source;
  if (cache[source]) return cache[source];
  while (inFlight >= maxConcurrent) await sleep(20);
  inFlight++;
  try {
    for (let attempt = 0; attempt < 4; attempt++) {
      try {
        const url = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=en&tl=zh-CN&dt=t&q=" +
          encodeURIComponent(source);
        const response = await fetch(url);
        if (!response.ok) throw new Error(`HTTP ${response.status}`);
        const payload = await response.json();
        const value = Array.isArray(payload?.[0])
          ? payload[0].map(part => part?.[0] ?? "").join("")
          : "";
        if (value) {
          cache[source] = value;
          return value;
        }
      } catch {
        await sleep(250 * (attempt + 1));
      }
    }
    cache[source] = source;
    return source;
  } finally {
    inFlight--;
  }
}

async function translateSet(values, target, label) {
  const list = [...values];
  let done = 0;
  for (let index = 0; index < list.length; index += maxConcurrent) {
    const batch = list.slice(index, index + maxConcurrent);
    await Promise.all(batch.map(async source => {
      if (!target.has(source)) target.set(source, await translate(source));
      done++;
      if (done % 50 === 0 || done === list.length) console.log(`${label}: ${done}/${list.length}`);
    }));
    await fs.writeFile(cachePath, JSON.stringify(cache, null, 2), "utf8");
  }
}

await translateSet([...helpNames].filter(value => !terms.has(value)), terms, "terms");
await translateSet([...helpDescriptions].filter(value => !descriptions.has(value)), descriptions, "descriptions");

const bilingualTerms = {};
const termKeys = new Set();
const caseInsensitiveCollisions = [];
for (const source of [...helpNames].sort()) {
  const folded = source.toLocaleLowerCase("en-US");
  if (termKeys.has(folded)) {
    caseInsensitiveCollisions.push(source);
    continue;
  }
  termKeys.add(folded);
  const target = runtimeUi[source] ?? nodeEntries[source]?.DisplayName ?? terms.get(source) ?? source;
  // A generic term can also be a parameter or command (Height, Export, ...).
  bilingualTerms[source] = target.replace(`（${source}）`, "");
}
const descriptionsCatalog = {};
const descriptionKeys = new Set();
for (const source of [...helpDescriptions].sort()) {
  const folded = source.toLocaleLowerCase("en-US");
  if (descriptionKeys.has(folded)) {
    caseInsensitiveCollisions.push(source);
    continue;
  }
  descriptionKeys.add(folded);
  descriptionsCatalog[source] = descriptions.get(source) ?? source;
}

const helpCatalog = {
  version: "3.0.0.3000",
  source: "Gaea 3 Resources/Documentation/Help.json",
  sourceSha256: sha256(await fs.readFile(helpPath)),
  terms: bilingualTerms,
  descriptions: descriptionsCatalog,
  caseInsensitiveCollisions,
};
const unresolved = [
  ...Object.entries(helpCatalog.terms).filter(([source, target]) => source === target && /[A-Za-z]/.test(source)),
  ...Object.entries(helpCatalog.descriptions).filter(([source, target]) => source === target && /[A-Za-z]/.test(source)),
];
helpCatalog.coverage = {
  termCount: Object.keys(helpCatalog.terms).length,
  descriptionCount: Object.keys(helpCatalog.descriptions).length,
  unresolvedCount: unresolved.length,
  unresolved,
};
await fs.writeFile(path.join(output, "help.zh-CN.json"), JSON.stringify(helpCatalog, null, 2), "utf8");

async function translateMarkdown(fileName) {
  const sourcePath = fileName === "whatsnew.md" ? path.join(install, fileName) : path.join(sourceDocs, fileName);
  const source = await fs.readFile(sourcePath, "utf8");
  const lines = source.split(/\r?\n/);
  let fenced = false;
  const records = [];
  const bodies = new Set();
  const tokenPattern = /(!?\[[^\]]*\]\([^)]+\)|`[^`]*`|https?:\/\/[^\s)]+|<[^>]+>|\{[^{}\r\n]+\})/g;

  function collectInline(body) {
    const parts = [];
    let cursor = 0;
    for (const match of body.matchAll(tokenPattern)) {
      const start = match.index ?? cursor;
      if (start > cursor) {
        parts.push({ kind: "text", value: body.slice(cursor, start) });
        bodies.add(body.slice(cursor, start));
      }
      const token = match[0];
      if (token.startsWith("[") && token.includes("](")) {
        const close = token.indexOf("](");
        const label = token.slice(1, close);
        parts.push({ kind: "raw", value: "[" });
        parts.push({ kind: "text", value: label });
        bodies.add(label);
        parts.push({ kind: "raw", value: token.slice(close) });
      } else {
        parts.push({ kind: "raw", value: token });
      }
      cursor = start + token.length;
    }
    if (cursor < body.length) {
      const value = body.slice(cursor);
      parts.push({ kind: "text", value });
      bodies.add(value);
    }
    return parts;
  }

  for (const line of lines) {
    if (line.trimStart().startsWith("```")) {
      fenced = !fenced;
      records.push({ line, parts: null });
      continue;
    }
    if (
      fenced ||
      !/[A-Za-z]{2,}/.test(line) ||
      /^\s*\|?(?:\s*:?-{2,}:?\s*\|)+\s*$/u.test(line)
    ) {
      records.push({ line, parts: null });
      continue;
    }
    const prefix = (line.match(/^\s*(?:#{1,6}\s+|[-*+]\s+|\d+\.\s+|>\s+)?/) ?? [""])[0];
    const body = line.slice(prefix.length);
    records.push({ line, prefix, parts: collectInline(body) });
  }
  const translated = new Map();
  await translateSet([...bodies].filter(value => value.length > 1 && /[A-Za-z]{2,}/.test(value)), translated, `document:${fileName}`);
  let result = records.map(record => record.parts === null
    ? record.line
    : record.prefix + record.parts.map(part =>
      part.kind === "raw" ? part.value : (translated.get(part.value) ?? part.value)
    ).join("")).join("\n");
  if (fileName === "whatsnew.md") {
    result = result
      .replace(/升级指南\]\(\s*[“"]?file:\/\/\.\/Resources\/Documentation\/guide\.html[”"]?\s*\)/g, "[升级指南](guide.zh-CN.html)")
      .replace(/升级指南\]\(\s*file:\/\/\.\/Resources\/Documentation\/guide\.html\s*\)/g, "[升级指南](guide.zh-CN.html)")
      .replace(/\bvoerview\b/gi, "概览");
  }
  return result;
}

await fs.mkdir(docsOutput, { recursive: true });
await Promise.all(["Construction.md", "PathEditor.md", "VectorEditor.md", "whatsnew.md"].map(async fileName => {
  try {
    const translated = await translateMarkdown(fileName);
    await fs.writeFile(path.join(docsOutput, fileName.replace(".md", ".zh-CN.md")), translated, "utf8");
  } catch {
    // Optional documentation is recorded in the coverage report if unavailable.
  }
}));

async function translateHtml(fileName) {
  const source = await fs.readFile(path.join(sourceDocs, fileName), "utf8");
  const parts = source.split(/(<[^>]+>)/g);
  const records = [];
  const texts = new Set();
  let blocked = false;
  for (const part of parts) {
    if (part.startsWith("<")) {
      const lower = part.toLowerCase();
      if (lower.startsWith("<script")) blocked = true;
      if (lower.startsWith("</script")) blocked = false;
      if (lower.startsWith("<style")) blocked = true;
      if (lower.startsWith("</style")) blocked = false;
      records.push({ part, text: null });
      continue;
    }
    if (blocked || !/[A-Za-z]{2,}/.test(part) || !part.trim()) {
      records.push({ part, text: null });
      continue;
    }
    const leading = part.match(/^\s*/)?.[0] ?? "";
    const trailing = part.match(/\s*$/)?.[0] ?? "";
    const text = part.slice(leading.length, part.length - trailing.length || undefined);
    records.push({ part, text, leading, trailing });
    texts.add(text);
  }
  const translated = new Map();
  await translateSet([...texts], translated, `document:${fileName}`);
  const html = records.map(record => record.text === null
    ? record.part
    : record.leading + (translated.get(record.text) ?? record.text) + record.trailing).join("");
  return localizeNodeHeadings(source, html, nodeEntries).replace('<html lang="en">', '<html lang="zh-CN">')
    .replace(/(aria-label|placeholder)="([^"]+)"/g, (full, attr, text) =>
      runtimeUi[text] ? `${attr}="${runtimeUi[text]}"` : full)
    .replace("No results. Try a node name or a broader term.", "未找到结果。请尝试节点名称或更宽泛的关键词。")
    .replace("(matches.length === 1 ? ' result' : ' results')", "' 条结果'")
    .replaceAll(">出口<", ">导出<").replaceAll("梅舍尔", "网格导出")
    .replaceAll("洪水填埋", "区域填充").replaceAll("法兹", "表面微扰")
    .replaceAll("罗克菲尔德", "岩石群").replaceAll("小玩意", "操纵器")
    .replaceAll("胡迪尼", "Houdini").replaceAll("哥白尼", "Copernicus")
    .replaceAll("Connections Explorer", "连接浏览器").replaceAll("财产区域", "属性区域")
    .replaceAll("面罩系统", "蒙版系统").replaceAll("8K 直播", "8K 实时预览");
}

try {
  await fs.writeFile(path.join(docsOutput, "guide.zh-CN.html"), await translateHtml("guide.html"), "utf8");
} catch (error) {
  throw new Error("Failed to generate upgrade guide", { cause: error });
}

const coverage = {
  version: "3.0.0.3000",
  helpSource: path.relative(root, helpPath).replaceAll("\\", "/"),
  help: helpCatalog.coverage,
  ui: {
    sourceCount: Object.keys(mergedUi).length,
    unresolvedCount: Object.entries(mergedUi)
      .filter(([source, target]) =>
        source === target &&
        /[A-Za-z]{2,}/.test(source) &&
        !/^(?:Gaea|GAEA|FLIR|CPU|GPU|RAM|API|[A-Z0-9_]+)$/.test(source)).length,
  },
  documents: (await fs.readdir(docsOutput)).sort(),
  generatedAt: new Date().toISOString(),
  machineTranslation: "Google Translate endpoint with existing Gaea 2 Chinese terminology reused first",
};
const isReservedEnglish = value =>
  /^[A-Z0-9_]+$/.test(value) ||
  /^(?:ACEScg|FloatRaw|FloatRaw32|HalfRaw|HalfRaw16|UshortRaw|UshortRaw16|GaeaRaw|LOD\d+|x\d+|O\dX\d|[A-Z]\dX\d[A-Z])$/.test(value);
const classifiedUnresolved = helpCatalog.coverage.unresolved.map(([source, target]) => ({
  source,
  target,
  reason: isReservedEnglish(source) ? "technical-identifier" : "ordinary-english",
}));
coverage.reservedEnglishCount = classifiedUnresolved.filter(item => item.reason === "technical-identifier").length;
coverage.ordinaryEnglishUnresolvedCount =
  classifiedUnresolved.filter(item => item.reason === "ordinary-english").length +
  coverage.ui.unresolvedCount;
coverage.allowedReservedEnglish = classifiedUnresolved
  .filter(item => item.reason === "technical-identifier")
  .map(item => item.source)
  .sort();
coverage.unresolved = classifiedUnresolved;
await fs.writeFile(path.join(output, "translation-coverage.json"), JSON.stringify(coverage, null, 2), "utf8");
const statusPath = path.join(output, "translation-status.json");
let status = {};
try {
  status = await readJson(statusPath);
} catch {
  status = {};
}
status.version = "3.0.0.3000";
status.sourceCount = Object.keys(mergedUi).length;
status.translatedCount = Object.entries(mergedUi).filter(([key, value]) => key !== value).length;
status.documentedNodeCount = help.length;
status.helpTermCount = helpCatalog.coverage.termCount;
status.helpDescriptionCount = helpCatalog.coverage.descriptionCount;
status.helpUnresolvedCount = helpCatalog.coverage.unresolvedCount;
status.helpOrdinaryEnglishUnresolvedCount = coverage.ordinaryEnglishUnresolvedCount;
status.coverageReport = "translation-coverage.json";
await fs.writeFile(statusPath, JSON.stringify(status, null, 2), "utf8");
console.log(JSON.stringify(coverage, null, 2));
