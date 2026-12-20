using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var root = AppContext.BaseDirectory;
        var diagnostics = args.FirstOrDefault() == "--diagnostics";
        if (diagnostics)
        {
            args = args.Skip(1).ToArray();
        }
        var english = args.FirstOrDefault() == "--english";
        var verify = args.FirstOrDefault() == "--verify-localization";
        var forwarded = english ? args.Skip(1) : args.AsEnumerable();
        var errors = Verify(root);

        if (verify)
        {
            if (args.Length != 2)
            {
                return 2;
            }

            File.WriteAllText(
                args[1],
                JsonSerializer.Serialize(
                    new { compatible = errors.Count == 0, errors },
                    new JsonSerializerOptions { WriteIndented = true }));
            return errors.Count == 0 ? 0 : 1;
        }

        var exe = Path.Combine(root, diagnostics ? "Diagnostics.exe" : "Gaea.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show(
                $"未找到 {(diagnostics ? "Diagnostics.exe" : "Gaea.exe")}。请将启动器放在 Gaea 3 安装目录。",
                "Gaea 3 中文启动器",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }

        if (!english && errors.Count > 0)
        {
            MessageBox.Show(
                "当前版本或汉化文件与已验收版本不匹配，本次将以英文启动。\n\n" +
                string.Join("\n", errors) +
                "\n\n请使用适配当前版本的汉化包。",
                "Gaea 3 汉化兼容性提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        try
        {
            var start = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                WorkingDirectory = root,
            };
            start.Environment.Remove("DOTNET_STARTUP_HOOKS");
            if (!english && errors.Count == 0)
            {
                start.Environment["DOTNET_STARTUP_HOOKS"] = Path.Combine(
                    root,
                    "Localization",
                    diagnostics
                        ? "Gaea3.Diagnostics.Localization.dll"
                        : "Gaea3.Localization.StartupHook.dll");
            }

            foreach (var arg in forwarded)
            {
                start.ArgumentList.Add(arg);
            }

            Process.Start(start);
            return 0;
        }
        catch (Exception error)
        {
            MessageBox.Show(
                "Gaea 3 启动失败：\n" + error.Message,
                "Gaea 3 中文启动器",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 3;
        }
    }

    private static List<string> Verify(string root)
    {
        var errors = new List<string>();
        try
        {
            var manifestPath = Path.Combine(root, "Localization", "compatibility.json");
            var manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(
                               File.ReadAllText(manifestPath))
                           ?? throw new InvalidDataException("兼容性清单为空。");
            var required = new[]
            {
                "Gaea.exe",
                "Gaea.dll",
                "Gaea.Engine.dll",
                "Gaea.Nodes.dll",
                "Gaea.runtimeconfig.json",
                "Localization/Gaea3.Localization.StartupHook.dll",
                "Localization/ui.zh-CN.json",
                "Localization/nodes.zh-CN.json",
                "Diagnostics.exe",
                "Diagnostics.dll",
                "Diagnostics.runtimeconfig.json",
                "Localization/Gaea3.Diagnostics.Localization.dll",
                "Localization/diagnostics.zh-CN.json",
            };
            if (required.Any(key => !manifest.ContainsKey(key)))
            {
                throw new InvalidDataException("兼容性清单缺少必要文件。");
            }

            foreach (var (relative, expected) in manifest)
            {
                var path = Path.GetFullPath(Path.Combine(root, relative));
                var rootPrefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) +
                                 Path.DirectorySeparatorChar;
                if (!path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("兼容性清单路径无效。");
                }

                if (!File.Exists(path))
                {
                    errors.Add("缺少文件：" + relative);
                    continue;
                }

                using var stream = File.OpenRead(path);
                var actual = Convert.ToHexString(SHA256.HashData(stream));
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add("文件已变更：" + relative);
                }
            }
        }
        catch (Exception error)
        {
            errors.Add("无法验证汉化兼容性：" + error.Message);
        }

        return errors;
    }
}
