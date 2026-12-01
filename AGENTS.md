# Repository Guidelines

## Project Structure

`GameLibrary.slnx` contains a single C# WinUI 3 desktop app targeting .NET 8 on Windows. App startup lives in `GameLibrary/App.xaml.cs`. The `Views/` folder contains the main window, library page, and game details page. Reusable XAML controls such as `GameCard` live in `Controls/`. Keep presentation state in `ViewModels/`, game data types in `Models/`, and data access behind `Services/IGameService.cs`. `FakeGameService` provides sample data. Cover art, hero images, and packaging graphics live under `GameLibrary/Assets/`.

## Build and Run

Use Windows and Visual Studio with WinUI development tools installed.

- From the repository root, run `dotnet build GameLibrary.slnx -p:Platform=x64` to restore dependencies and compile the x64 configuration. The project also supports x86 and ARM64.
- Open `GameLibrary.slnx` in Visual Studio, select a platform that matches your machine, and press F5 with the `GameLibrary (Package)` or `GameLibrary (Unpackaged)` launch profile to run and debug locally.

## Coding Style

Use four spaces for C# and XAML indentation. Match the surrounding C# style with file-scoped namespaces, PascalCase types and public members, camelCase locals and parameters, and an underscore prefix for private fields such as `_gameService`. Keep paired `.xaml` and `.xaml.cs` filenames aligned. Follow the existing separation between view models and XAML event handling.

## Testing

The repository currently has no automated test project or coverage threshold. For UI changes, launch the app, confirm the library renders, open a game card, and return from the details page. For changes to Add Game, exercise both file selection and cancellation. Record the checks you ran in the pull request.

## Commits and Pull Requests

Use short, imperative commit subjects that describe the change, such as “Add fallback game name to GameCard if no cover image loads.” In pull requests, summarize the change and how you verified it, link the relevant issue if one exists, and include screenshots for visible UI changes.
