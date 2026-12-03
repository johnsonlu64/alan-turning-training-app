using System;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.BusinessLogic;

public class OrganizationExerciseMetadataService : IOrganizationExerciseMetadataService
{
    private readonly IOrganizationExerciseMetadataRepository _exerciseMetadataRepository;

    public OrganizationExerciseMetadataService(IOrganizationExerciseMetadataRepository exerciseMetadataRepository)
    {
        _exerciseMetadataRepository = exerciseMetadataRepository;
    }

    public async Task<OrganizationExerciseConfigurationSummary> GetConfigurationAsync(Guid organizationId)
    {
        List<OrganizationExerciseMetadata> rows = await _exerciseMetadataRepository.GetByOrganizationAsync(organizationId);

        return new OrganizationExerciseConfigurationSummary
        {
            DerivedMaxCount = rows.Count(row => row.HasDerivedMax),
            WorkingMaxCount = rows.Count(row => row.HasWorkingMax),
            TotalCount = rows.Count
        };
    }

    public Task<List<OrganizationExerciseMetadata>> GetMetadataAsync(Guid organizationId) =>
        organizationId == Guid.Empty
            ? Task.FromResult(new List<OrganizationExerciseMetadata>())
            : _exerciseMetadataRepository.GetByOrganizationAsync(organizationId);

    public Task<OrganizationExerciseMetadata?> GetMetadataAsync(Guid organizationId, Guid exerciseId) =>
        organizationId == Guid.Empty || exerciseId == Guid.Empty
            ? Task.FromResult<OrganizationExerciseMetadata?>(null)
            : _exerciseMetadataRepository.GetAsync(organizationId, exerciseId);

    public async Task<string> GetNoteAsync(Guid organizationId, Guid exerciseId) =>
        (await GetMetadataAsync(organizationId, exerciseId))?.NoteText?.Trim() ?? "";

    public async Task<OrganizationExerciseMetadataError> SetNoteAsync(Guid organizationId, Guid exerciseId, string? text)
    {
        if (organizationId == Guid.Empty)
            return OrganizationExerciseMetadataError.OrgNotResolved;

        if (exerciseId == Guid.Empty)
            return OrganizationExerciseMetadataError.InvalidExercise;

        OrganizationExerciseMetadata? row = await _exerciseMetadataRepository.GetAsync(organizationId, exerciseId);
        string? note = string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        if (row is null)
        {
            if (note is null)
                return OrganizationExerciseMetadataError.NoError;

            row = new OrganizationExerciseMetadata
            {
                OrganizationId = organizationId,
                ExerciseId = exerciseId,
                CreatedAt = DateTime.UtcNow
            };
        }

        row.NoteText = note;
        row.UpdatedAt = DateTime.UtcNow;

        return await SaveAsync(row);
    }

    public async Task<OrganizationExerciseMetadataError> SetDerivedMaxAsync(Guid organizationId, Guid childExerciseId, Guid parentExerciseId, double multiplier)
    {
        if (organizationId == Guid.Empty)
            return OrganizationExerciseMetadataError.OrgNotResolved;

        if (childExerciseId == Guid.Empty || parentExerciseId == Guid.Empty)
            return OrganizationExerciseMetadataError.InvalidExercise;

        if (double.IsNaN(multiplier) || double.IsInfinity(multiplier) || multiplier <= 0)
            return OrganizationExerciseMetadataError.InvalidConfig;

        DateTime now = DateTime.UtcNow;
        OrganizationExerciseMetadata? row = await _exerciseMetadataRepository.GetAsync(organizationId, childExerciseId)
            ?? new OrganizationExerciseMetadata
            {
                OrganizationId = organizationId,
                ExerciseId = childExerciseId,
                CreatedAt = now
            };

        row.DerivedFromExerciseId = parentExerciseId;
        row.Multiplier = multiplier;

        // Derived max and a working max are alternatives, so other half is cleared
        row.WorkingMaxCoefficient = null;
        row.AnchorExerciseId = null;
        row.UpdatedAt = now;

        return await SaveAsync(row);
    }

    public async Task<OrganizationExerciseMetadataError> SetWorkingMaxAsync(Guid organizationId, Guid exerciseId, double coefficient, Guid anchorExerciseId)
    {
        if (organizationId == Guid.Empty)
            return OrganizationExerciseMetadataError.OrgNotResolved;

        if (exerciseId == Guid.Empty)
            return OrganizationExerciseMetadataError.InvalidExercise;

        if (anchorExerciseId == Guid.Empty)
            return OrganizationExerciseMetadataError.AnchorNotConfigured;

        // Coefficient grid validation range is 0-1.5 (MVP plan Screen 1).
        if (double.IsNaN(coefficient) || double.IsInfinity(coefficient) || coefficient < 0 || coefficient > 1.5)
            return OrganizationExerciseMetadataError.InvalidConfig;

        DateTime now = DateTime.UtcNow;
        OrganizationExerciseMetadata? row = await _exerciseMetadataRepository.GetAsync(organizationId, exerciseId)
            ?? new OrganizationExerciseMetadata
            {
                OrganizationId = organizationId,
                ExerciseId = exerciseId,
                CreatedAt = now
            };

        row.WorkingMaxCoefficient = coefficient;
        row.AnchorExerciseId = anchorExerciseId;
        row.Multiplier = null;
        row.DerivedFromExerciseId = null;
        row.UpdatedAt = now;

        return await SaveAsync(row);
    }

    public async Task<OrganizationExerciseMetadataError> DeleteAsync(Guid organizationId, Guid exerciseId)
    {
        if (organizationId == Guid.Empty)
            return OrganizationExerciseMetadataError.OrgNotResolved;

        if (exerciseId == Guid.Empty)
            return OrganizationExerciseMetadataError.InvalidExercise;

        OrganizationExerciseMetadata? row = await _exerciseMetadataRepository.GetAsync(organizationId, exerciseId);
        if (row is null)
            return OrganizationExerciseMetadataError.NoError;

        return await _exerciseMetadataRepository.DeleteAsync(row.Id)
            ? OrganizationExerciseMetadataError.NoError
            : OrganizationExerciseMetadataError.DBWriteError;
    }

    private async Task<OrganizationExerciseMetadataError> SaveAsync(OrganizationExerciseMetadata row)
    {
        if (row.IsEmpty)
        {
            if (row.Id == Guid.Empty)
                return OrganizationExerciseMetadataError.NoError;

            return await _exerciseMetadataRepository.DeleteAsync(row.Id)
                ? OrganizationExerciseMetadataError.NoError
                : OrganizationExerciseMetadataError.DBWriteError;
        }

        return await _exerciseMetadataRepository.UpsertAsync(row)
            ? OrganizationExerciseMetadataError.NoError
            : OrganizationExerciseMetadataError.DBWriteError;
    }
}
