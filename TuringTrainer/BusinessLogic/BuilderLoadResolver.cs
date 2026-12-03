using TuringTrainer.Models;
using TuringTrainer.Models.WeightSelection;

namespace TuringTrainer.BusinessLogic;

public static class BuilderLoadResolver
{
    private const string Unknown = "-";

    public static double? EffectiveOneRepMax(Guid exerciseId,
                                         IReadOnlyDictionary<Guid, double> recorded,
                                         IReadOnlyDictionary<Guid, (Guid Parent, double Multiplier)> derived,
                                         int depth = 0)
    {
        if (recorded.TryGetValue(exerciseId, out double max))
            return max;

        if (depth < 3
            && derived.TryGetValue(exerciseId, out (Guid Parent, double Multiplier) rule)
            && EffectiveOneRepMax(rule.Parent, recorded, derived, depth + 1) is double parent)
            return parent * rule.Multiplier;

        return null;
    }

    public static double? WorkingMax(Guid exerciseId,
                                     Guid? anchorExerciseId,
                                     Guid? organizationId,
                                     double? coefficient,
                                     Guid? coefficientAnchorId,
                                     IReadOnlyDictionary<Guid, double> recorded,
                                     IReadOnlyDictionary<Guid, (Guid Parent, double Multiplier)> derived)
    {
        if (anchorExerciseId is not Guid anchorId || anchorId == Guid.Empty)
            return EffectiveOneRepMax(exerciseId, recorded, derived);

        if (organizationId is null
            || coefficient is not double factor
            || coefficientAnchorId != anchorId)
            return null;

        return EffectiveOneRepMax(anchorId, recorded, derived) is double anchorMax
            ? factor * anchorMax
            : null;
    }


    public static string FormatLoad(double? workingMax,
                                    SetEntry set,
                                    ImplementType implement,
                                    IWeightSelectionService weights,
                                    string? bandLevel = null)
    {
        if (set.Unit == UnitTypeCode.Band)
            return weights.ZeroLoadLabel(ImplementType.Band, bandLevel);

        if (workingMax is not double max || set.WeightPercent is not float percent)
            return Unknown;

        double? planFactor = weights.PlanFactor(percent, set.Reps);
        if (planFactor is not double factor)
            return Unknown;

        PrescribedLoad load = weights.Prescribe(max, factor, implement);
        return load.Kind == PrescribedLoadKind.Weight
            ? FormattableString.Invariant($"{load.WeightLb:0.#} LB")
            : load.LoadLabel;
    }

    public static string UnitLabel(UnitTypeCode unit) => unit.Label();
}
