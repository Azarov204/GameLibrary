using GameLibrary.Models;
using GameLibrary.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using WinRT.Interop;

namespace GameLibrary.Views.Dialogs
{
    public sealed partial class AddGameDialog : ContentDialog
    {
        private readonly IEnumerable<Game> _existingGames;
        private readonly IntPtr _ownerHandle;
        private string? _selectedPath;
        private string? _resolvedPath;
        private string? _fileError;
        private bool _ready;

        public Game? CreatedGame { get; private set; }

        public AddGameDialog(IEnumerable<Game> existingGames, Window owner)
        {
            _existingGames = existingGames ?? throw new ArgumentNullException(nameof(existingGames));
            _ownerHandle = WindowNative.GetWindowHandle(owner);
            InitializeComponent();

            LauncherBox.ItemsSource = Enum.GetValues<GamePlatform>();
            // Prefer a neutral launcher when the enum contains one. Otherwise
            // the user must select a launcher before adding the game.
            if (Enum.TryParse<GamePlatform>("Other", true, out var other)
                && Enum.IsDefined(typeof(GamePlatform), other))
                LauncherBox.SelectedItem = other;

            _ready = true;
            Validate();
        }

        // The page supplies its root Grid only; all modal visuals are owned here.
        public static async System.Threading.Tasks.Task<Game?> ShowForAsync(
            Grid host, IEnumerable<Game> existingGames, Window owner)
        {
            var dialog = new AddGameDialog(existingGames, owner)
            {
                XamlRoot = host.XamlRoot
            };
            var backdrop = new Border
            {
                Background = (Brush)dialog.Resources["DialogBackdropBrush"],
                Opacity = 0.7,
                IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            Grid.SetRowSpan(backdrop, Math.Max(1, host.RowDefinitions.Count));
            Grid.SetColumnSpan(backdrop, Math.Max(1, host.ColumnDefinitions.Count));
            host.Children.Add(backdrop);
            try
            {
                ContentDialogResult result = await dialog.ShowAsync();
                return result == ContentDialogResult.Primary ? dialog.CreatedGame : null;
            }
            finally
            {
                host.Children.Remove(backdrop);
            }
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            string? path;
            try
            {
                path = GameFileService.PickGameFile(_ownerHandle);
            }
            catch (Exception ex)
            {
                _fileError = $"Unable to browse for a file: {ex.Message}";
                Validate();
                return;
            }
            if (path == null) return; // Keep the current selection if the picker is cancelled.

            _selectedPath = path;
            _resolvedPath = null;
            _fileError = null;
            try
            {
                _resolvedPath = GameFileService.ResolveExecutablePath(path);
            }
            catch (Exception ex)
            {
                _fileError = $"Unable to use this file: {ex.Message}";
            }

            string displayName = Path.GetFileNameWithoutExtension(path);
            BrowseTitle.Text = displayName;
            BrowseSubtitle.Text = "Click to choose a different file";
            BrowseIcon.Glyph = "\uE8A5";
            GameFields.Visibility = Visibility.Visible;
            GameTitleBox.Text = displayName;
            Validate();
        }

        private void GameTitleBox_TextChanged(object sender, TextChangedEventArgs e)
            => Validate();

        private void LauncherBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => Validate();

        private bool Validate()
        {
            if (!_ready) return false;
            string title = GameTitleBox.Text.Trim();
            var warnings = new List<string>();
            if (_fileError != null) warnings.Add(_fileError);

            if (_selectedPath != null)
            {
                if (string.IsNullOrWhiteSpace(title))
                    warnings.Add("Enter a game title.");
                else if (_existingGames.Any(game => string.Equals(game.Name?.Trim(), title,
                                                   StringComparison.OrdinalIgnoreCase)))
                    warnings.Add("A game with this title already exists in your library.");

                if (_resolvedPath != null)
                {
                    if (!File.Exists(_selectedPath) || !File.Exists(_resolvedPath))
                        warnings.Add("The selected file or its executable target no longer exists.");
                    if (_existingGames.Any(game => GameFileService.IsSameGameFile(
                            game.ExecutablePath, _selectedPath, _resolvedPath)))
                        warnings.Add("A game with this executable location already exists in your library.");
                }
            }

            WarningText.Text = string.Join("\n", warnings);
            WarningPanel.Visibility = warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            IsPrimaryButtonEnabled = _selectedPath != null && _resolvedPath != null
                && LauncherBox.SelectedItem is GamePlatform && warnings.Count == 0;
            return IsPrimaryButtonEnabled;
        }

        private void Dialog_PrimaryButtonClick(ContentDialog sender,
                                                ContentDialogButtonClickEventArgs args)
        {
            // Recheck the selected file and its target in case the shortcut changed.
            if (_selectedPath != null)
            {
                try
                {
                    _resolvedPath = GameFileService.ResolveExecutablePath(_selectedPath);
                }
                catch (Exception ex)
                {
                    _resolvedPath = null;
                    _fileError = $"Unable to use this file: {ex.Message}";
                }
            }

            if (!Validate())
            {
                args.Cancel = true;
                return;
            }

            CreatedGame = new Game
            {
                Name = GameTitleBox.Text.Trim(),
                ExecutablePath = _selectedPath!, // Preserve shortcut arguments and working directory.
                Platform = (GamePlatform)LauncherBox.SelectedItem,
                // Add any other fields required by your current Game model here.
            };
        }
    }
}
