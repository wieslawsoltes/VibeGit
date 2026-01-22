using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ledger.App.Controls;

public sealed class SyntaxHighlightedTextBlock : TextBlock
{
    public static readonly StyledProperty<string?> FilePathProperty =
        AvaloniaProperty.Register<SyntaxHighlightedTextBlock, string?>(nameof(FilePath));

    private static readonly HashSet<string> CSharpKeywords = new(StringComparer.Ordinal)
    {
        "class", "struct", "record", "interface", "enum", "public", "private", "protected", "internal",
        "static", "readonly", "const", "async", "await", "void", "new", "return", "if", "else", "switch",
        "case", "default", "for", "foreach", "while", "do", "try", "catch", "finally", "throw", "using",
        "namespace", "var", "true", "false", "null"
    };

    private static readonly HashSet<string> JsKeywords = new(StringComparer.Ordinal)
    {
        "function", "const", "let", "var", "if", "else", "return", "class", "extends", "new", "await",
        "async", "import", "export", "default", "switch", "case", "try", "catch", "finally", "throw",
        "true", "false", "null", "undefined"
    };

    private static readonly HashSet<string> JsonKeywords = new(StringComparer.Ordinal)
    {
        "true", "false", "null"
    };

    private static readonly Regex CommentRegex = new(@"//.*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex StringRegex = new(@"@?""(?:\\.|[^""])*""|'(?:\\.|[^'])*'", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex NumberRegex = new(@"\b\d+(\.\d+)?\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex WordRegex = new(@"\b[A-Za-z_][A-Za-z0-9_]*\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex XmlTagRegex = new(@"</?[^>]+>", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static SyntaxHighlightedTextBlock()
    {
        TextProperty.Changed.AddClassHandler<SyntaxHighlightedTextBlock>((x, _) => x.UpdateInlines());
        FilePathProperty.Changed.AddClassHandler<SyntaxHighlightedTextBlock>((x, _) => x.UpdateInlines());
    }

    public string? FilePath
    {
        get => GetValue(FilePathProperty);
        set => SetValue(FilePathProperty, value);
    }

    private void UpdateInlines()
    {
        var inlines = Inlines;
        if (inlines is null)
        {
            return;
        }

        inlines.Clear();
        var text = Text ?? string.Empty;
        if (text.Length == 0)
        {
            return;
        }

        var ext = Path.GetExtension(FilePath ?? string.Empty).ToLowerInvariant();
        var commentBrush = ResolveBrush("TextMutedBrush", Brushes.Gray);
        var stringBrush = ResolveBrush("SuccessBrush", Brushes.ForestGreen);
        var numberBrush = ResolveBrush("WarningBrush", Brushes.DarkOrange);
        var keywordBrush = ResolveBrush("AccentBrush", Brushes.DodgerBlue);
        var tagBrush = ResolveBrush("AccentDimBrush", Brushes.SteelBlue);

        if (ext is ".xml" or ".xaml" or ".axaml")
        {
            TokenizeXml(text, tagBrush, inlines);
            return;
        }

        HashSet<string>? keywords = ext switch
        {
            ".cs" => CSharpKeywords,
            ".js" or ".ts" or ".tsx" => JsKeywords,
            ".json" => JsonKeywords,
            _ => null
        };

        if (keywords is null)
        {
            inlines.Add(new Run(text));
            return;
        }

        TokenizeCode(text, keywords, commentBrush, stringBrush, numberBrush, keywordBrush, inlines);
    }

    private void TokenizeXml(string text, IBrush tagBrush, InlineCollection inlines)
    {
        var index = 0;
        foreach (Match match in XmlTagRegex.Matches(text))
        {
            if (match.Index > index)
            {
                inlines.Add(new Run(text.Substring(index, match.Index - index)));
            }

            inlines.Add(new Run(match.Value) { Foreground = tagBrush });
            index = match.Index + match.Length;
        }

        if (index < text.Length)
        {
            inlines.Add(new Run(text.Substring(index)));
        }
    }

    private void TokenizeCode(
        string text,
        HashSet<string> keywords,
        IBrush commentBrush,
        IBrush stringBrush,
        IBrush numberBrush,
        IBrush keywordBrush,
        InlineCollection inlines)
    {
        var commentMatch = CommentRegex.Match(text);
        var commentStart = commentMatch.Success ? commentMatch.Index : -1;
        var codePortion = commentStart >= 0 ? text.Substring(0, commentStart) : text;
        var trailingComment = commentStart >= 0 ? text.Substring(commentStart) : null;

        var index = 0;
        var matches = StringRegex.Matches(codePortion).Cast<Match>()
            .Concat(NumberRegex.Matches(codePortion).Cast<Match>())
            .OrderBy(m => m.Index)
            .ToList();

        foreach (var match in matches)
        {
            if (match.Index > index)
            {
                EmitKeywordRuns(codePortion.Substring(index, match.Index - index), keywords, keywordBrush, inlines);
            }

            if (StringRegex.IsMatch(match.Value))
            {
                inlines.Add(new Run(match.Value) { Foreground = stringBrush });
            }
            else
            {
                inlines.Add(new Run(match.Value) { Foreground = numberBrush });
            }
            index = match.Index + match.Length;
        }

        if (index < codePortion.Length)
        {
            EmitKeywordRuns(codePortion.Substring(index), keywords, keywordBrush, inlines);
        }

        if (!string.IsNullOrEmpty(trailingComment))
        {
            inlines.Add(new Run(trailingComment) { Foreground = commentBrush });
        }
    }

    private void EmitKeywordRuns(string text, HashSet<string> keywords, IBrush keywordBrush, InlineCollection inlines)
    {
        var index = 0;
        foreach (Match match in WordRegex.Matches(text))
        {
            if (match.Index > index)
            {
                inlines.Add(new Run(text.Substring(index, match.Index - index)));
            }

            var word = match.Value;
            var run = new Run(word);
            if (keywords.Contains(word))
            {
                run.Foreground = keywordBrush;
            }

            inlines.Add(run);
            index = match.Index + match.Length;
        }

        if (index < text.Length)
        {
            inlines.Add(new Run(text.Substring(index)));
        }
    }

    private static IBrush ResolveBrush(string key, IBrush fallback)
    {
        if (Application.Current?.TryFindResource(key, out var value) == true && value is IBrush brush)
        {
            return brush;
        }

        return fallback;
    }
}
