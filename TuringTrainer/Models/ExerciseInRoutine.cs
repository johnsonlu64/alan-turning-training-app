namespace TuringTrainer.Models;

using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;

[Table("exerciseinroutine")]
public class ExerciseInRoutine : ObservableBaseModel
{
    Guid _routineId = Guid.Empty;
    Guid _exerciseId = Guid.Empty;
    Guid? _anchorExerciseId;
    bool _isPreworkout;
    string _sectionHeader = "";
    string _notesText = "";
    int? _restSeconds;
    JsonElement _setScheme = JsonSerializer.SerializeToElement(Array.Empty<object>());  // []
    string _index = "";
    string? _videoUrl;
    string? _videoUrl;

    [PrimaryKey("routine_id", false), Column("routine_id")]
    public Guid RoutineId { get => _routineId; set => SetProperty(ref _routineId, value); }

    [PrimaryKey("exercise_id", false), Column("exercise_id")]
    public Guid ExerciseId { get => _exerciseId; set => SetProperty(ref _exerciseId, value); }

    [Column("anchor_exercise_id")]
    public Guid? AnchorExerciseId
    {
        get => _anchorExerciseId;
        set => SetProperty(ref _anchorExerciseId, value);
    }

    [Column("is_preworkout")]
    public bool IsPreworkout
    {
        get => _isPreworkout;
        set => SetProperty(ref _isPreworkout, value);
    }


    [JsonIgnore]
    public string SectionHeader
    {
        get => _sectionHeader;
        set
        {
            if (SetProperty(ref _sectionHeader, value))
                OnPropertyChanged(nameof(ShowsSectionHeader));
        }
    }

    [JsonIgnore]
    public bool ShowsSectionHeader => SectionHeader.Length > 0;

    [JsonIgnore]
    public string NotesText
    {
        get => _notesText;
        set
        {
            if (SetProperty(ref _notesText, value))
                OnPropertyChanged(nameof(HasNotes));
        }
    }

    [JsonIgnore]
    public bool HasNotes => NotesText.Length > 0;

    [JsonIgnore]
    public UnitTypeCode Unit { get; set; }

    [Column("rest_seconds")]
    public int? RestSeconds
    {
        get => _restSeconds;
        set
        {
            if (SetProperty(ref _restSeconds, value))
            {
                OnPropertyChanged(nameof(RestText));
                OnPropertyChanged(nameof(HasRest));
            }
        }
    }


    [JsonIgnore]
    public string RestText => RestPrescriptions.Display(RestSeconds);

    [JsonIgnore]
    public bool HasRest => RestText.Length > 0;

    public void SetRestSeconds(int? seconds)
    {
        RestSeconds = seconds is int value && value > 0 ? value : null;
    }

    [Column("set_scheme")]
    public JsonElement SetScheme { get => _setScheme; set => SetProperty(ref _setScheme, value); }

    public ExerciseInRoutine() { }

    public ExerciseInRoutine(Guid routineId, Guid exerciseId)
    {
        _routineId = routineId;
        _exerciseId = exerciseId;
    }

    [JsonIgnore]
    public string Name { get; set; } = "";

    // Link to the exercise's tutorial video, read from the exercise table. Never stored
    // with the routine row: it is filled in by ExerciseVideoService when the page loads.
    [JsonIgnore]
    public string? VideoUrl
    {
        get => _videoUrl;
        set
        {
            if (SetProperty(ref _videoUrl, value))
                OnPropertyChanged(nameof(HasVideo));
        }
    }

    // True when the exercise has a tutorial video, so the video button is shown.
    [JsonIgnore]
    public bool HasVideo => !string.IsNullOrWhiteSpace(VideoUrl);

    [JsonIgnore]
    public string? VideoUrl
    {
        get => _videoUrl;
        set
        {
            if (SetProperty(ref _videoUrl, value))
                OnPropertyChanged(nameof(HasVideo));
        }
    }

    [JsonIgnore]
    public bool HasVideo => !string.IsNullOrWhiteSpace(_videoUrl);

    [JsonIgnore]
    public string Index { get => _index; set => SetProperty(ref _index, value); }

    [JsonIgnore]
    public ObservableCollection<SetEntry> Sets { get; } = new();

    public void ApplySets()
    {
        Sets.Clear();
        List<SetEntry>? parsed = null;
        try
        {
            parsed = SetScheme.Deserialize<List<SetEntry>>();
        }
        catch (JsonException)
        {
            parsed = null;
        }

        if (parsed != null)
        {
            foreach (SetEntry set in parsed)
            {
                // Sets carry no unit of their own: they take the exercise's unit.
                set.Unit = Unit;
                Sets.Add(set);
            }
        }

        RenumberSets();
    }

    public void CommitSets()
    {
        SetScheme = JsonSerializer.SerializeToElement(
            Sets.Select(set => new { reps = set.Reps, weight_percent = set.WeightPercent }));
    }

    public void AddSet()
    {
        Sets.Add(new SetEntry { Reps = 1, WeightPercent = 75f, Unit = Unit });
        RenumberSets();
    }

    public void RemoveSet(SetEntry set)
    {
        Sets.Remove(set);
        RenumberSets();
    }

    public void MoveSet(int from, int to)
    {
        if (from >= 0 && from < Sets.Count && to >= 0 && to < Sets.Count && from != to)
            Sets.Move(from, to);

        RenumberSets();
    }

    public void AdjustPercent(SetEntry set, int delta)
    {
        if (set.WeightPercent is null)
        {
            if (delta > 0)
                set.WeightPercent = Math.Clamp(5f, 0f, 100f);
            return;
        }

        set.WeightPercent = Math.Clamp(set.WeightPercent.Value + delta, 0f, 100f);
    }

    public void AdjustReps(SetEntry set, int delta)
    {
        set.Reps = Math.Max(1, set.Reps + delta);
    }

    public void RenumberSets()
    {
        for (int i = 0; i < Sets.Count; i++)
            Sets[i].Renumber(i + 1);
    }

    public void Renumber(int position)
    {
        Index = position.ToString("00");
    }
}

// Unit a set is prescribed in: Reps, Time (seconds, is_duration = true), or Band
// (ranked bw<small<purple<green<black<yellow<blue, Decision 17).
public enum UnitTypeCode
{
    Reps,
    Time,
    Band
}

// Labels of the unit_type Postgres enum (migration 0001): reps | time (duration seconds) | band.
public static class UnitTypeCodes
{
    public const string RepsCode = "reps";
    public const string TimeCode = "time";
    public const string BandCode = "band";

    public static UnitTypeCode FromCode(string? code) => code switch
    {
        TimeCode => UnitTypeCode.Time,
        BandCode => UnitTypeCode.Band,
        _ => UnitTypeCode.Reps
    };

    public static string ToCode(this UnitTypeCode unit) => unit switch
    {
        UnitTypeCode.Time => TimeCode,
        UnitTypeCode.Band => BandCode,
        _ => RepsCode
    };

    // The label the builder's set row shows for a unit.
    public static string Label(this UnitTypeCode unit) => unit switch
    {
        UnitTypeCode.Time => "TIME",
        UnitTypeCode.Band => "BAND",
        _ => "REPS"
    };

    public static UnitTypeCode Next(this UnitTypeCode unit) => unit switch
    {
        UnitTypeCode.Reps => UnitTypeCode.Time,
        UnitTypeCode.Time => UnitTypeCode.Band,
        _ => UnitTypeCode.Reps
    };
}

// One prescribed set: reps + weight_percent are stored in set_scheme, with the set's
// own unit; the load/reps text is display-only.
public sealed class SetEntry : ObservableBaseModel
{
    int _reps; float? _weightPercent; string _label = ""; string _loadText = "\u2014";
    string? _unitCode;
    public SetEntry() { }
    [JsonPropertyName("reps")] public int Reps { get => _reps; set { if (SetProperty(ref _reps, value)) { OnPropertyChanged(nameof(RepsText)); OnPropertyChanged(nameof(DoseText)); } } }
    [JsonPropertyName("weight_percent")] public float? WeightPercent { get => _weightPercent; set { if (SetProperty(ref _weightPercent, value)) OnPropertyChanged(nameof(PercentText)); } }
    [JsonIgnore] public string Label { get => _label; set => SetProperty(ref _label, value); }

    // Display-only prescribed load (W5/W6); only reps + weight_percent are stored.
    [JsonIgnore] public string LoadText { get => _loadText; set => SetProperty(ref _loadText, value); }

    // In-memory only: the unit comes from the exercise, so it is never written to
    // set_scheme. Old rows that still carry "unit" load and are then overwritten.
    [JsonIgnore] public string? UnitCode { get => _unitCode; set { if (SetProperty(ref _unitCode, value)) { OnPropertyChanged(nameof(Unit)); OnPropertyChanged(nameof(UnitLabel)); OnPropertyChanged(nameof(DoseText)); OnPropertyChanged(nameof(DoseLabel)); OnPropertyChanged(nameof(IsTimed)); } } }

    [JsonIgnore] public UnitTypeCode Unit { get => UnitTypeCodes.FromCode(_unitCode); set => UnitCode = value.ToCode(); }

    [JsonIgnore] public string UnitLabel => Unit.Label();

    [JsonIgnore] public bool IsTimed => Unit == UnitTypeCode.Time;
    [JsonIgnore] public string DoseText => IsTimed ? Reps + " SEC" : "x " + Reps;

    // The caption under the dose editor: it names what the number counts in.
    [JsonIgnore] public string DoseLabel => IsTimed ? "SECONDS" : "REPS";
    [JsonIgnore] public string PercentText => WeightPercent is null ? "unset" : WeightPercent.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%";
    [JsonIgnore] public string RepsText => "x " + Reps;
    public void Renumber(int position) => Label = $"SET {position}";
}

// One built-in rest length (Decision 13). These are app data, not a table: the row stores
// only rest_seconds, and this list supplies the label and the cluster flag.
public sealed class RestPrescription
{
    public RestPrescription(int seconds, string label, bool isCluster = false)
    {
        Seconds = seconds;
        Label = label;
        IsCluster = isCluster;
    }

    public int Seconds { get; }

    public string Label { get; }

    // A cluster rest is a short intra-set rest; it is still just a number of seconds.
    public bool IsCluster { get; }
}

// The built-in rest lengths the builder offers. Nothing is stored for them: a row keeps
// rest_seconds, and this list only names the lengths it recognises.
public static class RestPrescriptions
{
    // Offered in this order. Cluster rests are the short intra-set ones.
    public static IReadOnlyList<RestPrescription> All { get; } = new[]
    {
        new RestPrescription(30, ":30 rest"),
        new RestPrescription(45, ":45 rest"),
        new RestPrescription(60, ":60 rest"),
        new RestPrescription(75, ":75 rest"),
        new RestPrescription(90, ":90 rest"),
        new RestPrescription(105, "1:45 rest"),
        new RestPrescription(120, "2:00 rest"),
        new RestPrescription(150, "2:30 rest"),
        new RestPrescription(180, "3:00 rest"),
        new RestPrescription(210, "3:30 rest"),
        new RestPrescription(240, "4:00 rest"),
        new RestPrescription(270, "4:30 rest"),
        new RestPrescription(300, "5:00 rest"),
        new RestPrescription(330, "5:30 rest"),
        new RestPrescription(360, "6:00 rest"),
        new RestPrescription(15, "cluster :15", isCluster: true),
        new RestPrescription(20, "cluster :20", isCluster: true)
    };

    // The built-in length with these seconds, or null for a custom number.
    public static RestPrescription? ForSeconds(int? seconds)
    {
        if (seconds is not int value || value <= 0)
            return null;

        foreach (RestPrescription prescription in All)
        {
            if (prescription.Seconds == value)
                return prescription;
        }

        return null;
    }

    public static bool IsCluster(int? seconds) => ForSeconds(seconds)?.IsCluster ?? false;

    // Same shape as the seeded labels: ":45 rest" under a minute, "1:45 rest" above.
    public static string Label(int seconds)
    {
        if (seconds <= 0)
            return "";

        int minutes = seconds / 60;
        int remainder = seconds % 60;
        return minutes == 0
            ? ":" + remainder.ToString("00", CultureInfo.InvariantCulture) + " rest"
            : minutes.ToString(CultureInfo.InvariantCulture) + ":" +
              remainder.ToString("00", CultureInfo.InvariantCulture) + " rest";
    }

    // A built-in length keeps its own label (so a cluster reads "cluster :15"); any other
    // length renders in the same shape, e.g. "1:40 rest".
    public static string Display(int? seconds)
    {
        if (ForSeconds(seconds) is RestPrescription prescription)
            return prescription.Label;

        return seconds is int value ? Label(value) : "";
    }
}
