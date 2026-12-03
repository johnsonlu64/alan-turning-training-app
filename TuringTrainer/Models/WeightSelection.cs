using System.Collections.Generic;

namespace TuringTrainer.Models.WeightSelection
{
    public static class RepMaxTable
    {
        private static readonly Dictionary<int, double> _percentOfOneRepMax = new()
        {
            [1] = 1.0,
            [2] = 0.955,
            [3] = 0.917,
            [4] = 0.885,
            [5] = 0.857,
            [6] = 0.832,
            [7] = 0.809,
            [8] = 0.788,
            [9] = 0.769,
            [10] = 0.752,
            [11] = 0.736,
            [12] = 0.721,
            [13] = 0.707,
            [14] = 0.694,
            [15] = 0.682,
            [16] = 0.633762,
            [17] = 0.612115,
            [18] = 0.590469,
            [19] = 0.568823,
            [20] = 0.547176
        };

       
        public static double? PercentOfOneRepMax(int reps)
        {
            return _percentOfOneRepMax.TryGetValue(reps, out double percent) ? percent : null;
        }

        public static IReadOnlyList<(int Reps, double Percent)> AllRows()
        {
            var rows = new List<(int, double)>();
            for (int reps = 1; reps <= 20; reps++)
            {
                rows.Add((reps, _percentOfOneRepMax[reps]));
            }
            return rows;
        }
    }

    public static class IntensityLadders
    {
        // Ladder A (load chart) percent reference max
        public static IReadOnlyList<double> LadderA { get; } = new[]
        {
            1.05, 1.025, 1.0, 0.975, 0.95, 0.925, 0.9, 0.875, 0.85, 0.825, 0.8, 0.75, 0.7, 0.65, 0.6
        };

        // Ladder B (worksheet)
        public static IReadOnlyList<double> LadderBPerSet { get; } = new[]
        {
            0.8, 0.9, 0.95, 1.0, 0.9, 0.925, 0.95, 0.975, 1.0, 1.025, 1.05
        };

        // Ladder B (worksheet grid)
        public static IReadOnlyList<double> LadderBGrid { get; } = new[]
        {
            0.75, 0.775, 0.8, 0.825, 0.85, 0.875, 0.9, 0.925, 0.95, 0.975, 1.0, 1.025, 1.05
        };

        // Ladder C (weekly plan)
        public static IReadOnlyList<double> AllLadderC() => new[]
        {
            65.0, 70.0, 75.0, 80.0, 82.5, 84.0, 85.0, 87.5, 90.0, 92.5, 93.0, 95.0, 97.5, 100.0, 102.5, 105.0, 110.0
        };

        // Ladder C
        public static IReadOnlyList<double> NormalizeLadderC() => new[]
        {
            65.0, 70.0, 75.0, 80.0, 82.5, 85.0, 87.5, 90.0, 92.5, 95.0, 97.5, 100.0, 102.5, 105.0, 110.0
        };
    }

    public enum PrescribedLoadKind
    {
        Weight,
        Label
    }

    public sealed record PrescribedLoad
    {
        public PrescribedLoadKind Kind { get; }
        public double WeightLb { get; }
        public string LoadLabel { get; }

        private PrescribedLoad(PrescribedLoadKind kind, double weightLb, string loadLabel)
        {
            Kind = kind;
            WeightLb = weightLb;
            LoadLabel = loadLabel;
        }

        public static PrescribedLoad FromWeight(double weightLb)
        {
            return new PrescribedLoad(PrescribedLoadKind.Weight, weightLb, string.Empty);
        }

        public static PrescribedLoad FromLabel(string loadLabel)
        {
            return new PrescribedLoad(PrescribedLoadKind.Label, 0.0, loadLabel);
        }
    }

    public enum RoundingRule
    {
        None,
        FloorTo5,
        NearestTo5
    }


    public sealed record WeightSelectionOptions
    {
        public RoundingRule Estimated1RmRounding { get; init; } = RoundingRule.FloorTo5;
        public RoundingRule PrescribedRounding { get; init; } = RoundingRule.NearestTo5;
        public RoundingRule CalculatorRounding { get; init; } = RoundingRule.None;
    }
}
