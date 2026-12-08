using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Solstice.Core.Models;
using Wpf.Ui.Controls;
using Image = System.Windows.Controls.Image;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Solstice.App.Views;

public sealed class WallpapersPage : UserControl
{
    private readonly AppServices _services;
    private readonly WrapPanel _galleryWrap = new();
    private readonly ComboBox _monitorCombo = new();
    private readonly TextBox _searchBox = new() { PlaceholderText = "Search wallpapers...", Width = 220, Margin = new Thickness(0, 0, 10, 0) };
    private readonly TextBlock _statusText = new() { FontSize = 12, Opacity = 0.78, Margin = new Thickness(0, 6, 0, 0) };

    private List<WallpaperItem> _allItems = new();
    private string _selectedCategory = "All";

    public WallpapersPage(AppServices services)
    {
        _services = services;
        var scroll = UiHelpers.CreatePageScroll(out var root, "Wallpaper Gallery", "Apply built-in seasonal wallpapers or import your own for any connected Windows 11 monitor.");

        // Toolbar Card
        var bar = new StackPanel();
        var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        _searchBox.TextChanged += (_, _) => RenderGallery();
        topRow.Children.Add(_searchBox);

        var monitors = _services.Wallpapers.GetWallpaperMonitors();
        _monitorCombo.ItemsSource = monitors;
        _monitorCombo.DisplayMemberPath = "Label";
        _monitorCombo.SelectedIndex = 0;
        _monitorCombo.Width = 170;
        _monitorCombo.Margin = new Thickness(0, 0, 10, 0);
        topRow.Children.Add(_monitorCombo);

        topRow.Children.Add(UiHelpers.ActionButton("Import Wallpaper...", ImportWallpaper, ControlAppearance.Primary));
        bar.Children.Add(topRow);

        var catWrap = new WrapPanel();
        foreach (var cat in new[] { "All", "Winter", "Rainy", "Autumn", "Spring", "Christmas", "Favorites", "Custom" })
        {
            string c = cat;
            catWrap.Children.Add(UiHelpers.ActionButton(c, () =>
            {
                _selectedCategory = c;
                RenderGallery();
            }));
        }
        bar.Children.Add(catWrap);
        bar.Children.Add(_statusText);
        root.Children.Add(UiHelpers.CreateCard(bar));

        root.Children.Add(_galleryWrap);
        Content = scroll;

        Loaded += (_, _) => LoadWallpapers();
    }

    private void LoadWallpapers()
    {
        _allItems = _services.WallpaperGen.EnsureBuiltInWallpapers(_services.WorldState.Current.Wallpapers);
        RenderGallery();
    }

    private void RenderGallery()
    {
        _galleryWrap.Children.Clear();
        string query = _searchBox.Text?.Trim() ?? "";

        var filtered = _allItems.Where(w =>
        {
            bool catOk = _selectedCategory switch
            {
                "All" => true,
                "Favorites" => w.IsFavorite,
                "Custom" => w.IsCustom,
                _ => w.Category.Equals(_selectedCategory, StringComparison.OrdinalIgnoreCase)
            };
            bool searchOk = string.IsNullOrEmpty(query) ||
                            w.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                            w.Category.Contains(query, StringComparison.OrdinalIgnoreCase);
            return catOk && searchOk;
        }).ToList();

        foreach (var item in filtered)
        {
            _galleryWrap.Children.Add(BuildWallpaperCard(item));
        }

        _statusText.Text = $"Showing {filtered.Count} wallpaper(s) in '{_selectedCategory}'.";
    }

    private Border BuildWallpaperCard(WallpaperItem item)
    {
        var stack = new StackPanel { Width = 232 };

        var imgBorder = new Border
        {
            Height = 130,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromRgb(20, 26, 38)),
            Margin = new Thickness(0, 0, 0, 8)
        };

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 360;
            bmp.UriSource = new Uri(item.FilePath, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            imgBorder.Child = new Image { Source = bmp, Stretch = Stretch.UniformToFill };
        }
        catch { }

        stack.Children.Add(imgBorder);
        stack.Children.Add(new TextBlock { Text = item.Title, FontWeight = FontWeights.SemiBold, FontSize = 14 });
        stack.Children.Add(new TextBlock { Text = item.Category, FontSize = 11, Opacity = 0.68, Margin = new Thickness(0, 2, 0, 8) });

        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        actions.Children.Add(UiHelpers.ActionButton("Apply", () => ApplyWallpaper(item), ControlAppearance.Primary));
        actions.Children.Add(UiHelpers.ActionButton(item.IsFavorite ? "★ Saved" : "☆ Favorite", () => ToggleFavorite(item)));
        stack.Children.Add(actions);

        return UiHelpers.CreateCard(stack, new Thickness(0, 0, 12, 12));
    }

    private void ApplyWallpaper(WallpaperItem item)
    {
        string? monId = null;
        if (_monitorCombo.SelectedItem is ValueTuple<string, string> sel)
            monId = sel.Item1;

        bool ok = _services.Wallpapers.ApplyWallpaper(item.FilePath, monId);
        if (ok)
        {
            _services.WorldState.Current.Wallpapers.ActiveWallpaperId = item.Id;
            _services.WorldState.Current.Wallpapers.PerMonitorWallpapers[monId ?? "ALL"] = item.FilePath;
            _services.WorldState.Save();
            _statusText.Text = $"Applied '{item.Title}' successfully!";
        }
        else
        {
            _statusText.Text = $"Could not apply '{item.Title}'.";
        }
    }

    private void ToggleFavorite(WallpaperItem item)
    {
        var favs = _services.WorldState.Current.Wallpapers.FavoriteIds;
        if (favs.Contains(item.Id))
        {
            favs.Remove(item.Id);
            item.IsFavorite = false;
        }
        else
        {
            favs.Add(item.Id);
            item.IsFavorite = true;
        }
        _services.WorldState.Save();
        RenderGallery();
    }

    private void ImportWallpaper()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Import Custom Wallpaper",
            Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
        };
        if (dlg.ShowDialog() == true && File.Exists(dlg.FileName))
        {
            var entry = new CustomWallpaperEntry
            {
                Title = Path.GetFileNameWithoutExtension(dlg.FileName),
                Category = "Custom",
                FilePath = dlg.FileName
            };
            _services.WorldState.Current.Wallpapers.CustomWallpapers.Add(entry);
            _services.WorldState.Save();
            LoadWallpapers();
            _statusText.Text = $"Imported '{entry.Title}'.";
        }
    }
}
