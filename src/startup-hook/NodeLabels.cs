using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

internal static partial class Gaea3Localization
{
    // Help.json and the actual toolbox in build 3000 use two different spellings.
    private static readonly Lazy<Dictionary<string, string>> Names = new(() =>
    {
        var names = Nodes!.Nodes.ToDictionary(x => x.Key, x => x.Value.DisplayName, StringComparer.Ordinal);
        foreach (var (id, doc) in new[] { ("FlowMap", "Flow"), ("MathX", "Math") })
            if (names.TryGetValue(doc, out var label)) names[id] = label;
        return names;
    });
    private static Dictionary<string, string> NodeNames => Names.Value;
    // A migrated graph can keep its old default name even after the node type changes.
    // Keep legacy labels out of the list of nodes available for creation.
    private static readonly Dictionary<string, (string Type, string Label)> LegacyLabels = new(StringComparer.Ordinal)
    {
        ["SatMap"] = ("Colorize", "卫星贴图（SatMap）"),
        ["RadialGradient"] = ("Gradient", "径向渐变（RadialGradient）"),
        ["Thermal2"] = ("Thermal", "热侵蚀（Thermal2）"),
    };

    private static object? BuildTreeNode(FrameworkElement row)
    {
        // TVINode.Node points at the graph visual; its DataContext holds the model.
        var visual = Property(row, "Node") as FrameworkElement;
        return visual?.DataContext;
    }

    private static readonly Brush Secondary = CreateSecondaryBrush();
    private static Brush CreateSecondaryBrush()
    {
        var brush = new SolidColorBrush(Color.FromRgb(172, 178, 184));
        brush.Freeze();
        return brush;
    }

    private static FrameworkElement? Ancestor(DependencyObject element, string type)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is FrameworkElement f && f.GetType().Name == type) return f;
        return null;
    }

    private static bool IsLibraryButton(ContentControl control) => control is Button { Tag: string id } &&
        NodeNames.ContainsKey(id) && VisualTreeHelper.GetParent(control) is UniformGrid &&
        Ancestor(control, "ToolboxPanel") != null;

    private static string TranslateInstanceName(string name, string type) =>
        name == type || TranslateNodeLabel(name) == TranslateNodeLabel(type) ? TranslateNodeLabel(type) : name;

    private static void SizeLibrary(UniformGrid grid)
    {
        if (grid.ActualWidth <= 0) return;
        int columns = Math.Max(1, (int)(grid.ActualWidth / 128));
        if (grid.Columns != columns) grid.SetCurrentValue(UniformGrid.ColumnsProperty, columns);
    }

    private static void LibraryResized(object sender, SizeChangedEventArgs e) => SizeLibrary((UniformGrid)sender);

    private const double GraphTitleWidth = 155;
    private static bool IsGraphTitle(TextBlock text) =>
        text.Name is "PART_MainContent" or "PART_Name2";

    private sealed class TitleLayoutState
    {
        public string Label = string.Empty;
        public double Width;
        public double FontSize;
        public double EnglishSize;
        public bool GraphTitle;
    }

    private static readonly ConditionalWeakTable<TextBlock, TitleLayoutState> TitleLayouts = new();

    private static FrameworkElement? FindNodeCard(TextBlock title)
    {
        FrameworkElement? fallback = null;
        for (var parent = VisualTreeHelper.GetParent(title); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not FrameworkElement element) continue;
            var typeName = element.GetType().Name;
            if (typeName.Contains("Node", StringComparison.OrdinalIgnoreCase) ||
                element.Name.Contains("Node", StringComparison.OrdinalIgnoreCase))
                return element;
            if (fallback == null && element is Border && element.ActualWidth >= 170 && element.ActualHeight >= 60)
                fallback = element;
        }
        return fallback;
    }

    private static double FitEnglishSize(
        string english,
        double width,
        double preferredSize,
        Func<string, double, double> measure)
    {
        var size = Math.Max(9, preferredSize);
        while (size > 9 && measure(english, size) > width - 6)
            size -= 0.5;
        return size;
    }

    private static void EnsureGraphTitleLayout(
        TextBlock text,
        string label,
        double width,
        double englishSize,
        double chineseSize)
    {
        var lineHeight = Math.Max(chineseSize * 1.2, englishSize * 1.35);
        text.VerticalAlignment = VerticalAlignment.Top;
        text.TextWrapping = TextWrapping.NoWrap;
        text.TextTrimming = TextTrimming.None;
        text.Margin = new Thickness(50, 5, 25, 0);
        text.MinHeight = lineHeight * 2 + 2;

        var card = FindNodeCard(text);
        if (card != null)
        {
            // Keep the two-line title above the port row when a vendor
            // template gives a newly-created node a short fixed height.
            var requiredHeight = lineHeight * 2 + chineseSize * 1.25 + 24;
            if (card.MinHeight < requiredHeight)
                card.MinHeight = requiredHeight;
        }

        var state = TitleLayouts.GetOrCreateValue(text);
        state.Label = label;
        state.Width = width;
        state.FontSize = chineseSize;
        state.EnglishSize = englishSize;
        state.GraphTitle = true;
    }

    private static bool TranslateNodeTitle(TextBlock text)
    {
        // Shortcodes such as "ao" and "min" are input, even when they match a dictionary key.
        if (text.DataContext?.GetType().Name == "ShortcodeRow")
        {
            var column = BindingOperations.GetBinding(text, TextBlock.TextProperty)?.Path?.Path;
            if (column is "DefaultCode" or "Code") return true;
            if (column == "Name" && Property(text.DataContext, "Name") is string original &&
                NodeNames.TryGetValue(original, out var bilingual))
            {
                if (text.Text != bilingual) text.SetCurrentValue(TextBlock.TextProperty, bilingual);
                return true;
            }
        }
        string? id = null;
        object? instance = null;
        double width = double.PositiveInfinity;
        bool graph = IsGraphTitle(text);
        if (graph && text.DataContext != null)
        {
            instance = text.DataContext;
            id = instance.GetType().Name;
            width = GraphTitleWidth;
        }
        else if (text.Name == "mnuText" && Ancestor(text,"MenuItem")?.Name == "mnuFamily")
        {
            id = text.Text switch { "Flow (FlowMap)" => "Flow", "Math (MathX)" => "Math", _ => text.Text };
            if (!NodeNames.ContainsKey(id)) return true;
        }
        else if (text.DataContext?.GetType().Name == "FoundItem" && VisualTreeHelper.GetParent(text) is DockPanel panel &&
                 panel.Children[^1] == text)
        {
            var item = text.DataContext;
            var kind = Property(item,"Type")?.ToString();
            if (kind == "ExistingNodes") id = Property(Property(item,"Metadata"),"Name") as string;
            else if (kind == "Nodes") id = Property(item,"Name") as string;
            else return false;
            if (Ancestor(text,"MenuItem") is MenuItem menu) menu.MinWidth = 320;
            width = 190;
        }
        else if (text.DataContext is string && VisualTreeHelper.GetParent(text) is ContentPresenter presenter)
        {
            if (presenter.TemplatedParent is Button button && IsLibraryButton(button))
            {
                var grid = (UniformGrid)VisualTreeHelper.GetParent(button);
                if (grid.Children[0] == button)
                {
                    grid.SizeChanged -= LibraryResized;
                    grid.SizeChanged += LibraryResized;
                    SizeLibrary(grid);
                }
                id = button.Content as string;
                width = Math.Max(50, grid.ActualWidth / Math.Max(1,grid.Columns) - 14);
            }
            else if (presenter.Name == "PART_Header" && Ancestor(text,"TVINode") is { } row)
            {
                instance = BuildTreeNode(row);
                id = instance?.GetType().Name;
            }
            else return false;
        }
        else return false;

        if (id == null) return true;
        // After a rename the rendered runs may still contain the old bilingual label.
        // Always take the instance name from the model, never write back to it.
        var source = Property(instance, "Name") as string ?? text.Text;
        if (instance != null && source != id && (id, source) is not (("FlowMap","Flow") or ("MathX","Math")))
        {
            if (LegacyLabels.TryGetValue(source, out var legacy) && legacy.Type == id)
                id = source;
            else
            {
                if (text.Text != source) text.SetCurrentValue(TextBlock.TextProperty, source);
                return true;
            }
        }
        if (!NodeNames.TryGetValue(id, out var label) && LegacyLabels.TryGetValue(id, out var old))
            label = old.Label;
        if (label == null) return true;
        var current = text.Text.ReplaceLineEndings("");
        if (instance == null && text.Text != id && current != label &&
            !(text.Name == "mnuText" && text.Text is "Flow (FlowMap)" or "Math (MathX)")) return true;
        if (text.MaxWidth != width) text.MaxWidth = width;
        var split = label.LastIndexOf('（');
        if (split < 1) return true;
        var chinese = label[..split];
        var english = label[split..];
        var face = new Typeface(text.FontFamily,text.FontStyle,text.FontWeight,text.FontStretch);
        double Measure(string s, double em) => new FormattedText(s, CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, face, em, Secondary, VisualTreeHelper.GetDpi(text).PixelsPerDip).WidthIncludingTrailingWhitespace;
        var graphTitle = IsGraphTitle(text);
        var size = FitEnglishSize(english, width, text.FontSize - 2, Measure);
        var layout = TitleLayouts.GetOrCreateValue(text);
        if (current == label && text.Inlines.Count >= 2 &&
            layout.Label == label && layout.Width == width && layout.FontSize == text.FontSize &&
            layout.EnglishSize == size && layout.GraphTitle == graphTitle)
        {
            if (graphTitle)
                EnsureGraphTitleLayout(text, label, width, size, text.FontSize);
            return true;
        }

        LayoutWidths.GetOrCreateValue(text).Value = width;
        bool wrap = Measure(chinese, text.FontSize) + Measure(english, size) + 3 > width;
        if (graphTitle)
            EnsureGraphTitleLayout(text, label, width, size, text.FontSize);
        else
        {
            if (IsGraphTitle(text)) text.Margin = new Thickness(50, wrap ? 5 : 14, 25, 0);
            text.TextTrimming = TextTrimming.None;
            text.TextWrapping = TextWrapping.Wrap;
            layout.Label = label;
            layout.Width = width;
            layout.FontSize = text.FontSize;
            layout.EnglishSize = size;
            layout.GraphTitle = false;
        }
        text.Inlines.Clear();
        text.Inlines.Add(new Run(chinese));
        if (graphTitle || wrap) text.Inlines.Add(new LineBreak());
        text.Inlines.Add(new Run(english) { FontSize = size, Foreground = Secondary, FontWeight = FontWeights.Normal });
        return true;
    }

    private static readonly ConditionalWeakTable<TextBlock, StrongBox<double>> LayoutWidths = new();
    private static bool TranslateNodeTip(FrameworkElement element)
    {
        if (element is TextBlock {Name: "PART_MainContent" or "PART_Name2"} title &&
            element.ToolTip is string name && title.DataContext is { } node)
        {
            if (NodeNames.TryGetValue(name, out var display) && display == TranslateNodeLabel(node.GetType().Name))
                title.SetCurrentValue(FrameworkElement.ToolTipProperty,display);
            return true;
        }
        if (element.ToolTip is not ToolTip tip) return false;
        var block = tip.Content as TextBlock;
        var summary = tip.Content as string ?? block?.Text;
        if (block?.Name == "PART_TooltipText" && string.IsNullOrEmpty(summary))
            summary = new TextRange(block.ContentStart, block.ContentEnd).Text;
        if (summary != null && summary.TrimStart().StartsWith("Name:",StringComparison.Ordinal) &&
            summary.Contains("Type:") && TryTranslateDynamic(summary,out var translated))
        {
            var card = block ?? new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 420, FontSize = tip.FontSize };
            card.Inlines.Clear();
            foreach (var line in translated.Split('\n'))
            {
                if (card.Inlines.Count > 0) card.Inlines.Add(new LineBreak());
                var split = line.LastIndexOf('（');
                if (split > 0 && (line.StartsWith("类型：") || line.StartsWith("名称：")) && NodeNames.ContainsValue(line[3..]))
                {
                    card.Inlines.Add(new Run(line[..split]));
                    card.Inlines.Add(new Run(line[split..]) { FontSize = tip.FontSize - 1, Foreground = Secondary });
                }
                else card.Inlines.Add(new Run(line));
            }
            if (block == null) tip.SetCurrentValue(ContentControl.ContentProperty,card);
            return true;
        }
        return false;
    }

    private const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static object? Property(object? obj, string name) => obj?.GetType().GetProperty(name,InstanceMembers)?.GetValue(obj);
}
