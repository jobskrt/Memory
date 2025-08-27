using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Business.Interfaces;
using Business.Models;

namespace DataAccess;

public class HighScoreRepository : IHighScoreRepository
{
    private readonly string _connectionString;
    private readonly string _dbPath;

    public HighScoreRepository()
    {
        _dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "MemoryGame", "highscores.db");
        _connectionString = $"Data Source={_dbPath}";
        
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        var directory = Path.GetDirectoryName(_dbPath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
        
        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();
        
        var createTableSql = @"
            CREATE TABLE IF NOT EXISTS HighScores (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerName TEXT NOT NULL,
                NumberOfCards INTEGER NOT NULL,
                Duration TEXT NOT NULL,
                Attempts INTEGER NOT NULL,
                Score REAL NOT NULL,
                DatePlayed TEXT NOT NULL
            )";
        
        using var command = new SQLiteCommand(createTableSql, connection);
        command.ExecuteNonQuery();
    }
    
    public async Task<List<GameResult>> GetTopScoresAsync(int count = 10)
    {
        using var connection = new SQLiteConnection(_connectionString);
        await connection.OpenAsync();
        
        var sql = "SELECT * FROM HighScores ORDER BY Score DESC LIMIT @Count";
        using var command = new SQLiteCommand(sql, connection);
        command.Parameters.AddWithValue("@Count", count);

        using var reader = await command.ExecuteReaderAsync();
        var results = new List<GameResult>();

        while (await reader.ReadAsync())
        {
            results.Add(new GameResult
            {
                PlayerName = reader["PlayerName"].ToString(),
                NumberOfCards = Convert.ToInt32(reader["NumberOfCards"]),
                Duration = TimeSpan.Parse(reader["Duration"].ToString()),
                Attempts = Convert.ToInt32(reader["Attempts"]),
                Score = Convert.ToDouble(reader["Score"]),
                DatePlayed = DateTime.Parse(reader["DatePlayed"].ToString())
            });
        }


        return results;
    }

    public async Task<bool> AddScoreAsync(GameResult gameResult)
    {
        using var connection = new SQLiteConnection(_connectionString);
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var insertSql = @"
                INSERT INTO HighScores (PlayerName, NumberOfCards, Duration, Attempts, Score, DatePlayed)
                VALUES (@PlayerName, @NumberOfCards, @Duration, @Attempts, @Score, @DatePlayed)";

            using var insertCommand = new SQLiteCommand(insertSql, connection);
            insertCommand.Parameters.AddWithValue("@PlayerName", gameResult.PlayerName);
            insertCommand.Parameters.AddWithValue("@NumberOfCards", gameResult.NumberOfCards);
            insertCommand.Parameters.AddWithValue("@Duration", gameResult.Duration.ToString());
            insertCommand.Parameters.AddWithValue("@Attempts", gameResult.Attempts);
            insertCommand.Parameters.AddWithValue("@Score", gameResult.Score);
            insertCommand.Parameters.AddWithValue("@DatePlayed", gameResult.DatePlayed.ToString("yyyy-MM-dd HH:mm:ss"));

            await insertCommand.ExecuteNonQueryAsync();

            var deleteSql = @"
                DELETE FROM HighScores
                WHERE Id NOT IN (
                    SELECT Id FROM HighScores
                    ORDER BY Score DESC
                    LIMIT 10
                )";

            using var deleteCommand = new SQLiteCommand(deleteSql, connection);
            await deleteCommand.ExecuteNonQueryAsync();

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> IsHighScoreAsync(double score)
    {
        using var connection = new SQLiteConnection(_connectionString);
        await connection.OpenAsync();
        
        var countSql = "SELECT COUNT(*) FROM HighScores";
        using var countCommand = new SQLiteCommand(countSql, connection);
        var totalScores = Convert.ToInt32(await countCommand.ExecuteScalarAsync());
        
        if(totalScores < 10)
            return true;
        
        var minScoreSql = "SELECT MIN(Score) FROM HighScores";
        using var minScoreCommand = new SQLiteCommand(minScoreSql, connection);
        var minScore = Convert.ToDouble(await minScoreCommand.ExecuteScalarAsync());
        
        return score > minScore;
    }
}