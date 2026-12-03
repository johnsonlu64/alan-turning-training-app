using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public static class RoutineSections
{
    public const string PreworkoutName = "Preworkout";
    public const string MainName = "Main";

    public static IReadOnlyList<ExerciseInRoutine> Order(IReadOnlyList<ExerciseInRoutine> rows)
    {
        List<ExerciseInRoutine> ordered = new(rows.Count);
        ordered.AddRange(rows.Where(row => row.IsPreworkout));
        ordered.AddRange(rows.Where(row => !row.IsPreworkout));
        return ordered;
    }

    public static void MarkHeaders(IReadOnlyList<ExerciseInRoutine> orderedRows)
    {
        bool previousPreworkout = false;
        bool first = true;

        foreach (ExerciseInRoutine row in orderedRows)
        {
            bool changed = first || row.IsPreworkout != previousPreworkout;
            row.SectionHeader = changed ? (row.IsPreworkout ? PreworkoutName : MainName).ToUpperInvariant() : "";
            previousPreworkout = row.IsPreworkout;
            first = false;
        }
    }

    public static IReadOnlyList<ExerciseInRoutine> WorkRows(IReadOnlyList<ExerciseInRoutine> rows) =>
        rows.Where(row => !row.IsPreworkout).ToList();
}
