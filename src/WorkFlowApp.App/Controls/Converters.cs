using System.Globalization;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Localization;

namespace WorkFlowApp.App.Controls;

/// <summary>Inverts a boolean value.</summary>
public class InvertedBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}

/// <summary>Returns a Fluent icon glyph based on bool. Used for password visibility toggle.</summary>
public class BoolToGlyphConverter : IValueConverter
{
    public string TrueGlyph  { get; set; } = FluentGlyphs.EyeVisible;
    public string FalseGlyph { get; set; } = FluentGlyphs.EyeHidden;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && b ? TrueGlyph : FalseGlyph;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Returns true when the string is non-null and non-empty.</summary>
public class StringToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => !string.IsNullOrEmpty(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Returns true when value is non-null.</summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null && value is not string s || !string.IsNullOrEmpty(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Returns bool from int count. ConverterParameter=false returns !hasItems.
/// </summary>
public class IntToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool hasItems = value is int count && count > 0;
        bool invert = parameter is string p && p.Equals("false", StringComparison.OrdinalIgnoreCase);
        return invert ? !hasItems : hasItems;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Converts a DateOnly? to/from DateTime for DatePicker binding.
/// </summary>
public class DateOnlyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : DateTime.Today;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is DateTime dt ? DateOnly.FromDateTime(dt) : (object?)null;
}

/// <summary>
/// Maps UserRole enum to its badge color hex string.
/// </summary>
public class RoleToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            UserRole.SuperAdmin => Color.FromArgb("#DC2626"),
            UserRole.Admin      => Color.FromArgb("#A855F7"),
            UserRole.Inspector  => Color.FromArgb("#3B82F6"),
            _                   => Color.FromArgb("#64748B"),
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Maps UserRole enum to its localized display name (resx-backed, reactive to language change).
/// </summary>
public class RoleToDisplayNameConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            UserRole.SuperAdmin => "Role_SuperAdmin",
            UserRole.Admin      => "Role_Admin",
            UserRole.Inspector  => "Role_Inspector",
            UserRole.Viewer     => "Role_Viewer",
            _                   => null,
        };
        return key is null ? string.Empty : LocalizationResourceManager.Instance[key];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// BoolToColorConverter: ConverterParameter="trueColor|falseColor"
/// </summary>
public class BoolToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (parameter as string)?.Split('|');
        bool flag = value is bool b && b;
        string hex = flag ? (parts?[0] ?? "#0078D4") : (parts?[1] ?? "#2E3A4C");
        return Color.FromArgb(hex);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Theme-aware text color for a selectable chip: White when selected (matches the
/// solid Primary chip background in both themes), theme On-Surface color otherwise.
/// </summary>
public class ChipContentColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool selected && selected)
            return Colors.White;

        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        return isDark ? Color.FromArgb("#E6EEF6") : Color.FromArgb("#2E3A4C");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// BoolToStringConverter: ConverterParameter="TrueResxKey|FalseResxKey"
/// Parts are resolved as AppResources resx keys via LocalizationResourceManager.
/// </summary>
public class BoolToStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (parameter as string)?.Split('|');
        bool flag = value is bool b && b;
        var key = flag ? parts?[0] : parts?.ElementAtOrDefault(1);
        return key is null ? string.Empty : LocalizationResourceManager.Instance[key];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Returns initials from a full name. "Ahmed Al-Rashid" → "AA"
/// </summary>
public class InitialsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string name || string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
            : name[0].ToString().ToUpperInvariant();
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Shows "Download PDF" button only when status is Generated, Approved, or Rejected.
/// </summary>
public class StatusToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is IrStatus status &&
           status is IrStatus.Generated or IrStatus.Approved or IrStatus.Rejected;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Colors a progress step circle. Active = Primary, Past = Success, Future = SurfaceVariant.
/// ConverterParameter = step index as string.
/// </summary>
public class StepColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int current || !int.TryParse(parameter as string, out int stepIdx))
            return Color.FromArgb("#2E3A4C");

        if (current > stepIdx)  return Color.FromArgb("#22C55E"); // past  → green
        if (current == stepIdx) return Color.FromArgb("#0078D4"); // active → primary
        return Color.FromArgb("#2E3A4C");                          // future → surface
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Maps current step (0-3) to a 0.0-1.0 ProgressBar value.
/// </summary>
public class StepToProgressConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int step ? Math.Clamp(step / 4.0, 0, 1) : 0.0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
