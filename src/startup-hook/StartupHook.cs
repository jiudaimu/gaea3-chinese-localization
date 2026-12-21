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
using System.Windows.Interop;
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
    private const uint TaskDialogSetElementText = 0x0400 + 108;
    private const int TaskDialogContent = 0;
    private const int TaskDialogMainInstruction = 3;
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
    private static readonly Dictionary<string, Window> DialogOverlays =
        new(StringComparer.Ordinal);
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
        }
        catch (Exception error)
        {
            WriteLog("control-error.txt", error.GetType().Name);
        }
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
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, WindowCallback callback, IntPtr data);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr handle, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr handle, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SetWindowText(IntPtr handle, string text);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageW(
        IntPtr handle, uint message, IntPtr parameter, string text);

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
        var activeOverlays = new HashSet<string>(StringComparer.Ordinal);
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
            if (title is not ("CPU Performance Warning" or "CPU 性能警告" or "Save terrain?" or "保存地形？"))
                return true;
            if (TryTranslate(title, out var translated)) SetWindowText(handle, translated);
            if (title is "CPU Performance Warning" or "CPU 性能警告")
            {
                try
                {
                    var root = AutomationElement.FromHandle(handle);
                    var instruction = root.FindFirst(
                        TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.AutomationIdProperty, "MainInstruction"))?.Current.Name;
                    var content = root.FindFirst(
                        TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.AutomationIdProperty, "ContentText"))?.Current.Name;
                    SetTaskDialogElement(handle, TaskDialogMainInstruction, instruction ?? "CPU Performance Warning");
                    SetTaskDialogElement(handle, TaskDialogContent, content ??
                        "Gaea could not initialize the optimized JIT CPU backend and is using the slower AOT fallback instead. This may reduce CPU computation performance, but does not affect GPU acceleration. Would you like to generate a diagnostics log to help us investigate the issue?");
                    CreateDialogOverlay(handle, "MainInstructionText", "CPU 性能警告", activeOverlays, bold: true);
                    CreateDialogOverlay(handle, "ContentText",
                        "Gaea 无法初始化优化的 JIT CPU 后端，已改用速度较慢的 AOT 后端。这可能会降低 CPU 计算性能，但不影响 GPU 加速。\n\n是否生成诊断日志，以便排查问题？",
                        activeOverlays);
                }
                catch
                {
                    SetTaskDialogElement(handle, TaskDialogMainInstruction, "CPU Performance Warning");
                }
            }
            else if (title is "Save terrain?" or "保存地形？")
            {
                try
                {
                    var root = AutomationElement.FromHandle(handle);
                    var instruction = root.FindFirst(
                        TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.AutomationIdProperty, "MainInstruction"))?.Current.Name;
                    var content = root.FindFirst(
                        TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.AutomationIdProperty, "ContentText"))?.Current.Name;
                    SetTaskDialogElement(handle, TaskDialogMainInstruction, instruction ?? "Save terrain?");
                    SetTaskDialogElement(handle, TaskDialogContent, content ??
                        "There are unsaved changes in the current terrain. Do you want to save the current terrain before proceeding?");
                    CreateDialogOverlay(handle, "MainInstructionText", "保存地形？", activeOverlays, bold: true);
                    CreateDialogOverlay(handle, "ContentText",
                        "当前地形存在未保存的更改。是否在继续前保存当前地形？",
                        activeOverlays);
                }
                catch
                {
                    SetTaskDialogElement(handle, TaskDialogMainInstruction, "Save terrain?");
                }
            }
            EnumChildWindows(handle, (child, _) =>
            {
                var key = Caption(child).Replace("&", "").Replace("\r", " ").Replace("\n", " ");
                while (key.Contains("  ")) key = key.Replace("  ", " ");
                if (key is "Yes" or "_Yes" or "No" or "_No" or "Cancel" or "_Cancel")
                    key = key.TrimStart('_');
                if (TryTranslate(key, out var text)) SetWindowText(child, text);
                return true;
            }, IntPtr.Zero);
            try
            {
                var root = AutomationElement.FromHandle(handle);
                foreach (AutomationElement child in root.FindAll(
                    TreeScope.Descendants,
                    System.Windows.Automation.Condition.TrueCondition))
                {
                    var name = child.Current.Name;
                    var childHandle = child.Current.NativeWindowHandle;
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var clean = name.TrimStart('_');
                    if (TryTranslate(clean, out var text) && childHandle != 0)
                        SetWindowText(new IntPtr(childHandle), text);
                    if (TryTranslate(clean, out var automationText))
                    {
                        TrySetAutomationText(child, automationText);
                    }
                    if (childHandle != 0)
                    {
                        // TaskDialog text is often materialized after the first pass.
                        // Re-apply the translated value to every native child that exposes it.
                        if (title is "CPU Performance Warning" or "CPU 性能警告")
                        {
                            if (clean.StartsWith("Gaea could not initialize the optimized JIT CPU backend", StringComparison.Ordinal))
                                SetWindowText(new IntPtr(childHandle),
                                    "Gaea 无法初始化优化的 JIT CPU 后端，已改用速度较慢的 AOT 后端。这可能会降低 CPU 计算性能，但不影响 GPU 加速。\r\n\r\n是否生成诊断日志，以便排查问题？");
                            else if (clean == "CPU Performance Warning")
                                SetWindowText(new IntPtr(childHandle), "CPU 性能警告");
                        }
                        else if (title is "Save terrain?" or "保存地形？")
                        {
                            if (clean.StartsWith("There are unsaved changes in the current terrain.", StringComparison.Ordinal))
                                SetWindowText(new IntPtr(childHandle),
                                    "当前地形存在未保存的更改。是否在继续前保存当前地形？");
                            else if (clean == "Save terrain?")
                                SetWindowText(new IntPtr(childHandle), "保存地形？");
                        }
                    }
                }
            }
            catch
            {
            }
            return true;
        }, IntPtr.Zero);

        foreach (var stale in DialogOverlays.Keys.Where(key => !activeOverlays.Contains(key)).ToArray())
        {
            try
            {
                DialogOverlays[stale].Close();
            }
            catch
            {
            }
            DialogOverlays.Remove(stale);
        }
    }

    private static void CreateDialogOverlay(
        IntPtr dialog,
        string automationId,
        string text,
        HashSet<string> active,
        bool bold = false)
    {
        try
        {
            var root = AutomationElement.FromHandle(dialog);
            var element = root.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, automationId));
            if (element is null)
            {
                return;
            }

            var bounds = element.Current.BoundingRectangle;
            if (bounds.Width < 4 || bounds.Height < 4 || double.IsInfinity(bounds.Left))
            {
                return;
            }

            var key = $"{dialog.ToInt64():X}:{automationId}";
            active.Add(key);
            if (!DialogOverlays.TryGetValue(key, out var overlay))
            {
                var textBlock = new TextBlock
                {
                    Text = text,
                    Foreground = Brushes.Black,
                    Background = Brushes.White,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = bold ? 16 : 14,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                    Padding = new Thickness(0),
                    Margin = new Thickness(0),
                };
                overlay = new Window
                {
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    Topmost = true,
                    Background = Brushes.White,
                    AllowsTransparency = false,
                    IsHitTestVisible = false,
                    Content = textBlock,
                };
                new WindowInteropHelper(overlay).Owner = dialog;
                DialogOverlays[key] = overlay;
                overlay.Show();
            }

            overlay.Left = bounds.Left;
            overlay.Top = bounds.Top;
            overlay.Width = bounds.Width;
            overlay.Height = bounds.Height;
            if (overlay.Content is TextBlock block)
            {
                block.Text = text;
            }
        }
        catch
        {
        }
    }

    private static void SetTaskDialogElement(IntPtr window, int element, string source)
    {
        if (TryTranslate(source, out var translated))
        {
            SendMessageW(window, TaskDialogSetElementText, (IntPtr)element, translated);
            try
            {
                var root = AutomationElement.FromHandle(window);
                foreach (AutomationElement child in root.FindAll(
                    TreeScope.Descendants,
                    System.Windows.Automation.Condition.TrueCondition))
                {
                    if (string.Equals(child.Current.Name, source, StringComparison.Ordinal))
                    {
                        TrySetAutomationText(child, translated);
                    }
                }
            }
            catch
            {
            }
        }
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
        switch (element)
        {
            case Window window:
                if (TryTranslate(window.Title, out var titleTarget))
                {
                    window.SetCurrentValue(Window.TitleProperty, titleTarget);
                }
                break;
            case TextBlock textBlock:
                if (textBlock.Name != "txbFileName" || string.Equals(textBlock.Text, "Untitled", StringComparison.Ordinal))
                    TranslateTextBlock(textBlock);
                break;
            case AccessText accessText:
                TranslateAccessText(accessText);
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
        if (TryTranslate(control.Text, out var target))
        {
            control.SetCurrentValue(TextBlock.TextProperty, target);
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
        if (trimmed.Length != source.Length && TryTranslateAtomic(trimmed, out var body))
        {
            target = source.Replace(trimmed, body, StringComparison.Ordinal);
            return target != source;
        }
        // Command tooltips are composed after loading, from a title and a separate description.
        var colon = source.IndexOf(':');
        if (colon > 1 && UiTranslations.TryGetValue(source[..colon], out var caption))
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

        if (source.Contains(" (", StringComparison.Ordinal) && source.EndsWith(')'))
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
                var port = Regex.Match(
                    tail,
                    @"^(?:The\s+port\s+(?<port>[^.]+)\s+is\s+required\s+and\s+is|Required port \[(?<port>[^\]]+)\])\s+not\s+connected\.?$",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (port.Success)
                {
                    translatedSummary = translatedSummary
                        .Append($"端口 {port.Groups["port"].Value.Trim()} 为必需项，但尚未连接。")
                        .ToArray();
                }
                else
                {
                    var tailChanged = false;
                    translatedSummary = translatedSummary
                        .Append(TranslateRuntimeLine(tail, ref tailChanged))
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

            match = Regex.Match(line, @"^\s*State\s*:\s*(?<value>.*?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                translatedLines[index] = $"状态：{TranslateStatusLabel(match.Groups["value"].Value.Trim())}";
                recognizedSummary = true;
                changed = true;
                continue;
            }

            match = Regex.Match(line, @"^\s*Build\s+Time\s*:\s*(?<value>.*?)\s*$",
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
                @"^\s*The port (?<port>[^.]+) is required and is not connected\.?\s*$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                translatedLines[index] = $"端口 {match.Groups["port"].Value.Trim()} 为必需项，但尚未连接。";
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

        var statusLine = Regex.Match(
            source,
            @"^(?<prefix>.*?)(?:Status:\s*)?(?<status>Built|Error|Preview Locked)(?<suffix>.*)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (statusLine.Success && !string.Equals(statusLine.Groups["status"].Value, source, StringComparison.OrdinalIgnoreCase))
        {
            var translatedStatus = TranslateStatusLabel(statusLine.Groups["status"].Value);
            target = statusLine.Groups["prefix"].Value + translatedStatus + statusLine.Groups["suffix"].Value;
            return target != source;
        }

        return false;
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
