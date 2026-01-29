using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Core;

namespace Ledger.App.ViewModels;

public partial class PluginSettingEntry : ObservableObject
{
    private readonly PluginSetting _setting;
    private string _initialValue;
    private bool _suppressDirty;

    public PluginSettingEntry(PluginSetting setting, string? storedValue)
    {
        _setting = setting;
        Key = setting.Key;
        Label = setting.Label;
        Type = setting.Type;
        Description = setting.Description ?? string.Empty;
        DefaultValue = setting.DefaultValue ?? string.Empty;
        Required = setting.Required;
        Options = setting.Options?.ToList() ?? new List<PluginSettingOption>();

        if (Type == PluginSettingType.MultiSelect)
        {
            foreach (var option in Options)
            {
                var entry = new PluginSettingOptionEntry(option.Label, option.Value);
                entry.PropertyChanged += OnMultiSelectOptionChanged;
                MultiSelectOptions.Add(entry);
            }
        }

        var initial = string.IsNullOrWhiteSpace(storedValue) ? DefaultValue : storedValue;
        _initialValue = NormalizeValue(initial);
        _suppressDirty = true;
        ApplyValue(_initialValue);
        _suppressDirty = false;
        Validate();
        IsDirty = false;
    }

    public string Key { get; }
    public string Label { get; }
    public PluginSettingType Type { get; }
    public string Description { get; }
    public string DefaultValue { get; }
    public bool Required { get; }
    public IReadOnlyList<PluginSettingOption> Options { get; }
    public ObservableCollection<PluginSettingOptionEntry> MultiSelectOptions { get; } = new();

    public bool IsTextInput => Type is PluginSettingType.String or PluginSettingType.File or PluginSettingType.Color;
    public bool IsColorInput => Type == PluginSettingType.Color;
    public bool IsNumberInput => Type == PluginSettingType.Number;
    public bool IsBooleanInput => Type == PluginSettingType.Boolean;
    public bool IsSelectInput => Type == PluginSettingType.Select;
    public bool IsMultiSelectInput => Type == PluginSettingType.MultiSelect;
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);
    public bool HasDefault => !string.IsNullOrWhiteSpace(DefaultValue);
    public string Watermark => Type switch
    {
        PluginSettingType.Color => "#000000",
        PluginSettingType.File => "Enter file path...",
        PluginSettingType.Number => "0",
        _ => string.Empty
    };

    [ObservableProperty]
    private string? _textValue;

    [ObservableProperty]
    private string? _numberText;

    [ObservableProperty]
    private bool _boolValue;

    [ObservableProperty]
    private PluginSettingOption? _selectedOptionItem;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    private bool _isDirty;

    public string SerializeValue()
    {
        return Type switch
        {
            PluginSettingType.Boolean => BoolValue ? "true" : "false",
            PluginSettingType.Number => SerializeNumber(NumberText),
            PluginSettingType.Select => SelectedOptionItem?.Value.Trim() ?? string.Empty,
            PluginSettingType.MultiSelect => SerializeMultiSelect(),
            _ => TextValue?.Trim() ?? string.Empty
        };
    }

    public void ResetToDefault()
    {
        _suppressDirty = true;
        ApplyValue(DefaultValue);
        _suppressDirty = false;
        Validate();
        IsDirty = !string.Equals(SerializeValue(), _initialValue, StringComparison.Ordinal);
    }

    public void MarkSaved()
    {
        _initialValue = SerializeValue();
        IsDirty = false;
    }

    partial void OnTextValueChanged(string? value) => OnValueChanged();

    partial void OnNumberTextChanged(string? value) => OnValueChanged();

    partial void OnBoolValueChanged(bool value) => OnValueChanged();

    partial void OnSelectedOptionItemChanged(PluginSettingOption? value) => OnValueChanged();

    private void OnMultiSelectOptionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PluginSettingOptionEntry.IsSelected))
        {
            OnValueChanged();
        }
    }

    private void OnValueChanged()
    {
        if (_suppressDirty)
        {
            return;
        }

        Validate();
        IsDirty = !string.Equals(SerializeValue(), _initialValue, StringComparison.Ordinal);
    }

    private void ApplyValue(string? value)
    {
        var normalized = NormalizeValue(value);
        switch (Type)
        {
            case PluginSettingType.Boolean:
                BoolValue = bool.TryParse(normalized, out var parsed) && parsed;
                break;
            case PluginSettingType.Number:
                NumberText = normalized;
                break;
            case PluginSettingType.Select:
                SelectedOptionItem = ResolveSelectOption(normalized);
                break;
            case PluginSettingType.MultiSelect:
                ApplyMultiSelect(normalized);
                break;
            default:
                TextValue = normalized;
                break;
        }
    }

    private void ApplyMultiSelect(string? value)
    {
        var selections = ParseMultiSelect(value);
        foreach (var option in MultiSelectOptions)
        {
            option.IsSelected = selections.Contains(option.Value, StringComparer.OrdinalIgnoreCase);
        }
    }

    private PluginSettingOption? ResolveSelectOption(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) &&
            Options.Any(option => string.Equals(option.Value, value, StringComparison.OrdinalIgnoreCase)))
        {
            return Options.First(option => string.Equals(option.Value, value, StringComparison.OrdinalIgnoreCase));
        }

        return Options.FirstOrDefault();
    }

    private static string NormalizeValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private void Validate()
    {
        Error = Type switch
        {
            PluginSettingType.Number => ValidateNumber(),
            PluginSettingType.Select => ValidateSelect(),
            PluginSettingType.MultiSelect => ValidateMultiSelect(),
            _ => ValidateString()
        };
    }

    private string? ValidateString()
    {
        var value = TextValue?.Trim() ?? string.Empty;
        if (Required && string.IsNullOrWhiteSpace(value))
        {
            return "Required value missing.";
        }

        var pattern = _setting.Validation?.Pattern;
        if (!string.IsNullOrWhiteSpace(pattern))
        {
            if (!Regex.IsMatch(value, pattern))
            {
                return _setting.Validation?.Message ?? "Invalid format.";
            }
        }

        return null;
    }

    private string? ValidateNumber()
    {
        var value = NumberText?.Trim() ?? string.Empty;
        if (Required && string.IsNullOrWhiteSpace(value))
        {
            return "Required value missing.";
        }

        if (!Required && string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!TryParseNumber(value, out var number))
        {
            return "Expected number.";
        }

        var validation = _setting.Validation;
        if (validation?.Min is not null && number < validation.Min.Value)
        {
            return $"Minimum value is {validation.Min.Value}.";
        }

        if (validation?.Max is not null && number > validation.Max.Value)
        {
            return $"Maximum value is {validation.Max.Value}.";
        }

        return null;
    }

    private string? ValidateSelect()
    {
        if (Options.Count == 0)
        {
            return null;
        }

        if (SelectedOptionItem is null ||
            !Options.Any(option => string.Equals(option.Value, SelectedOptionItem.Value, StringComparison.OrdinalIgnoreCase)))
        {
            return "Invalid selection.";
        }

        return null;
    }

    private string? ValidateMultiSelect()
    {
        var selected = MultiSelectOptions.Where(option => option.IsSelected).ToList();
        if (Required && selected.Count == 0)
        {
            return "Select at least one option.";
        }

        return null;
    }

    private static bool TryParseNumber(string? value, out double number)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
        {
            return true;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out number);
    }

    private static string SerializeNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return TryParseNumber(value.Trim(), out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : value.Trim();
    }

    private static IReadOnlyList<string> ParseMultiSelect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(value);
            if (parsed is not null && parsed.Count > 0)
            {
                return parsed;
            }
        }
        catch
        {
            // Fallback to comma-separated parsing.
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item.Trim())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToList();
    }

    private string SerializeMultiSelect()
    {
        var selected = MultiSelectOptions
            .Where(option => option.IsSelected)
            .Select(option => option.Value)
            .ToList();

        return JsonSerializer.Serialize(selected);
    }
}

public partial class PluginSettingOptionEntry : ObservableObject
{
    public PluginSettingOptionEntry(string label, string value)
    {
        Label = label;
        Value = value;
    }

    public string Label { get; }
    public string Value { get; }

    [ObservableProperty]
    private bool _isSelected;
}
