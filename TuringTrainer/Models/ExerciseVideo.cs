using Supabase.Postgrest.Attributes;

namespace TuringTrainer.Models;

/// <summary>
/// Read-only view of the exercise table with its tutorial video link.
/// Only used to look videos up. Never insert or update with this class, so the
/// regular Exercise model stays the only one that writes to the table.
/// </summary>
[Table("exercise")]
public class ExerciseVideo : ObservableBaseModel
{
    [PrimaryKey("exercise_id"), Column("exercise_id")]
    public Guid ExerciseId { get; set; }

    [Column("name")]
    public string? Name { get; set; }

    [Column("video_url")]
    public string? VideoUrl { get; set; }
}
