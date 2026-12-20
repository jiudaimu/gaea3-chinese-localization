using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

public static class StartupHook
{
    public static void Initialize()
    {
        Environment.SetEnvironmentVariable("DOTNET_STARTUP_HOOKS", null, EnvironmentVariableTarget.Process);
        if (!string.Equals(
                Path.GetFileName(Environment.ProcessPath),
                "Gaea.exe",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GaeaChinese",
                "Gaea3Probe",
                Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(root);
            WriteAssemblyInventory(root);
            WriteResourceInventory(root);
            EventManager.RegisterClassHandler(
                typeof(FrameworkElement),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler((sender, _) => ScheduleTreeCapture(sender, root)),
                true);
            WriteText(root, "loaded.txt", DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture));
        }
        catch
        {
            // A probe must never prevent the vendor application from starting.
        }
    }

    private static void WriteAssemblyInventory(string root)
    {
        var lines = new List<string>();
        foreach (var name in new[] { "Gaea", "Gaea.Nodes", "Gaea.Engine", "Diagnostics" })
        {
            try
            {
                var assembly = Assembly.Load(name);
                lines.Add($"[{assembly.GetName().Name}] {assembly.FullName}");
                foreach (var resource in assembly.GetManifestResourceNames().OrderBy(value => value, StringComparer.Ordinal))
                {
                    lines.Add($"RESOURCE\t{resource}");
                }
            }
            catch (Exception error)
            {
                lines.Add($"[{name}] ERROR\t{error.GetType().Name}\t{error.Message}");
            }
        }

        WriteText(root, "assemblies.txt", string.Join(Environment.NewLine, lines));
    }

    private static void WriteResourceInventory(string root)
    {
        var lines = new List<string>();
        foreach (var name in new[] { "Gaea", "Gaea.Nodes", "Gaea.Engine" })
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.Load(name);
            }
            catch (Exception error)
            {
                lines.Add($"[{name}] ERROR\t{error.GetType().Name}\t{error.Message}");
                continue;
            }

            foreach (var resourceName in assembly.GetManifestResourceNames()
                         .Where(value => value.EndsWith(".resources", StringComparison.Ordinal))
                         .OrderBy(value => value, StringComparer.Ordinal))
            {
                var baseName = resourceName[..^".resources".Length];
                try
                {
                    var manager = new ResourceManager(baseName, assembly);
                    var set = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false);
                    if (set is null)
                    {
                        lines.Add($"[{name}] {resourceName}\tEMPTY");
                        continue;
                    }

                    var entries = new List<(string Key, string Value)>();
                    foreach (DictionaryEntry item in set)
                    {
                        entries.Add((
                            item.Key?.ToString() ?? string.Empty,
                            item.Value?.ToString() ?? string.Empty));
                    }

                    foreach (var entry in entries.OrderBy(item => item.Key, StringComparer.Ordinal))
                    {
                        lines.Add($"[{name}] {resourceName}\t{Escape(entry.Key)}\t{Escape(entry.Value)}");
                    }
                }
                catch (Exception error)
                {
                    lines.Add($"[{name}] {resourceName}\tERROR\t{error.GetType().Name}\t{error.Message}");
                }
            }
        }

        WriteText(root, "resources.tsv", string.Join(Environment.NewLine, lines));
    }

    private static void ScheduleTreeCapture(object? sender, string root)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.Dispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            () => CaptureVisibleTree(root));
    }

    private static void CaptureVisibleTree(string root)
    {
        try
        {
            var lines = new HashSet<string>(StringComparer.Ordinal);
            if (Application.Current is not null)
            {
                foreach (Window window in Application.Current.Windows)
                {
                    Walk(window, lines);
                }
            }

            foreach (PresentationSource source in PresentationSource.CurrentSources)
            {
                if (source.RootVisual is DependencyObject visual)
                {
                    Walk(visual, lines);
                }
            }

            var path = Path.Combine(root, "visible.tsv");
            File.WriteAllLines(path, lines.OrderBy(value => value, StringComparer.Ordinal), Encoding.UTF8);
        }
        catch
        {
        }
    }

    private static void Walk(DependencyObject node, HashSet<string> lines)
    {
        switch (node)
        {
            case TextBlock textBlock when !string.IsNullOrWhiteSpace(textBlock.Text):
                lines.Add($"{node.GetType().FullName}\tText\t{Escape(textBlock.Text)}");
                break;
            case TextBox textBox when !string.IsNullOrWhiteSpace(textBox.Text):
                lines.Add($"{node.GetType().FullName}\tText\t{Escape(textBox.Text)}");
                break;
            case ContentControl contentControl when contentControl.Content is string text &&
                                                     !string.IsNullOrWhiteSpace(text):
                lines.Add($"{node.GetType().FullName}\tContent\t{Escape(text)}");
                break;
            case Run run when !string.IsNullOrWhiteSpace(run.Text):
                lines.Add($"{node.GetType().FullName}\tRun\t{Escape(run.Text)}");
                break;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var index = 0; index < count; index++)
        {
            Walk(VisualTreeHelper.GetChild(node, index), lines);
        }
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\")
            .Replace("\t", "\\t")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n");

    private static void WriteText(string root, string name, string content) =>
        File.WriteAllText(Path.Combine(root, name), content + Environment.NewLine, Encoding.UTF8);
}
