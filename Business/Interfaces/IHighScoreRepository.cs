using System.Collections.Generic;
using System.Threading.Tasks;
using Business.Models;

namespace Business.Interfaces;

public interface IHighScoreRepository
{
    Task<List<GameResult>> GetTopScoresAsync(int count = 10);
    Task<bool> AddScoreAsync(GameResult gameResult);
    Task<bool> IsHighScoreAsync(double score);
}