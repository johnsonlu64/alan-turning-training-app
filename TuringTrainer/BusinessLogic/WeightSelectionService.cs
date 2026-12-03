using TuringTrainer.Models;
using TuringTrainer.Models.WeightSelection;

namespace TuringTrainer.BusinessLogic;

/// <summary>
/// Pure weight-selection equation engine (MVP plan section 5). Every number a UI
/// shows must trace to one of these methods. No DB, no I/O: the reference tables
/// live in <see cref="RepMaxTable"/> and <see cref="IntensityLadders"/>.
/// </summary>
public class WeightSelectionService : IWeightSelectionService
{
    private const string UnknownLabel = "\u2014";

    private readonly WeightSelectionOptions _options;

    public WeightSelectionService()
        : this(new WeightSelectionOptions())
    {
    }

    public WeightSelectionService(WeightSelectionOptions options)
    {
        _options = options ?? new WeightSelectionOptions();
    }

    /// <summary>W1: fraction of 1RM at <paramref name="reps"/>, or null outside 1..20.</summary>
    public double? RepMaxPercent(int reps)
    {
        return RepMaxTable.PercentOfOneRepMax(reps);
    }

    /// <summary>
    /// W2 (inverse 1RM estimation): estimated_1RM = attempted_weight / %1RM_at_reps,
    /// rounded per <paramref name="rule"/> (FLOOR to 5 for W2, Decision 4 and 7).
    /// Applies to every lift including clean.
    /// <para>Worked example: 150 lb at 5 reps -> FLOOR(150 / 0.857, 5) = 175.</para>
    /// <para>
    /// Boundary fix: the quotient is computed in <see cref="decimal"/> before flooring.
    /// In binary floating point 150.45 / 0.885 evaluates to 169.99999999999997, which
    /// floored to 165 instead of the intended 170. Decimal arithmetic makes the exact
    /// quotient 170.0 available at the 5 lb boundary.
    /// </para>
    /// </summary>
    public double? EstimateOneRepMax(double attemptedWeight, int reps, RoundingRule rule)
    {
        double? percent = RepMaxPercent(reps);
        if (percent is null)
        {
            return null;
        }

        decimal raw = (decimal)attemptedWeight / (decimal)percent.Value;
        return rule switch
        {
            RoundingRule.FloorTo5 => (double)(Math.Floor(raw / 5.0m) * 5.0m),
            RoundingRule.NearestTo5 => (double)(Math.Round(raw / 5.0m, MidpointRounding.AwayFromZero) * 5.0m),
            _ => (double)raw
        };
    }

    /// <summary>
    /// W5 (the weekly plan driver): plan_factor = load% / 100 x %1RM_at_reps.
    /// Returns null when reps are outside 1..20 (null = no prescription that week,
    /// never 0).
    /// <para>Example: 85% at 3 reps -> 0.85 x 0.917 = 0.77945.</para>
    /// <para>
    /// Unit contract: <paramref name="loadPercentOfRepMax"/> is in PERCENT units, so 85
    /// means 0.85. The planned DB column stores a fraction (0.85), not a percent,
    /// so callers must convert percent -> fraction before persisting and must pass
    /// the percent form here.
    /// </para>
    /// </summary>
    public double? PlanFactor(double loadPercentOfRepMax, int reps)
    {
        double? percent = RepMaxPercent(reps);
        if (percent is null)
        {
            return null;
        }

        return loadPercentOfRepMax / 100.0 * percent.Value;
    }

    /// <summary>
    /// W6: prescribed weight = MROUND(working_max x plan_factor, 5) (nearest 5 lb,
    /// half away from zero). If the computed weight is 0 the implement-type label
    /// renders instead (Decision 20); if inputs are non-finite or negative the
    /// "—" marker renders.
    /// <para>Worked examples (plan factor -> working max -> prescribed):</para>
    /// <para>low hang clean (clean x 0.9 = 139.5): 0.77945/0.802375/0.8253 -> 110/110/115.</para>
    /// <para>back squat (x 1 = 245): 0.6304/0.6698/0.7092 -> 155/165/175.</para>
    /// <para>close grip press (bench x 0.85 = 97.75): 0.5768/0.61285/0.6489 -> 55/60/65.</para>
    /// </summary>
    public PrescribedLoad Prescribe(double workingMax, double planFactor, ImplementType implement, string? bandLevel = null)
    {
        bool invalid = double.IsNaN(workingMax) || double.IsInfinity(workingMax) || workingMax < 0
                    || double.IsNaN(planFactor) || double.IsInfinity(planFactor) || planFactor < 0;
        if (invalid)
        {
            return PrescribedLoad.FromLabel(UnknownLabel);
        }

        double raw = workingMax * planFactor;
        double rounded = _options.PrescribedRounding switch
        {
            RoundingRule.FloorTo5 => Math.Floor(raw / 5.0) * 5.0,
            RoundingRule.NearestTo5 => Math.Round(raw / 5.0, MidpointRounding.AwayFromZero) * 5.0,
            _ => raw
        };

        if (rounded <= 0.0)
        {
            return PrescribedLoad.FromLabel(ZeroLoadLabel(implement, bandLevel));
        }

        return PrescribedLoad.FromWeight(rounded);
    }

    /// <summary>
    /// Decision 20 deterministic zero-load label: barbell "(bar)", dumbbell "(db)",
    /// bodyweight "(bw)", cable "(cable)", machine "(machine)", band its level,
    /// other "—" (the workbook's three inconsistent hardcoded fallbacks replaced).
    /// </summary>
    public string ZeroLoadLabel(ImplementType implement, string? bandLevel)
    {
        switch (implement)
        {
            case ImplementType.Barbell:
                return "(bar)";
            case ImplementType.Dumbbell:
                return "(db)";
            case ImplementType.Bodyweight:
                return "(bw)";
            case ImplementType.Cable:
                return "(cable)";
            case ImplementType.Machine:
                return "(machine)";
            case ImplementType.Band:
                return string.IsNullOrWhiteSpace(bandLevel) ? UnknownLabel : bandLevel;
            default:
                return UnknownLabel;
        }
    }

    /// <summary>
    /// W7 (pure calculator, reference-only path): load = relative_max x rep_load_%1RM
    /// x relative_intensity, with NO rounding (Decision 7).
    /// <para>Example: 0.917 x 0.8 x 0.85 = 0.62356.</para>
    /// </summary>
    public double CalculatorLoad(double relativeMax, double repLoadPercent, double relativeIntensity)
    {
        return relativeMax * repLoadPercent * relativeIntensity;
    }
}