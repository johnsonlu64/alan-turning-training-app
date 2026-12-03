using TuringTrainer.Models;
using TuringTrainer.Models.WeightSelection;

namespace TuringTrainer.BusinessLogic;

public interface IWeightSelectionService
{
    double? RepMaxPercent(int reps);
    double? EstimateOneRepMax(double attemptedWeight, int reps, RoundingRule rule);
    double? PlanFactor(double loadPercentOfRepMax, int reps);
    PrescribedLoad Prescribe(double workingMax, double planFactor, ImplementType implement, string? bandLevel = null);
    string ZeroLoadLabel(ImplementType implement, string? bandLevel);
    double CalculatorLoad(double relativeMax, double repLoadPercent, double relativeIntensity);
}