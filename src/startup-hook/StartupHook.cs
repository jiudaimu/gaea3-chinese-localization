using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

public static class StartupHook
{
    public static void Initialize()
    {
        Environment.SetEnvironmentVariable("DOTNET_STARTUP_HOOKS", null, EnvironmentVariableTarget.Process);
        if (!string.Equals(Path.GetFileName(Environment.ProcessPath), "Gaea.exe", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            Gaea3Localization.Initialize();
        }
        catch
        {
            // Localization must never prevent the vendor application from starting.
        }
    }
}

internal static partial class Gaea3Localization
{
    private static readonly string Root = Path.GetDirectoryName(typeof(Gaea3Localization).Assembly.Location)!;
    private static readonly string LogRoot = CreateLogRoot();
    private static readonly IReadOnlyDictionary<string, string> UiTranslations = LoadDictionary("ui.zh-CN.json");
    private static readonly NodeCatalog Nodes = LoadNodes();
    private static readonly HelpCatalog Help = LoadHelp();
    private static readonly HashSet<string> VisibleStrings = new(StringComparer.Ordinal);
    private static readonly HashSet<FrameworkElement> ObservedToolTips =
        new(ReferenceEqualityComparer<FrameworkElement>.Instance);
    private static readonly PropertyDescriptor? ToolTipDescriptor =
        TypeDescriptor.GetProperties(typeof(FrameworkElement))[nameof(FrameworkElement.ToolTip)];
    private static readonly bool Trace = Environment.GetEnvironmentVariable("GAEA_ZH_LOCAL_TRACE") == "1";
    [ThreadStatic]
    private static DispatcherTimer? Timer;

    private static string CreateLogRoot()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GaeaChinese",
            "Logs",
            Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        try
        {
            Directory.CreateDirectory(path);
        }
        catch
        {
        }

        return path;
    }

    internal static void Initialize()
    {
        EventManager.RegisterClassHandler(
            typeof(FrameworkElement),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnLoaded),
            true);
        EventManager.RegisterClassHandler(
            typeof(FrameworkElement),
            FrameworkElement.ToolTipOpeningEvent,
            new ToolTipEventHandler(OnToolTipOpening),
            true);
        EventManager.RegisterClassHandler(typeof(MenuItem), MenuItem.SubmenuOpenedEvent,
            new RoutedEventHandler(OnMenuOpened), true);
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent,
            new RoutedEventHandler(OnMenuOpened), true);
        EventManager.RegisterClassHandler(
            typeof(TextBox),
            TextBox.TextChangedEvent,
            new TextChangedEventHandler(OnTextChanged),
            true);

        WriteLog("startup-hook.loaded.txt",
            $"version=3.0.0.3000{Environment.NewLine}" +
            $"translations={UiTranslations.Count}{Environment.NewLine}" +
            $"nodes={Nodes.Nodes.Count}{Environment.NewLine}" +
            $"terms={Nodes.Terms.Count + Help.Terms.Count}{Environment.NewLine}" +
            $"helpDescriptions={Help.Descriptions.Count}");
    }

    private static void OnMenuOpened(object sender, RoutedEventArgs args)
    {
        if (sender is not ItemsControl menu || sender != args.OriginalSource) return;
        // Submenus live in separate presentation sources. Commands can populate
        // their headers after Loaded, including when a menu is opened again.
        menu.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                if (menu is MenuItem { IsSubmenuOpen: false } or ContextMenu { IsOpen: false }) return;
                var seen = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
                for (var i = 0; i < menu.Items.Count; i++)
                    if (menu.ItemContainerGenerator.ContainerFromIndex(i) is MenuItem item && item.IsLoaded)
                        TranslateTree(item, seen);
            }
            catch (Exception error) { WriteLog("menu-error.txt", error.GetType().Name); }
        }, DispatcherPriority.Loaded);
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        StartTimer(element.Dispatcher);
        try
        {
            TranslateElement(element);
            TranslateToolTip(element);
            ObserveToolTip(element);
            // Templates and data bindings may replace the initial string in their own Loaded handlers.
            if (element is TextBlock or AccessText or MenuItem)
                QueueLabelRefresh(element);
        }
        catch (Exception error)
        {
            WriteLog("control-error.txt", error.GetType().Name);
        }
    }

    [ThreadStatic] private static HashSet<FrameworkElement>? PendingLabels;

    private static void QueueLabelRefresh(FrameworkElement label)
    {
        if (PendingLabels != null)
        {
            PendingLabels.Add(label);
            return;
        }
        PendingLabels = new() { label };
        label.Dispatcher.InvokeAsync(() =>
        {
            var labels = PendingLabels;
            PendingLabels = null;
            if (labels == null) return;
            foreach (var item in labels)
            {
                if (!item.IsLoaded) continue;
                try { TranslateElement(item); }
                catch (Exception error) { WriteLog("label-error.txt", error.GetType().Name); }
            }
        }, DispatcherPriority.Loaded);
    }

    private static void OnToolTipOpening(object sender, ToolTipEventArgs args)
    {
        if (sender is FrameworkElement element)
        {
            TranslateToolTip(element);
            if (element.ToolTip is ToolTip toolTip)
            {
                TranslateTree(toolTip, new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance));
            }
        }
    }

    private static void ObserveToolTip(FrameworkElement element)
    {
        if (ToolTipDescriptor is null || !ObservedToolTips.Add(element))
        {
            return;
        }

        try
        {
            ToolTipDescriptor.AddValueChanged(element, OnToolTipChanged);
            element.Unloaded += OnObservedToolTipUnloaded;
        }
        catch
        {
            ObservedToolTips.Remove(element);
        }
    }

    private static void OnToolTipChanged(object? sender, EventArgs args)
    {
        if (sender is FrameworkElement element)
        {
            TranslateToolTip(element);
        }
    }

    private static void OnObservedToolTipUnloaded(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement element || !ObservedToolTips.Remove(element))
        {
            return;
        }

        try
        {
            ToolTipDescriptor?.RemoveValueChanged(element, OnToolTipChanged);
            element.Unloaded -= OnObservedToolTipUnloaded;
        }
        catch
        {
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs args)
    {
        if (sender is TextBox search && !search.IsReadOnly)
            QueueNodeSearch(search);
        if (sender is TextBox textBox && !textBox.IsKeyboardFocusWithin)
        {
            TranslateTextBox(textBox);
        }
    }

    private static void StartTimer(Dispatcher dispatcher)
    {
        if (Timer is not null)
        {
            return;
        }

        Timer = new DispatcherTimer(
            TimeSpan.FromSeconds(1),
            DispatcherPriority.ContextIdle,
            (_, _) => TranslateOpenWindows(),
            dispatcher);
        Timer.Start();
    }

    private static void TranslateOpenWindows()
    {
        try
        {
            LocalizeDialogs();
            LocalizeNativeToolTips();
            var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
            foreach (PresentationSource source in PresentationSource.CurrentSources)
            {
                if (source.CheckAccess() && source.RootVisual is Visual root)
                    TranslateTree(root, visited);
            }
        }
        catch
        {
        }
    }

    private delegate bool WindowCallback(IntPtr handle, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, IntPtr data);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr handle, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr handle, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SetWindowText(IntPtr handle, string text);

    private static string Caption(IntPtr handle)
    {
        var buffer = new StringBuilder(1024);
        GetWindowText(handle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private static string ClassName(IntPtr handle)
    {
        var buffer = new StringBuilder(256);
        GetClassName(handle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private static void LocalizeNativeToolTips()
    {
        // Gaea also hosts some node diagnostics in a native tooltip window.
        // Those windows bypass WPF's ToolTipOpening event, so inspect them
        // separately without touching the vendor binaries.
        EnumWindows((handle, _) =>
        {
            GetWindowThreadProcessId(handle, out var pid);
            if (pid != Environment.ProcessId)
            {
                return true;
            }

            var className = ClassName(handle);
            var title = Caption(handle);
            if (!className.Contains("tooltip", StringComparison.OrdinalIgnoreCase) &&
                !title.Contains("tooltip", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (TryTranslate(title, out var translatedTitle))
            {
                SetWindowText(handle, translatedTitle);
            }

            try
            {
                var root = AutomationElement.FromHandle(handle);
                foreach (AutomationElement child in root.FindAll(
                    TreeScope.Descendants,
                    System.Windows.Automation.Condition.TrueCondition))
                {
                    var name = child.Current.Name;
                    if (string.IsNullOrWhiteSpace(name) || !TryTranslate(name, out var translated))
                    {
                        continue;
                    }

                    var childHandle = child.Current.NativeWindowHandle;
                    if (childHandle != 0)
                    {
                        SetWindowText(new IntPtr(childHandle), translated);
                    }

                    TrySetAutomationText(child, translated);
                }
            }
            catch
            {
                // Tooltip windows are transient and can disappear mid-scan.
            }

            return true;
        }, IntPtr.Zero);
    }

    private static void LocalizeDialogs()
    {
        // Only replace known static labels in Gaea's own dialogs. Never click a choice.
        EnumWindows((handle, _) =>
        {
            GetWindowThreadProcessId(handle, out var pid);
            if (pid != Environment.ProcessId) return true;
            var title = Caption(handle);
            if (title is "Save Terrain" or "Open Terrain")
            {
                if (TryTranslate(title, out var fileTitle)) SetWindowText(handle, fileTitle);
                return true;
            }
            return true;
        }, IntPtr.Zero);
    }

    // Gaea renders task dialogs using WPF inlines, not native TaskDialog controls.
    // Keep the original layout, theme, focus and button actions intact.
    private static bool TranslateTaskDialog(FrameworkElement element)
    {
        if (Window.GetWindow(element) is not { } window || window.GetType().Name != "QTaskDialogWindow")
            return false;

        var save = window.Title is "Save terrain?" or "保存地形？";
        if (!save && window.Title is not ("CPU Performance Warning" or "CPU 性能警告"))
            return false;

        if (element is TextBlock block)
        {
            var target = (save, block.Name) switch
            {
                (true, "MainInstructionText") => "保存地形？",
                (true, "ContentText") => "当前地形有未保存的更改。继续前要保存吗？",
                (false, "MainInstructionText") => "CPU 性能警告",
                (false, "ContentText") => "Gaea 无法初始化优化的 JIT CPU 后端，已改用速度较慢的 AOT 后端。这可能会降低 CPU 计算性能，但不影响 GPU 加速。\n\n是否生成诊断日志，以便排查问题？",
                _ => null,
            };
            if (target is null) return false;
            if (block.Text != target) block.SetCurrentValue(TextBlock.TextProperty, target);
            return true;
        }
        if (save && element is AccessText access)
        {
            var caption = access.Text switch
            {
                "_Yes" or "Yes" or "_是" or "是" => "保存",
                "_No" or "No" or "_否" or "否" => "不保存",
                "_Cancel" or "Cancel" or "取消(_C)" => "取消",
                _ => null,
            };
            if (caption is not null) access.SetCurrentValue(AccessText.TextProperty, caption);
            return true;
        }
        return false;
    }

    private static void TrySetAutomationText(AutomationElement element, string text)
    {
        try
        {
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern) &&
                pattern is ValuePattern valuePattern &&
                !valuePattern.Current.IsReadOnly)
            {
                valuePattern.SetValue(text);
            }
        }
        catch
        {
        }
    }

    private static void TranslateTree(DependencyObject node, HashSet<DependencyObject> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        TranslateElement(node);
        if (node is FrameworkElement element)
        {
            TranslateToolTip(element);
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var index = 0; index < count; index++)
        {
            TranslateTree(VisualTreeHelper.GetChild(node, index), visited);
        }
    }

    private static void TranslateElement(DependencyObject element)
    {
        if (element is FrameworkElement { Name: "Browser" } browser) TranslateMigrationReport(browser);

        switch (element)
        {
            case Window window:
                if (TryTranslate(window.Title, out var titleTarget))
                {
                    window.SetCurrentValue(Window.TitleProperty, titleTarget);
                }
                break;
            case TextBlock textBlock:
                if (textBlock.Name is "MainInstructionText" or "ContentText" && TranslateTaskDialog(textBlock)) break;
                if (textBlock.Name != "txbFileName" || string.Equals(textBlock.Text, "Untitled", StringComparison.Ordinal))
                    TranslateTextBlock(textBlock);
                break;
            case AccessText accessText:
                if (!TranslateTaskDialog(accessText)) TranslateAccessText(accessText);
                break;
            case Label label when label.Content is string:
                TranslateContentControl(label);
                break;
            case ContentPresenter presenter when presenter.Content is string:
                TranslateContentPresenter(presenter);
                break;
            case Run run:
                TranslateRun(run);
                break;
            case ContentControl contentControl when contentControl.Content is string:
                TranslateContentControl(contentControl);
                break;
            case HeaderedContentControl headered when headered.Header is string:
                TranslateHeaderedContentControl(headered);
                break;
            case HeaderedItemsControl items when items.Header is string:
                TranslateHeaderedItemsControl(items);
                break;
            case TextBox textBox:
                TranslateTextBox(textBox);
                break;
        }
    }

    private static void TranslateTextBlock(TextBlock control)
    {
        if (TranslateNodeTitle(control)) return;
        // The two-line preview warning uses inlines and exposes an empty Text property.
        if (control.Parent is Border { Name: "DescendantAlert" } && string.IsNullOrEmpty(control.Text))
        {
            var warning = new TextRange(control.ContentStart, control.ContentEnd).Text;
            if (warning.Contains("LOCKED", StringComparison.Ordinal) &&
                UiTranslations.TryGetValue("This node is not a descendant of the LOCKED node.\nChanges will not show in the current preview.", out var message))
            {
                control.SetCurrentValue(TextBlock.TextProperty, message);
                return;
            }
        }
        if (TryTranslate(control.Text, out var target))
        {
            control.SetCurrentValue(TextBlock.TextProperty, target);
        }
        else if (string.IsNullOrEmpty(control.Text) && control.Inlines.Count > 0)
        {
            // Formatted instruction panels have separate Run elements, not visual children.
            foreach (var run in control.Inlines.OfType<Run>().ToArray())
                if (!System.Windows.Data.BindingOperations.IsDataBound(run, Run.TextProperty))
                    TranslateRun(run);
        }
        else
        {
            RecordVisible(control, nameof(TextBlock.Text), control.Text);
        }
    }

    private static void TranslateAccessText(AccessText control)
    {
        if (TryTranslate(control.Text, out var target))
        {
            control.SetCurrentValue(AccessText.TextProperty, target);
        }
        else
        {
            RecordVisible(control, nameof(AccessText.Text), control.Text);
        }
    }

    private static void TranslateRun(Run control)
    {
        if (TryTranslate(control.Text, out var target))
        {
            control.SetCurrentValue(Run.TextProperty, target);
        }
        else
        {
            RecordVisible(control, nameof(Run.Text), control.Text);
        }
    }

    private static void TranslateContentControl(ContentControl control)
    {
        // TVINode owns several bound labels that must remain tied to the node
        // model. Its runtime state badge is different. It is rendered as a
        // plain content string and can change after the initial tree walk, so
        // translate that small state vocabulary before honoring the TVINode
        // guard.
        if (control.Content is string state && IsNodeStateLabel(state) &&
            TryTranslate(state, out var stateTarget))
        {
            control.SetCurrentValue(ContentControl.ContentProperty, stateTarget);
            return;
        }
        if (IsLibraryButton(control) || control.GetType().Name == "TVINode") return;
        if (control.Content is string source && TryTranslate(source, out var target))
        {
            control.SetCurrentValue(ContentControl.ContentProperty, target);
        }
        else if (control.Content is string text)
        {
            RecordVisible(control, nameof(ContentControl.Content), text);
        }
    }

    private static void TranslateContentPresenter(ContentPresenter control)
    {
        if (control.Content is string state && IsNodeStateLabel(state) &&
            TryTranslate(state, out var stateTarget))
        {
            control.SetCurrentValue(ContentPresenter.ContentProperty, stateTarget);
            return;
        }
        if (control.TemplatedParent is ContentControl owner && IsLibraryButton(owner) ||
            control.Name == "PART_Header" && Ancestor(control, "TVINode") != null) return;
        if (control.Content is string source && TryTranslate(source, out var target))
        {
            control.SetCurrentValue(ContentPresenter.ContentProperty, target);
        }
        else if (control.Content is string text)
        {
            RecordVisible(control, nameof(ContentPresenter.Content), text);
        }
    }

    private static bool IsNodeStateLabel(string value) =>
        value.Trim() is "LOCKED" or "Built" or "Error" or "Preview Locked";

    private static void TranslateHeaderedContentControl(HeaderedContentControl control)
    {
        if (control.Header is string source && TryTranslate(source, out var target))
        {
            control.SetCurrentValue(HeaderedContentControl.HeaderProperty, target);
        }
    }

    private static void TranslateHeaderedItemsControl(HeaderedItemsControl control)
    {
        if (control.GetType().Name == "TVINode") return;
        if (control is MenuItem menu && menu.DataContext?.GetType().Name == "NodeMetadata" &&
            menu.Header is string name && NodeNames.TryGetValue(name, out var label))
        {
            menu.SetCurrentValue(HeaderedItemsControl.HeaderProperty, label);
            menu.MinWidth = Math.Max(menu.MinWidth, 300);
            return;
        }
        if (control.Header is string source && TryTranslate(source, out var target))
        {
            control.SetCurrentValue(HeaderedItemsControl.HeaderProperty, target);
        }
    }

    private static void TranslateTextBox(TextBox control)
    {
        if (control.IsReadOnly && !control.IsKeyboardFocusWithin && TryTranslate(control.Text, out var target))
        {
            control.SetCurrentValue(TextBox.TextProperty, target);
        }
    }

    private static void TranslateToolTip(FrameworkElement element)
    {
        if (TranslateNodeTip(element)) return;
        if (element.ToolTip is string source && TryTranslate(source, out var target))
        {
            element.SetCurrentValue(FrameworkElement.ToolTipProperty, target);
        }
        else if (element.ToolTip is ContentControl content && content.Content is string text &&
                 TryTranslate(text, out var contentTarget))
        {
            content.SetCurrentValue(ContentControl.ContentProperty, contentTarget);
        }
        else if (element.ToolTip is ToolTip { Content: TextBlock card })
        {
            TranslateTextBlock(card);
        }
        else if (element.ToolTip is ToolTip toolTip)
        {
            if (toolTip.Content is string tooltipText && TryTranslate(tooltipText, out var tooltipTarget))
            {
                toolTip.SetCurrentValue(ContentControl.ContentProperty, tooltipTarget);
            }
            else
            {
                TranslateTree(toolTip, new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance));
            }
        }
    }

    private static bool TryTranslate(string? source, out string target)
    {
        target = string.Empty;
        if (string.IsNullOrWhiteSpace(source) || source.Length < 2 || !source.Any(char.IsAsciiLetter))
        {
            return false;
        }

        if (TryTranslateAtomic(source, out target))
        {
            return target != source;
        }

        if (source.Contains('\n') || source.Contains('\r'))
        {
            var normalized = source.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            var lines = normalized.Split('\n');
            var changed = false;
            for (var index = 0; index < lines.Length; index++)
            {
                if (TryTranslateAtomic(lines[index], out var lineTarget))
                {
                    lines[index] = lineTarget;
                    changed = true;
                }
                else
                {
                    lines[index] = TranslateRuntimeLine(lines[index], ref changed);
                }
            }

            if (changed)
            {
                target = string.Join("\n", lines);
                RecordTranslated(source, target);
                return true;
            }
        }

        var runtimeTarget = source;
        var runtimeChanged = false;
        runtimeTarget = TranslateRuntimeLine(runtimeTarget, ref runtimeChanged);
        if (runtimeChanged)
        {
            target = runtimeTarget;
            RecordTranslated(source, target);
            return true;
        }

        RecordVisible(null, "unknown", source);
        return false;
    }

    private static bool TryTranslateAtomic(string source, out string target)
    {
        target = string.Empty;
        var trimmed = source.Trim();
        if (source.Length < 2 || trimmed.Length < 2) return false;
        if (source.Contains('\r') && UiTranslations.TryGetValue(source.ReplaceLineEndings("\n"), out var multiline))
        {
            target = multiline;
            return source != target;
        }
        if (trimmed.Length != source.Length && TryTranslateAtomic(trimmed, out var body))
        {
            target = source.Replace(trimmed, body, StringComparison.Ordinal);
            return target != source;
        }
        // Command tooltips are composed after loading, from a title and a separate description.
        var colon = source.IndexOf(':');
        if (colon > 1 && !source.Contains('\n') && !source.Contains('\r') &&
            UiTranslations.TryGetValue(source[..colon], out var caption))
        {
            var detail = source[(colon + 1)..].Trim();
            if (detail.Length == 0 || char.IsDigit(detail[0]) || UiTranslations.ContainsKey(detail))
            {
                target = detail.Length == 0 ? caption : caption + "：" +
                    (UiTranslations.TryGetValue(detail, out var explanation) ? explanation : detail);
                return target != source;
            }
        }
        if (UiTranslations.TryGetValue(source, out var uiTarget) && uiTarget is not null)
        {
            target = uiTarget;
            RecordTranslated(source, target);
            return target != source;
        }

        if (TryTranslateAccessKey(source, out var accessKeyTarget))
        {
            target = accessKeyTarget;
            RecordTranslated(source, target);
            return target != source;
        }

        if (Help.Descriptions.TryGetValue(source, out var descriptionTarget) && descriptionTarget is not null)
        {
            target = descriptionTarget;
            RecordTranslated(source, target);
            return target != source;
        }

        if (Help.Terms.TryGetValue(source, out var helpTermTarget) && helpTermTarget is not null)
        {
            target = helpTermTarget;
            RecordTranslated(source, target);
            return target != source;
        }

        if (Nodes.Terms.TryGetValue(source, out var nodeTermTarget) && nodeTermTarget is not null)
        {
            target = nodeTermTarget;
            RecordTranslated(source, target);
            return target != source;
        }

        if (source.Contains(" (", StringComparison.Ordinal) && source.EndsWith(')') &&
            !source.EndsWith(" (Required)", StringComparison.Ordinal) &&
            !source.EndsWith(" (Optional)", StringComparison.Ordinal))
        {
            var marker = source.LastIndexOf(" (", StringComparison.Ordinal);
            var name = source[..marker];
            var suffix = source[marker..];
            if (Nodes.Terms.TryGetValue(name, out var nameTarget))
            {
                target = $"{nameTarget}{suffix}";
                RecordTranslated(source, target);
                return true;
            }
        }

        if (TryTranslateDynamic(source, out target))
        {
            RecordTranslated(source, target);
            return target != source;
        }

        return false;
    }

    private static bool TryTranslateDynamic(string source, out string target)
    {
        target = string.Empty;
        var text = source.Trim();
        if (text.StartsWith("Monitor ", StringComparison.Ordinal))
        {
            var monitor = Regex.Match(text, @"^Monitor (\d+)( \(Primary\))?$");
            if (monitor.Success)
            {
                target = "显示器 " + monitor.Groups[1].Value + (monitor.Groups[2].Success ? "（主显示器）" : "");
                return true;
            }
        }
        if (text.StartsWith("Current region: ", StringComparison.Ordinal))
        {
            var region = text["Current region: ".Length..];
            target = "当前区域：" + (region == "Whole Terrain" ? "整个地形" : region);
            return true;
        }
        if (text.Contains(" | V: ", StringComparison.Ordinal) && text.Contains(" | F: ", StringComparison.Ordinal))
        {
            target = source.Replace("Quads", "四边形").Replace("Tris", "三角形")
                .Replace("Base: ", "基础网格：").Replace(" | V: ", " | 顶点：")
                .Replace(" | F: ", " | 面：").Replace(" | Tiles: ", " | 分块：")
                .Replace("UV origin: ", "UV 原点：").Replace("BottomLeft", "左下角")
                .Replace("TopLeft", "左上角").Replace("BottomRight", "右下角").Replace("TopRight", "右上角")
                .Replace(" (format conversion by MeshPort).", "（由 MeshPort 转换格式）。");
            return true;
        }
        if (text.StartsWith("Gaea 3.0 (3000) ", StringComparison.Ordinal) && !text.Contains(" - ", StringComparison.Ordinal)
            && UiTranslations.TryGetValue(text["Gaea 3.0 (3000) ".Length..], out var edition))
        {
            target = "Gaea 3.0 (3000) " + edition;
            return target != source;
        }
        if (text.StartsWith("Bake Selected (", StringComparison.OrdinalIgnoreCase))
        {
            var bake = Regex.Match(text, @"^Bake Selected \(([\d,]+) nodes?(?:, ([\d.,]+ [KMGT]?B))?\)$", RegexOptions.IgnoreCase);
            if (bake.Success)
            {
                var memory = bake.Groups[2].Success ? $"，{bake.Groups[2].Value}" : "";
                target = $"烘焙所选节点（{bake.Groups[1].Value} 个节点{memory}）";
                return true;
            }
        }
        if (text.StartsWith("Go to ", StringComparison.Ordinal) && text.EndsWith(" (Underlay / Height Reference)", StringComparison.Ordinal))
        {
            var name = text[6..^" (Underlay / Height Reference)".Length];
            target = $"转到{TranslateNodeLabel(name)}（底图／高度参考）";
            return true;
        }
        if (text.EndsWith(" (Required)", StringComparison.Ordinal) || text.EndsWith(" (Optional)", StringComparison.Ordinal))
        {
            var marker = text.LastIndexOf(" (", StringComparison.Ordinal);
            target = TranslatePort(text[..marker]) + (text[marker + 2] == 'R' ? "（必需）" : "（可选）");
            return true;
        }
        if (text.Contains("-bit (.", StringComparison.Ordinal))
        {
            var format = Regex.Match(text, @"^([A-Za-z0-9 ]+) (\d+)-bit (\(\.[a-zA-Z0-9]+\))$");
            if (format.Success)
            {
                var label = format.Groups[1].Value;
                target = $"{UiTranslations.GetValueOrDefault(label, label)} {format.Groups[2].Value} 位 {format.Groups[3].Value}";
                return true;
            }
        }

        var outputSize = Regex.Match(
            source.Trim(),
            @"^Output\s+size\s+will\s+be:\s*(?<size>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (outputSize.Success)
        {
            target = $"输出尺寸将为：{outputSize.Groups["size"].Value.Trim()}";
            return true;
        }

        var treeCount = Regex.Match(
            source.Trim(),
            @"^(?<count>[\d,]+)\s+trees\s+at\s+every\s+resolution\.$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (treeCount.Success)
        {
            target = $"每个分辨率下有 {treeCount.Groups["count"].Value} 棵树。";
            return true;
        }

        // Node hover cards are assembled at runtime. They may contain both the
        // summary fields and one or more dynamic validation/error lines.
        var normalized = source.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var inlineSummary = Regex.Match(
            normalized,
            @"^\s*Name\s*:\s*(?<name>.*?)\s+Type\s*:\s*(?<type>.*?)\s+State\s*:\s*(?<state>.*?)\s+Build\s+Time\s*:\s*(?<time>[^\n]*?)(?<tail>\s+(?:The|Required)\s+port\b.*)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        if (inlineSummary.Success)
        {
            var translatedSummary = new[]
            {
                $"名称：{TranslateInstanceName(inlineSummary.Groups["name"].Value.Trim(), inlineSummary.Groups["type"].Value.Trim())}",
                $"类型：{TranslateNodeLabel(inlineSummary.Groups["type"].Value.Trim())}",
                $"状态：{TranslateStatusLabel(inlineSummary.Groups["state"].Value.Trim())}",
                $"构建用时：{TranslateDurationLabel(inlineSummary.Groups["time"].Value.Trim())}",
            };
            var tail = inlineSummary.Groups["tail"].Value.Trim();
            if (tail.Length > 0)
            {
                foreach (var warning in tail.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    translatedSummary = translatedSummary
                        .Append(TryTranslateAtomic(warning, out var result) ? result : warning)
                        .ToArray();
                }
            }

            target = string.Join("\n", translatedSummary);
            return true;
        }

        var lines = normalized.Split('\n');
        var translatedLines = new string[lines.Length];
        var changed = false;
        var recognizedSummary = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            var match = Regex.Match(line, @"^\s*Name\s*:\s*(?<value>.*?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                var typeLine = Regex.Match(normalized, @"(?im)^\s*Type\s*:\s*(?<type>.+)$");
                translatedLines[index] = $"名称：{TranslateInstanceName(match.Groups["value"].Value.Trim(), typeLine.Groups["type"].Value.Trim())}";
                recognizedSummary = true;
                changed = true;
                continue;
            }

            match = Regex.Match(line, @"^\s*Type\s*:\s*(?<value>.*?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                translatedLines[index] = $"类型：{TranslateNodeLabel(match.Groups["value"].Value.Trim())}";
                recognizedSummary = true;
                changed = true;
                continue;
            }

            match = Regex.Match(line, @"^\s*(?:(?:State|Status)\s*:|状态(?:：|\s))\s*(?<value>.*?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                var status = match.Groups["value"].Value.Trim();
                if (status.StartsWith("Error ", StringComparison.Ordinal) &&
                    TryTranslateAtomic(status[6..], out var detail))
                    translatedLines[index] = $"状态：错误。{detail}";
                else
                    translatedLines[index] = $"状态：{TranslateStatusLabel(status)}";
                recognizedSummary = true;
                changed = true;
                continue;
            }

            match = Regex.Match(line, @"^\s*(?:Build\s+Time\s*:|构建用时：)\s*(?<value>.*?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                translatedLines[index] = $"构建用时：{TranslateDurationLabel(match.Groups["value"].Value.Trim())}";
                recognizedSummary = true;
                changed = true;
                continue;
            }

            match = Regex.Match(
                line,
                @"^\s*(?:The port (?<port>[^.]+) is required and is|Required port \[(?<port>[^\]]+)\]) not connected\.?\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                translatedLines[index] = $"必需端口“{TranslatePort(match.Groups["port"].Value)}”尚未连接。";
                changed = true;
                continue;
            }

            if (recognizedSummary && UiTranslations.TryGetValue(line.Trim(), out var message) &&
                !string.Equals(message, line.Trim(), StringComparison.Ordinal))
            {
                translatedLines[index] = message;
                changed = true;
                continue;
            }
            translatedLines[index] = TranslateRuntimeLine(line, ref changed);
        }

        if (recognizedSummary || changed)
        {
            target = string.Join("\n", translatedLines);
            return true;
        }

        var duration = Regex.Match(
            source.Trim(),
            @"^(?<value>\d+(?:\.\d+)?)\s+(?<unit>milliseconds?|ms|seconds?|s|minutes?|m|hours?|h)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (duration.Success)
        {
            target = TranslateDurationLabel(source.Trim());
            return true;
        }

        if (string.Equals(source.Trim(), "Built", StringComparison.OrdinalIgnoreCase))
        {
            target = "已构建";
            return true;
        }
        if (string.Equals(source.Trim(), "Error", StringComparison.OrdinalIgnoreCase))
        {
            target = "错误";
            return true;
        }
        if (string.Equals(source.Trim(), "Preview Locked", StringComparison.OrdinalIgnoreCase))
        {
            target = "预览已锁定";
            return true;
        }

        return false;
    }

    private static string TranslatePort(string name)
    {
        var key = name.Trim();
        if (key == "Guide") return "引导";
        return UiTranslations.GetValueOrDefault(key) ?? Help.Terms.GetValueOrDefault(key)
            ?? Nodes.Terms.GetValueOrDefault(key) ?? key;
    }

    private static string TranslateNodeLabel(string value)
    {
        return NodeNames.GetValueOrDefault(value, value);
    }

    private static string TranslateStatusLabel(string value) =>
        value.Trim() switch
        {
            "Built" => "已构建",
            "Error" => "错误",
            "Preview Locked" => "预览已锁定",
            "Baked | Cached" => "已烘焙 | 已缓存",
            _ => UiTranslations.TryGetValue(value.Trim(), out var translated) ? translated : value
        };

    private static string TranslateDurationLabel(string value)
    {
        var match = Regex.Match(
            value.Trim(),
            @"^(?<number>\d+(?:\.\d+)?)\s*(?<unit>milliseconds?|ms|seconds?|s|minutes?|m|hours?|h)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return value;
        }

        var unit = match.Groups["unit"].Value.ToLowerInvariant() switch
        {
            "ms" or "millisecond" or "milliseconds" => "毫秒",
            "s" or "second" or "seconds" => "秒",
            "m" or "minute" or "minutes" => "分钟",
            "h" or "hour" or "hours" => "小时",
            _ => match.Groups["unit"].Value
        };
        return $"{match.Groups["number"].Value} {unit}";
    }

    private static string TranslateRuntimeLine(string source, ref bool changed)
    {
        var target = source;
        foreach (var replacement in RuntimeReplacements)
        {
            if (!target.Contains(replacement.Source, StringComparison.Ordinal)) continue;
            target = target.Replace(replacement.Source, replacement.Target, StringComparison.Ordinal);
            changed = true;
        }
        return target;
    }

    private static readonly (string Source, string Target)[] RuntimeReplacements =
        {
            ("Name:", "名称："),
            ("Type:", "类型："),
            ("State:", "状态："),
            ("Build Time:", "构建用时："),
            ("Welcome to Gaea 3.0", "欢迎使用 Gaea 3.0"),
            ("Please wait, initializing...", "请稍候，正在初始化..."),
            ("Getting Nvidia Driver versions...", "正在获取 NVIDIA 驱动程序版本..."),
            ("Matching minimum version...", "正在匹配最低版本..."),
            ("匹配ing minimum version...", "正在匹配最低版本..."),
            ("Version passed!", "版本检查通过！"),
            ("版本 passed!", "版本检查通过！"),
            ("All devices enabled for Compute. You can edit them anytime in Options.", "所有设备均已启用计算。你可以随时在“选项”中编辑。"),
            ("全部 devices enabled for Compute. You can edit them anytime in Options.", "所有设备均已启用计算。你可以随时在“选项”中编辑。"),
            ("Creating NVidia profiles...", "正在创建 NVIDIA 配置文件..."),
            ("Evaluating devices...", "正在评估设备..."),
            ("Untitled", "未命名"),
            ("Setup", "设置"),
            ("Native ready.", "原生后端已就绪。"),
            ("The optimized Native CPU backend could not be activated. Gaea is using a fallback implementation, which may reduce CPU performance.", "无法启用优化的原生 CPU 后端。Gaea 正在使用回退实现，可能会降低 CPU 性能。"),
        };

    private static bool TryTranslateAccessKey(string source, out string target)
    {
        target = string.Empty;
        if (!IsAccessKeyCandidate(source))
        {
            return false;
        }

        var plainSource = source.Replace("_", string.Empty, StringComparison.Ordinal);
        if (!UiTranslations.TryGetValue(plainSource, out var plainTarget) ||
            string.IsNullOrWhiteSpace(plainTarget))
        {
            return false;
        }

        target = RestoreAccessKey(source, plainTarget);
        return true;
    }

    private static bool IsAccessKeyCandidate(string source)
    {
        if (!source.Contains('_', StringComparison.Ordinal) ||
            source.Contains('\\', StringComparison.Ordinal) ||
            source.Contains('/', StringComparison.Ordinal) ||
            source.Contains("://", StringComparison.Ordinal) ||
            source.Contains('{', StringComparison.Ordinal) ||
            source.Contains('%', StringComparison.Ordinal))
        {
            return false;
        }

        var plain = source.Replace("_", string.Empty, StringComparison.Ordinal).Trim();
        return plain.Length > 1 && plain.Any(char.IsLetter);
    }

    private static string RestoreAccessKey(string source, string translated)
    {
        var cleanTarget = translated.Replace("_", string.Empty, StringComparison.Ordinal);
        if (cleanTarget.Length == 0)
        {
            return translated;
        }

        var markerIndex = source.IndexOf('_');
        var visibleIndex = source[..markerIndex].Count(ch => ch != '_');
        var contentPositions = cleanTarget
            .Select((ch, index) => (ch, index))
            .Where(item => char.IsLetterOrDigit(item.ch) || (item.ch >= '\u3400' && item.ch <= '\u9FFF'))
            .Select(item => item.index)
            .ToArray();
        var insertionIndex = contentPositions.Length == 0
            ? 0
            : contentPositions[Math.Min(Math.Max(visibleIndex, 0), contentPositions.Length - 1)];
        return cleanTarget.Insert(insertionIndex, "_");
    }

    private static IReadOnlyDictionary<string, string> LoadDictionary(string fileName)
    {
        try
        {
            var path = Path.Combine(Root, fileName);
            var dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(path, Encoding.UTF8));
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (dictionary is not null)
            {
                foreach (var entry in dictionary)
                {
                    if (!result.ContainsKey(entry.Key))
                    {
                        result[entry.Key] = entry.Value;
                    }
                }
            }

            return result;
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static NodeCatalog LoadNodes()
    {
        try
        {
            var path = Path.Combine(Root, "nodes.zh-CN.json");
            var value = JsonSerializer.Deserialize<NodeCatalog>(File.ReadAllText(path, Encoding.UTF8));
            return value ?? new NodeCatalog();
        }
        catch
        {
            return new NodeCatalog();
        }
    }

    private static HelpCatalog LoadHelp()
    {
        try
        {
            var path = Path.Combine(Root, "help.zh-CN.json");
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            };
            var value = JsonSerializer.Deserialize<HelpCatalog>(
                File.ReadAllText(path, Encoding.UTF8),
                options);
            if (value is null)
            {
                return new HelpCatalog();
            }

            value.Terms = ToCaseInsensitive(value.Terms);
            value.Descriptions = ToCaseInsensitive(value.Descriptions);
            return value;
        }
        catch
        {
            return new HelpCatalog();
        }
    }

    private static Dictionary<string, string> ToCaseInsensitive(
        Dictionary<string, string>? source)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (source is null)
        {
            return result;
        }

        foreach (var entry in source)
        {
            if (!result.ContainsKey(entry.Key))
            {
                result[entry.Key] = entry.Value;
            }
        }

        return result;
    }

    private static void RecordTranslated(string source, string target)
    {
        if (!Trace || source == target) return;
        try
        {
            var line = $"{Escape(source)}\t{Escape(target)}{Environment.NewLine}";
            File.AppendAllText(Path.Combine(LogRoot, "translated.tsv"), line, Encoding.UTF8);
        }
        catch
        {
        }
    }

    private static void RecordVisible(DependencyObject? control, string property, string? source)
    {
        if (!Trace || string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        try
        {
            var type = control?.GetType().FullName ?? "runtime";
            var key = $"{type}\t{property}\t{Escape(source)}";
            lock (VisibleStrings)
            {
                if (!VisibleStrings.Add(key))
                {
                    return;
                }
            }

            File.AppendAllText(Path.Combine(LogRoot, "visible.tsv"), key + Environment.NewLine, Encoding.UTF8);
        }
        catch
        {
        }
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\")
            .Replace("\t", "\\t")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n");

    private static void WriteLog(string name, string content)
    {
        try
        {
            File.WriteAllText(Path.Combine(LogRoot, name), content + Environment.NewLine, Encoding.UTF8);
        }
        catch
        {
        }
    }

    private sealed class NodeCatalog
    {
        public Dictionary<string, NodeTranslation> Nodes { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> Terms { get; set; } = new(StringComparer.Ordinal);
    }

    private sealed class HelpCatalog
    {
        public Dictionary<string, string> Terms { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> Descriptions { get; set; } = new(StringComparer.Ordinal);
    }

    private sealed class NodeTranslation
    {
        public string DisplayName { get; set; } = string.Empty;
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<DependencyObject>
    {
        internal static readonly ReferenceEqualityComparer Instance = new();
        public bool Equals(DependencyObject? x, DependencyObject? y) => ReferenceEquals(x, y);
        public int GetHashCode(DependencyObject obj) => RuntimeHelpers.GetHashCode(obj);
    }

    private sealed class ReferenceEqualityComparer<T> : IEqualityComparer<T>
        where T : class
    {
        internal static readonly ReferenceEqualityComparer<T> Instance = new();
        public bool Equals(T? x, T? y) => ReferenceEquals(x, y);
        public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
