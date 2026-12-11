namespace TuringTrainer.Models;

using Supabase.Postgrest.Attributes;

// Classes table in Supabase
[Table("classes")]
public class Class : ObservableBaseModel
{
    // private fields to store important class information
    private Guid _classId = Guid.Empty;
    private Guid _organizationId = Guid.Empty;
    private Guid _coachId = Guid.Empty;
    private string _name = string.Empty;

    // The unique class ID to identify the class
    [PrimaryKey("class_id",false), Column("class_id")]
    public Guid ClassId
    {
        get => _classId;
        set => SetProperty(ref _classId, value);
    }

    // Organization ID to identify which organization the class is in
    [Column("organization_id")]
    public Guid OrganizationId
    {
        get => _organizationId;
        set => SetProperty(ref _organizationId, value);
    }

    // The coach ID to identify which coach is assigned to that class
    [Column("coach_id")]
    public Guid CoachId
    {
        get => _coachId;
        set => SetProperty(ref _coachId, value);
    }

    // The name of the class
    [Column("name")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    // constructor
    public Class()
    {
    }

    // constructor to assign and create a class with it's information
    public Class(Guid classId, Guid coachId, string name)
    {
        _classId = classId;
        _coachId = coachId;
        _name = name;
    }
}
