using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SharpPractice.Models;

namespace SharpPractice;

public class CategoryToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            ProblemCategory.Fundamentals => "📦 Fundamentals",
            ProblemCategory.Encapsulation => "🔒 Encapsulation",
            ProblemCategory.Inheritance => "🧬 Inheritance",
            ProblemCategory.Polymorphism => "🎭 Polymorphism",
            ProblemCategory.Composition => "🧩 Composition",
            ProblemCategory.SOLID => "⚡ SOLID Principles",
            _ => value.ToString() ?? ""
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class DifficultyToStarsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int difficulty)
        {
            return new string('★', difficulty) + new string('☆', 5 - difficulty);
        }
        return "☆☆☆☆☆";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class StatusToIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            ProgressStatus.Completed => "✓",
            ProgressStatus.InProgress => "◐",
            _ => "○"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class StatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush SuccessBrush = new(Color.FromRgb(0x4E, 0xC9, 0xB0));
    private static readonly SolidColorBrush InProgressBrush = new(Color.FromRgb(0xDC, 0xDC, 0xAA));
    private static readonly SolidColorBrush NotStartedBrush = new(Color.FromRgb(0x6E, 0x73, 0x8D));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            ProgressStatus.Completed => SuccessBrush,
            ProgressStatus.InProgress => InProgressBrush,
            _ => NotStartedBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class NullToCollapsedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value == null || (value is string s && string.IsNullOrEmpty(s)) 
            ? Visibility.Collapsed 
            : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b && b ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class SeverityToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush InfoBrush = new(Color.FromRgb(0x56, 0x9C, 0xD6));       // Blue
    private static readonly SolidColorBrush SuggestionBrush = new(Color.FromRgb(0x4E, 0xC9, 0xB0)); // Green
    private static readonly SolidColorBrush WarningBrush = new(Color.FromRgb(0xDC, 0xDC, 0xAA));    // Yellow

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            SuggestionSeverity.Info => InfoBrush,
            SuggestionSeverity.Suggestion => SuggestionBrush,
            SuggestionSeverity.Warning => WarningBrush,
            _ => InfoBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class SeverityToIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            SuggestionSeverity.Info => "ℹ",
            SuggestionSeverity.Suggestion => "💡",
            SuggestionSeverity.Warning => "⚠",
            _ => "ℹ"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class CollectionCountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is System.Collections.ICollection col && col.Count > 0)
            return Visibility.Visible;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
