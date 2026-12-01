using GameLibrary.Models;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace GameLibrary.Services;

public static class GameLauncherService
{
    public static string? Launch(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);

        string executablePath = game.ExecutablePath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return $"No executable is configured for {game.Name}.";
        }

        if (!Path.IsPathFullyQualified(executablePath) ||
            !string.Equals(Path.GetExtension(executablePath), ".exe", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(executablePath))
        {
            return $"Select an existing .exe file for {game.Name}. The configured path is:\n{executablePath}";
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = Path.GetDirectoryName(executablePath)!,
            UseShellExecute = true
        };

        try
        {
            using var process = Process.Start(startInfo);
            game.LastPlayed = DateTime.Now;
            return null;
        }
        catch (Win32Exception ex)
        {
            return $"Windows could not start {game.Name}. {ex.Message}";
        }
    }
}
