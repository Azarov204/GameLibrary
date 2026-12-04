using Microsoft.EntityFrameworkCore;
using GameLibrary.Models;
using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace GameLibrary.Data;

class GameLibraryDbContext : DbContext
{
    public DbSet<Game> Games => Set<Game>();

    public static string DatabasePath { get; } = 
        Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
            "GameLibray",
            "GameLibrary.db"
        );

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath
        }.ToString();

        optionsBuilder.UseSqlite(connectionString);
    }

}
