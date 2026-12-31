using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace LechYTDLP.Util
{
    /// <summary>
    /// Brushes for elements that are made in code. Application.Resources has the colors of the Windows theme, which can be
    /// different from the theme chosen in the app.
    /// </summary>
    public static class ThemeBrush
    {
        public static Brush? Get(string key)
        {
            var resources = Application.Current.Resources;
            if (!new AccessibilitySettings().HighContrast && App.Window?.Content is FrameworkElement root)
            {
                var brush = root.ActualTheme == ElementTheme.Light
                    ? Find(resources, key, "Light")
                    : Find(resources, key, "Default") ?? Find(resources, key, "Dark");
                if (brush != null) return brush;
            }
            return resources[key] as Brush;
        }

        private static Brush? Find(ResourceDictionary resources, string key, string theme)
        {
            if (resources.ThemeDictionaries.TryGetValue(theme, out var value) &&
                value is ResourceDictionary themed && themed.TryGetValue(key, out var found) && found is Brush brush)
                return brush;

            foreach (var merged in resources.MergedDictionaries)
            {
                if (Find(merged, key, theme) is { } result) return result;
            }
            return null;
        }
    }
}
