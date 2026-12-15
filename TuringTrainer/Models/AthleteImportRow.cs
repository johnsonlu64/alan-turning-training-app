namespace TuringTrainer.Models;

public sealed class AthleteImportRow
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleInitial { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string SportName { get; set; } = string.Empty;
    public decimal BodyWeight { get; set; }
    public decimal BackSquat { get; set; }
    public decimal BenchPress { get; set; }
    public decimal Deadlift { get; set; }
    public string ValidationMessage { get; set; } = string.Empty;
    public bool IsValid => string.IsNullOrEmpty(ValidationMessage);
}
