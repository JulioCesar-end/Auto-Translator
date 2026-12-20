using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace AutoTranslator.Gui;

internal sealed record LanguageChoice(string Code, string Label);

internal static partial class LanguageChoices
{
    private static readonly LanguageChoice Auto = new("auto", "Detectar idioma");
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Dictionary<string, string> PortugueseNames = LoadPortugueseNames();
    private static readonly LanguageChoice[] Variants =
    [
        new("pt-BR", "Português (Brasil)"),
        new("pt-PT", "Português (Portugal)"),
        new("zh-Hans", "Chinês (simplificado)"),
        new("zh-Hant", "Chinês (tradicional)"),
    ];

    private static readonly LanguageChoice[] Choices = CultureInfo
        .GetCultures(CultureTypes.NeutralCultures | CultureTypes.SpecificCultures)
        .Select(culture => culture.Name.Split('-')[0])
        .Where(code => code is not ("pt" or "zh") && LanguageTag().IsMatch(code))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(code => new LanguageChoice(code, PortugueseLabel(code)))
        .Concat(Variants)
        .OrderBy(choice => choice.Label, StringComparer.Create(Portuguese, ignoreCase: true))
        .ToArray();

    private static Dictionary<string, string> LoadPortugueseNames()
    {
        using var data = typeof(LanguageChoices).Assembly.GetManifestResourceStream("LanguageNames.pt-BR.json")
            ?? throw new InvalidDataException("O catálogo de idiomas em português não foi incluído.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(data)
            ?? throw new InvalidDataException("O catálogo de idiomas em português está vazio.");
    }

    private static string PortugueseLabel(string code)
    {
        var name = PortugueseNames.TryGetValue(code, out var localized)
            ? localized
            : CultureInfo.GetCultureInfo(code).NativeName;
        return char.ToUpper(name[0], Portuguese) + name[1..];
    }

    public static void Initialize(ComboBox picker, bool allowAuto = false)
    {
        picker.ItemsSource = allowAuto ? Choices.Prepend(Auto).ToArray() : Choices;
        string previousText = string.Empty;
        picker.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (!picker.IsDropDownOpen)
            {
                picker.IsDropDownOpen = true;
                args.Handled = true;
            }
        };
        picker.DropDownOpened += (_, _) =>
        {
            previousText = picker.Text;
            if (picker.Template.FindName("PART_EditableTextBox", picker) is TextBox editor)
            {
                editor.Focus();
                editor.SelectAll();
            }
        };
        picker.DropDownClosed += (_, _) =>
        {
            if (!TryGetCode(picker, allowAuto, out _))
            {
                picker.Text = previousText;
            }
        };
    }

    public static void SetCode(ComboBox picker, string? code)
    {
        var match = ((IEnumerable<LanguageChoice>)picker.ItemsSource)
            .FirstOrDefault(choice => string.Equals(choice.Code, code, StringComparison.OrdinalIgnoreCase));
        picker.SelectedItem = match;
        picker.Text = match?.Label ?? code ?? string.Empty;
    }

    public static string NormalizeDetected(string code) => code.ToLowerInvariant() switch
    {
        "pt" => "pt-BR",
        "zh" => "zh-Hans",
        "zh-cn" or "zh-sg" => "zh-Hans",
        "zh-tw" or "zh-hk" => "zh-Hant",
        _ => code,
    };

    public static bool IsSupported(string code) =>
        code is not ("und" or "auto") && LanguageTag().IsMatch(code);

    public static bool TryGetCode(ComboBox picker, bool allowAuto, out string? code)
    {
        var text = picker.Text.Trim();
        if (allowAuto && (text.Equals(Auto.Label, StringComparison.OrdinalIgnoreCase)
            || text.Equals(Auto.Code, StringComparison.OrdinalIgnoreCase)))
        {
            code = null;
            return true;
        }

        var match = Choices.FirstOrDefault(choice => text.Equals(choice.Label, StringComparison.OrdinalIgnoreCase));
        code = match?.Code ?? text;
        return !code.Equals(Auto.Code, StringComparison.OrdinalIgnoreCase) && LanguageTag().IsMatch(code);
    }

    public static FlowDirection DirectionFor(string? code)
    {
        try
        {
            return code is not null && CultureInfo.GetCultureInfo(code).TextInfo.IsRightToLeft
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;
        }
        catch (CultureNotFoundException)
        {
            return FlowDirection.LeftToRight;
        }
    }

    [GeneratedRegex(@"^[a-z]{2,8}(?:-[a-z0-9]{1,8})*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LanguageTag();
}
