using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

public sealed class NodeCard : Border { }

internal static class Program
{
    private static Type BuildNodeType(string id)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("NodeLayoutModels"),
            AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("Models")
            .DefineType(id, TypeAttributes.Public | TypeAttributes.Class);
        var field = type.DefineField(
            "_name",
            typeof(string),
            FieldAttributes.Private | FieldAttributes.InitOnly);
        var ctor = type.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            Type.EmptyTypes);
        var il = ctor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldstr, id);
        il.Emit(OpCodes.Stfld, field);
        il.Emit(OpCodes.Ret);

        var property = type.DefineProperty(
            "Name",
            PropertyAttributes.None,
            typeof(string),
            Type.EmptyTypes);
        var getter = type.DefineMethod(
            "get_Name",
            MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig,
            typeof(string),
            Type.EmptyTypes);
        il = getter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, field);
        il.Emit(OpCodes.Ret);
        property.SetGetMethod(getter);
        return type.CreateType()!;
    }

    [STAThread]
    private static void Main()
    {
        var hook = Assembly.LoadFrom(
            Path.Combine(AppContext.BaseDirectory, "Gaea3.Localization.StartupHook.dll"));
        var translator = hook.GetType("Gaea3Localization")!.GetMethod(
            "TranslateNodeTitle",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        using var doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nodes.zh-CN.json")));
        var ids = doc.RootElement.GetProperty("Nodes")
            .EnumerateObject()
            .Select(x => x.Name)
            .ToArray();

        var app = new Application();
        var panel = new StackPanel();
        var cases = new List<(NodeCard Card, TextBlock Title, string Id, string Template)>();
        foreach (var id in ids)
        {
            foreach (var template in new[] { "PART_MainContent", "PART_Name2" })
            {
                var card = new NodeCard
                {
                    Width = 260,
                    Height = 100,
                    Margin = new Thickness(2),
                };
                var grid = new Grid();
                var title = new TextBlock
                {
                    Name = template,
                    FontSize = 24,
                    DataContext = Activator.CreateInstance(BuildNodeType(id)),
                };
                grid.Children.Add(title);
                card.Child = grid;
                panel.Children.Add(card);
                cases.Add((card, title, id, template));
            }
        }

        var window = new Window
        {
            Width = 400,
            Height = 800,
            Content = new ScrollViewer { Content = panel },
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
        };
        window.Loaded += (_, _) =>
        {
            window.UpdateLayout();
            var failures = new List<string>();
            foreach (var item in cases)
            {
                try
                {
                    translator.Invoke(null, new object[] { item.Title });
                }
                catch (Exception error)
                {
                    failures.Add(
                        $"{item.Id}/{item.Template}: invoke {error.GetBaseException().GetType().Name}");
                    continue;
                }

                item.Card.UpdateLayout();
                var lineBreaks = item.Title.Inlines.OfType<LineBreak>().Count();
                if (item.Title.TextWrapping != TextWrapping.NoWrap || lineBreaks != 1)
                    failures.Add(
                        $"{item.Id}/{item.Template}: wrapping={item.Title.TextWrapping}, breaks={lineBreaks}");
                if (item.Title.MinHeight <= 0 || item.Card.MinHeight < item.Title.MinHeight)
                    failures.Add(
                        $"{item.Id}/{item.Template}: titleMin={item.Title.MinHeight:0.##}, cardMin={item.Card.MinHeight:0.##}");
                var englishRun = item.Title.Inlines.OfType<Run>().Last();
                var typeface = new Typeface(
                    item.Title.FontFamily,
                    item.Title.FontStyle,
                    item.Title.FontWeight,
                    item.Title.FontStretch);
                var englishWidth = new FormattedText(
                    englishRun.Text,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    englishRun.FontSize,
                    Brushes.White,
                    VisualTreeHelper.GetDpi(item.Title).PixelsPerDip)
                    .WidthIncludingTrailingWhitespace;
                if (englishWidth > item.Title.MaxWidth - 6)
                    failures.Add(
                        $"{item.Id}/{item.Template}: englishWidth={englishWidth:0.##}, maxWidth={item.Title.MaxWidth:0.##}");
                if (item.Title.ActualHeight > item.Card.ActualHeight + 0.1)
                    failures.Add(
                        $"{item.Id}/{item.Template}: title={item.Title.ActualHeight:0.##}, card={item.Card.ActualHeight:0.##}");
            }

            Console.WriteLine($"nodes={cases.Count}; failures={failures.Count}");
            foreach (var failure in failures.Take(20))
                Console.WriteLine(failure);
            app.Shutdown(failures.Count == 0 ? 0 : 1);
        };
        app.Run(window);
    }
}
