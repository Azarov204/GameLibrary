
using GameLibrary.Controls;
using GameLibrary.Models;
using GameLibrary.Services;
using GameLibrary.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Threading.Tasks;
using GameLibrary.Views.Dialogs;

namespace GameLibrary.Views;

public sealed partial class LibraryPage : Page
{
    public LibraryViewModel? ViewModel { get; private set; }

    public LibraryPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is LibraryViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = ViewModel;
        }
    }

    private async void GameCard_PlayRequested(object sender, EventArgs e)
    {
        if (sender is GameCard card && card.GameItem is Game game)
        {
            string? error = GameLauncherService.Launch(game);
            if (error is not null)
            {
                await ShowErrorAsync(error, "Unable to launch game");
            }
        }
    }

    private void GameCard_DetailsRequested(object sender, EventArgs e)
    {
        if (sender is GameCard card && card.GameItem is Game game)
        {
            Frame.Navigate(typeof(GameDetailsPage), game);
        }
    }

    private void GameArea_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        double availableWidth = e.NewSize.Width;
        double minimumCardWidth = 180;
        double spacing = 16;

        int columns = Math.Max(1,
            (int)((availableWidth + spacing) /
            (minimumCardWidth + spacing)));

        double cardWidth =
            (availableWidth - (columns * spacing)) / columns;

        // GameCardWidth = cardWidth;
    }

    private async void AddGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not LibraryViewModel viewModel)
            return;

        var game = await AddGameDialog.ShowForAsync(
            LibraryRoot,
            viewModel.Games,
            App.MainWindow
        );

        if (game == null)
            return;

        try
        {
            viewModel.AddGame(game);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await ShowErrorAsync("The game could not be saved to the database");
        }
    }

    private async Task ShowErrorAsync(string message, string title = "Unable to add game")
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "OK",
            XamlRoot = this.XamlRoot
        };

        await dialog.ShowAsync();
    }
}
