using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;


public sealed record RestBlock(int Start, int Count, string RestText, int? Seconds)
{
    public int End => Start + Count - 1;

    public bool HasRest => RestText.Length > 0;

    public static RestBlock Empty => new(0, 0, "", null);
}

public static class RestBlocks
{
    public static IReadOnlyList<RestBlock> Group(IReadOnlyList<ExerciseInRoutine> rows)
    {
        List<RestBlock> blocks = new();
        if (rows.Count == 0)
            return blocks;

        int start = 0;
        for (int position = 0; position < rows.Count; position++)
        {
            bool lastRow = position == rows.Count - 1;
            if (!lastRow && SameRest(rows[position], rows[position + 1]))
                continue;

            blocks.Add(new RestBlock(start, position - start + 1,
                rows[position].RestText, rows[position].RestSeconds));
            start = position + 1;
        }

        return blocks;
    }

    public static RestBlock BlockOf(IReadOnlyList<ExerciseInRoutine> rows, int index)
    {
        if (index < 0 || index >= rows.Count)
            return RestBlock.Empty;

        foreach (RestBlock block in Group(rows))
        {
            if (index >= block.Start && index <= block.End)
                return block;
        }

        return RestBlock.Empty;
    }

    public static IReadOnlyList<int> Target(IReadOnlyList<ExerciseInRoutine> rows, int index)
    {
        RestBlock block = BlockOf(rows, index);
        return block.Count == 0 ? Array.Empty<int>() : Range(index, block.End);
    }

    public static void ApplySeconds(IReadOnlyList<ExerciseInRoutine> rows, int index, int? seconds)
    {
        foreach (int position in Target(rows, index))
            rows[position].SetRestSeconds(seconds);
    }

    private static IReadOnlyList<int> Range(int start, int end)
    {
        List<int> indices = new();
        for (int index = start; index <= end; index++)
            indices.Add(index);

        return indices;
    }

    private static bool SameRest(ExerciseInRoutine first, ExerciseInRoutine second) =>
        first.RestSeconds == second.RestSeconds;
}
