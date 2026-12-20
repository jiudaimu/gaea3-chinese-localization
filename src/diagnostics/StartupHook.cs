using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

public static class StartupHook
{
    public static void Initialize()
    {
        Environment.SetEnvironmentVariable("DOTNET_STARTUP_HOOKS", null, EnvironmentVariableTarget.Process);
        if (!string.Equals(Path.GetFileName(Environment.ProcessPath), "Diagnostics.exe", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            DiagnosticsLocalization.Initialize();
        }
        catch
        {
            // The vendor diagnostics tool must remain usable if localization fails.
        }
    }
}

internal static class DiagnosticsLocalization
{
    private static readonly string Root = Path.GetDirectoryName(typeof(DiagnosticsLocalization).Assembly.Location)!;
    private static readonly IReadOnlyDictionary<string, string> Translations = LoadTranslations();

    internal static void Initialize()
    {
        Application.Idle += (_, _) =>
        {
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                TranslateControl(form);
            }
        };
    }

    private static void TranslateControl(Control control)
    {
        if (Translations.TryGetValue(control.Text, out var target) &&
            control is not TextBoxBase)
        {
            control.Text = target;
        }

        foreach (Control child in control.Controls)
        {
            TranslateControl(child);
        }
    }

    private static IReadOnlyDictionary<string, string> LoadTranslations()
    {
        try
        {
            var path = Path.Combine(Root, "diagnostics.zh-CN.json");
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
}
