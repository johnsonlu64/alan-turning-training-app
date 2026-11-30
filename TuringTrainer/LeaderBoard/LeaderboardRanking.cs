using System.Collections.Generic;
using System.Linq;

namespace TuringTrainer.LeaderBoard;

public enum LeaderboardType
{
    PrToBodyWeightRatio,
    PersonalRecord
}

public static class LeaderboardRanking
{
    public static List<LeaderboardRow> Rank(IEnumerable<LeaderboardRow> athletes, LeaderboardType type)
    {
        double? Score(LeaderboardRow row) => type == LeaderboardType.PersonalRecord
            ? row.PrWeightLb is > 0 ? row.PrWeightLb : null
            : row.Ratio;

        var rows = athletes
            .OrderByDescending(row => Score(row).HasValue)
            .ThenByDescending(Score)
            .ThenBy(row => row.Name)
            .ThenBy(row => row.AthleteId)
            .ToList();

        for (int i = 0; i < rows.Count; i++)
        {
            double? score = Score(rows[i]);
            rows[i].Rank = !score.HasValue
                ? null
                : i > 0 && score == Score(rows[i - 1]) ? rows[i - 1].Rank : i + 1;
            rows[i].RankingText = type == LeaderboardType.PersonalRecord
                ? score.HasValue ? $"{score.Value:0.##} lb" : "—"
                : rows[i].RatioText;
        }

        return rows;
    }
}
