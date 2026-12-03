namespace TuringTrainer.Models;

using System;
using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;

[Table("exercise")]
public class Exercise : ObservableBaseModel
{
    Guid _exercise_id = Guid.Empty;
    string _name = "";
    string? _implementTypeName;
    string? _unitType;

    [PrimaryKey("exercise_id"), Column("exercise_id")]
    public Guid ExerciseId
    {
        get { return _exercise_id; }
        set { SetProperty(ref _exercise_id, value); }
    }

    [Column("name")]
    public string Name
    {
        get { return _name; }
        set { SetProperty(ref _name, value); }
    }

    [Column("implement_type")]
    public string? ImplementTypeName
    {
        get => _implementTypeName;
        set => SetProperty(ref _implementTypeName, value);
    }

    [JsonIgnore]
    public ImplementType Implement => ImplementTypeCodes.FromCode(ImplementTypeName);

    [Column("unit_type")]
    public string? UnitType
    {
        get => _unitType;
        set => SetProperty(ref _unitType, value);
    }

    [JsonIgnore]
    public UnitTypeCode Unit => UnitTypeCodes.FromCode(UnitType);

    public Exercise() { }

    public Exercise(Guid exerciseId,
                    string name = "")
    {
        _exercise_id = exerciseId;
        _name = name;
    }

    public override string ToString()
    {
        return string.Format("Id: {0}, Name: {1}", ExerciseId, Name);
    }

    public override bool Equals(object? item)
    {
        if (item == null || GetType() != item.GetType())
        {
            return false;
        }

        Exercise other = (Exercise)item;
        return ExerciseId == other.ExerciseId;
    }

    public override int GetHashCode()
    {
        return ExerciseId.GetHashCode();
    }
}

public enum ImplementType
{
    Barbell,
    Dumbbell,
    Band,
    Cable,
    Machine,
    Bodyweight,
    Other
}

public static class ImplementTypeCodes
{
    public static ImplementType FromCode(string? code) => code switch
    {
        "barbell" => ImplementType.Barbell,
        "dumbbell" => ImplementType.Dumbbell,
        "band" => ImplementType.Band,
        "cable" => ImplementType.Cable,
        "machine" => ImplementType.Machine,
        "bodyweight" => ImplementType.Bodyweight,
        _ => ImplementType.Other
    };
}

[Table("organization_exercise_metadata")]
public class OrganizationExerciseMetadata : ObservableBaseModel
{
    Guid _id = Guid.Empty;
    Guid _organizationId = Guid.Empty;
    Guid _exerciseId = Guid.Empty;
    string? _noteText;
    Guid? _derivedFromExerciseId;
    double? _multiplier;
    double? _workingMaxCoefficient;
    Guid? _anchorExerciseId;
    DateTime? _createdAt;
    DateTime? _updatedAt;

    [PrimaryKey("id"), Column("id")]
    public Guid Id
    {
        get { return _id; }
        set { SetProperty(ref _id, value); }
    }

    [Column("organization_id")]
    public Guid OrganizationId
    {
        get { return _organizationId; }
        set { SetProperty(ref _organizationId, value); }
    }

    [Column("exercise_id")]
    public Guid ExerciseId
    {
        get { return _exerciseId; }
        set { SetProperty(ref _exerciseId, value); }
    }

    [Column("note_text")]
    public string? NoteText
    {
        get => _noteText;
        set
        {
            if (SetProperty(ref _noteText, value))
                OnPropertyChanged(nameof(HasNote));
        }
    }

    [Column("derived_from_exercise_id")]
    public Guid? DerivedFromExerciseId
    {
        get { return _derivedFromExerciseId; }
        set { SetProperty(ref _derivedFromExerciseId, value); }
    }

    [Column("multiplier")]
    public double? Multiplier
    {
        get { return _multiplier; }
        set { SetProperty(ref _multiplier, value); }
    }

    [Column("working_max_coefficient")]
    public double? WorkingMaxCoefficient
    {
        get { return _workingMaxCoefficient; }
        set { SetProperty(ref _workingMaxCoefficient, value); }
    }

    [Column("anchor_exercise_id")]
    public Guid? AnchorExerciseId
    {
        get { return _anchorExerciseId; }
        set { SetProperty(ref _anchorExerciseId, value); }
    }

    [Column("created_at")]
    public DateTime? CreatedAt
    {
        get { return _createdAt; }
        set { SetProperty(ref _createdAt, value); }
    }

    [Column("updated_at")]
    public DateTime? UpdatedAt
    {
        get { return _updatedAt; }
        set { SetProperty(ref _updatedAt, value); }
    }

    [JsonIgnore]
    public bool HasNote => !string.IsNullOrWhiteSpace(NoteText);

    [JsonIgnore]
    public bool HasDerivedMax => DerivedFromExerciseId is not null && Multiplier is not null;

    [JsonIgnore]
    public bool HasWorkingMax => WorkingMaxCoefficient is not null && AnchorExerciseId is not null;

    [JsonIgnore]
    public bool IsEmpty => !HasNote && !HasDerivedMax && !HasWorkingMax;
}

public sealed class OrganizationExerciseConfigurationSummary
{
    public int DerivedMaxCount { get; init; }
    public int WorkingMaxCount { get; init; }
    public int TotalCount { get; init; }

    public bool IsConfigured
    {
        get { return TotalCount > 0; }
    }
}

public enum OrganizationExerciseMetadataError
{
    NoError,
    OrgNotResolved,
    InvalidExercise,
    InvalidConfig,
    AnchorNotConfigured,
    DuplicateConfig,
    DBWriteError
}

[Table("organization_anchor_exercises")]
public class OrganizationAnchorExercise : ObservableBaseModel
{
    Guid _id = Guid.Empty;
    Guid _organizationId = Guid.Empty;
    Guid _exerciseId = Guid.Empty;
    DateTime? _createdAt;
    DateTime? _updatedAt;

    [PrimaryKey("id"), Column("id")]
    public Guid Id
    {
        get { return _id; }
        set { SetProperty(ref _id, value); }
    }

    [Column("organization_id")]
    public Guid OrganizationId
    {
        get { return _organizationId; }
        set { SetProperty(ref _organizationId, value); }
    }

    [Column("exercise_id")]
    public Guid ExerciseId
    {
        get { return _exerciseId; }
        set { SetProperty(ref _exerciseId, value); }
    }

    [Column("created_at")]
    public DateTime? CreatedAt
    {
        get { return _createdAt; }
        set { SetProperty(ref _createdAt, value); }
    }

    [Column("updated_at")]
    public DateTime? UpdatedAt
    {
        get { return _updatedAt; }
        set { SetProperty(ref _updatedAt, value); }
    }

    public OrganizationAnchorExercise() { }

    public OrganizationAnchorExercise(Guid organizationId, Guid exerciseId)
    {
        _organizationId = organizationId;
        _exerciseId = exerciseId;
    }
}

public enum OrganizationAnchorExerciseError
{
    NoError,
    OrgNotResolved,
    InvalidExercise,
    DuplicateAnchor,
    DBWriteError
}

public enum ExerciseAdditionError
{
    ExerciseAlreadyExists,
    DuplicateExerciseId,
    InvalidId,
    InvalidName,
    DBAdditionError,
    NoError
}

public enum ExerciseDeletionError
{
    ExerciseNotFound,
    DBDeletionError,
    NoError
}

public enum ExerciseEditError
{
    ExerciseNotFound,
    InvalidFieldError,
    DBEditError,
    NoError
}

public enum ExerciseInRoutineAdditionError
{
    InvalidRoutineId,
    InvalidSelection,
    InvalidExerciseId,
    DuplicateExerciseId,
    DBWriteError,
    NoError
}
