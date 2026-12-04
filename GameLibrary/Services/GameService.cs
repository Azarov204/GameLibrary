using GameLibrary.Data;
using GameLibrary.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace GameLibrary.Services;

public class GameService : IGameService
{
    public GameService()
    {
        using var context = new GameLibraryDbContext();
        context.Database.EnsureCreated();
    }

    public IEnumerable<Game> GetGames()
    {
        using var context = new GameLibraryDbContext();
        var games = context.Games
            .AsNoTracking()
            .OrderBy(game => game.Name)
            .ToList();
        return games;
    }

    public void AddGame(Game game)
    {
        using var context = new GameLibraryDbContext();
        context.Games.Add(game);
        context.SaveChanges();
    }
}
