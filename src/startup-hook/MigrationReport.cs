using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

internal static partial class Gaea3Localization
{
    private static readonly ConditionalWeakTable<FrameworkElement, object> ReportViews = new();
    private static readonly Lazy<string> MigrationReportScript = new(BuildMigrationReportScript);

    private static async void TranslateMigrationReport(FrameworkElement element)
    {
        if (!element.IsVisible || element.GetType().FullName != "Microsoft.Web.WebView2.Wpf.WebView2" ||
            Window.GetWindow(element)?.GetType().Name != "MigrationReportWindow" ||
            ReportViews.TryGetValue(element, out _)) return;

        try
        {
            // Use the WebView shipped by Gaea. The idle scan retries while the document loads.
            var core = element.GetType().GetProperty("CoreWebView2")?.GetValue(element);
            var execute = core?.GetType().GetMethod("ExecuteScriptAsync", new[] { typeof(string) });
            if (execute is null) return;
            ReportViews.Add(element, new object());
            if (execute.Invoke(core, new object[] { MigrationReportScript.Value }) is not Task<string> task ||
                await task != "true") ReportViews.Remove(element);
        }
        catch (Exception error)
        {
            ReportViews.Remove(element);
            WriteLog("migration-report-error.txt", error.GetBaseException().GetType().Name);
        }
    }

    private static string BuildMigrationReportScript()
    {
        var names = new Dictionary<string, string>(NodeNames, StringComparer.Ordinal);
        foreach (var (id, legacy) in LegacyLabels) names[id] = legacy.Label;
        var phrases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["GAEA / PROJECT COMPATIBILITY"] = "GAEA / 项目兼容性",
            ["Migration report"] = "迁移报告",
            ["Source version"] = "源版本",
            ["Changes"] = "变更",
            ["Migrated"] = "已迁移",
            ["Added"] = "已添加",
            ["Removed"] = "已移除",
            ["Review items"] = "待检查",
            ["Review required"] = "需要检查",
            ["Requires attention"] = "需要注意的变更",
            ["Some data or connections could not be carried forward exactly. Review the affected nodes before building or saving the project."] =
                "部分数据或连接未能完整迁移。请在构建或保存项目之前检查受影响的节点。",
            ["Data recovered"] = "数据已恢复",
            ["Unsupported data retained in node recovery metadata."] = "不支持的数据已保留在节点的恢复元数据中。",
            ["Dummy nodes"] = "占位节点",
            ["No reported issues requiring attention"] = "未发现需要处理的问题",
            ["Recorded compatibility changes are listed below. This is not a guarantee of identical terrain output."] =
                "下方列出了兼容性变更。迁移后的地形效果可能与原版有所不同。",
            ["Select a node name to locate it in the matching open terrain."] =
                "点击节点名称，可在当前地形中定位该节点。",
            ["Search report"] = "搜索报告",
            ["Clear"] = "清除",
            ["All"] = "全部",
            ["Needs attention"] = "需要注意",
            ["Other changes"] = "其他变更",
            ["Node"] = "节点",
            ["Action"] = "操作",
            ["Details"] = "详细信息",
            ["Properties updated"] = "属性已更新",
            ["Dummies"] = "占位节点",
            ["Node migrated"] = "节点已迁移",
            ["Port added"] = "已添加端口",
            ["Port removed"] = "已移除端口",
            ["Port renamed"] = "端口已重命名",
            ["Node added"] = "已添加节点",
            ["Node removed"] = "已移除节点",
            ["No matching entries. Try a different search or filter."] = "没有匹配项，请尝试其他关键词或筛选条件。",
            ["Gaea · Project migration report"] = "Gaea · 项目迁移报告",
        };

        return $$"""
        (() => {
          const main = document.querySelector('main');
          if (!main || document.readyState === 'loading') return false;
          const heading = main.querySelector('header h1')?.textContent.trim();
          if (heading === '迁移报告') return true;
          if (heading !== 'Migration report') return false;
          const phrases = {{JsonSerializer.Serialize(phrases)}};
          const names = {{JsonSerializer.Serialize(names)}};
          const ports = {{JsonSerializer.Serialize(new[] { "In", "Out", "Input2", "Guide", "Base", "Reference",
            "Precipitation", "Texture", "Height", "Custom", "Boundary", "WaterDepth", "Mask", "Color",
            "Flow", "Depth", "Slope", "Normal", "SnowMap", "MeltMap" }.ToDictionary(key => key, TranslatePort))}};
          const properties = { Mechanism: '机制', Mode: '模式', Strata: '地层', Type: '类型',
                               LibraryItem: '库项目', Rough: '粗糙度', CLUT: '颜色查找表', Style: '样式' };
          const lookup = (map, key) => Object.hasOwn(map, key) ? map[key] : key;
          // Replace only direct text nodes. Leave icons, links, filenames, IDs and JSON intact.
          function localize(el, translate) {
            for (const node of el.childNodes) {
              if (node.nodeType !== Node.TEXT_NODE) continue;
              const key = node.data.trim();
              if (!key) continue;
              const value = translate(key);
              if (value !== key) node.data = node.data.replace(key, () => value);
            }
          }
          const rows = [...main.querySelectorAll('tr[data-item]')];
          const originals = rows.map(row => row.textContent);
          for (const el of main.querySelectorAll('header h1, .eyebrow, header .muted, .metric span, .notice strong, .notice p, p.muted, .search-label, #tools button, h2, th, .tag, #empty, footer')) {
            localize(el, key => lookup(phrases, key).replace(/^Source version\b/, '源版本'));
          }
          for (const el of main.querySelectorAll('.node-name')) localize(el, key => lookup(names, key));
          for (const el of main.querySelectorAll('td.description')) {
            const action = el.closest('tr').querySelector('.tag')?.textContent.trim();
            localize(el, key => {
              if (action === '节点已迁移') return lookup(names, key);
              if (action === '属性已更新' && /^\w+(, \w+)*$/.test(key))
                return key.split(', ').map(p => lookup(properties, p)).join('、');
              const port = key.match(/^(Added new|Removed) (In|Out) port '(.+)'\.$/);
              if (port) return `${port[1] === 'Removed' ? '移除' : '新增'}${port[2] === 'In' ? '输入' : '输出'}端口“${lookup(ports, port[3])}”。`;
              return lookup(phrases, key);
            });
          }
          document.documentElement.lang = 'zh-CN';
          main.querySelector('.filter-row')?.setAttribute('aria-label', '筛选报告');
          const search = main.querySelector('#search');
          const results = main.querySelector('#results');
          if (!search || !results) return true;
          search.placeholder = '节点、ID、端口、操作或 JSON…';
          // Gaea cached English rows before the translation. Supplement its filter with Chinese matches.
          const index = rows.map((row, i) => (originals[i] + ' ' + row.textContent).toLowerCase());
          const update = () => {
            const terms = search.value.trim().toLowerCase().split(/\s+/);
            const filter = main.querySelector('[data-filter][aria-pressed=true]')?.dataset.filter || 'all';
            let count = 0;
            rows.forEach((row, i) => {
              const category = filter === 'all' || (filter === 'attention' ? row.dataset.attention === 'true' : row.dataset.kind === filter);
              row.hidden = !category || !terms.every(t => index[i].includes(t));
              if (!row.hidden) count++;
            });
            for (const section of main.querySelectorAll('[data-section]')) section.hidden = !section.querySelector('[data-item]:not([hidden])');
            const empty = main.querySelector('#empty');
            if (empty) empty.hidden = count > 0;
            results.textContent = `显示 ${count} 项，共 ${rows.length} 项`;
          };
          search.addEventListener('input', update);
          for (const button of main.querySelectorAll('#clear, [data-filter]')) button.addEventListener('click', update);
          update();
          return true;
        })();
        """;
    }
}
