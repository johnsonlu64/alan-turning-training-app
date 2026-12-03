using System;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.BusinessLogic;

public class OrganizationAnchorExerciseService : IOrganizationAnchorExerciseService
{
    private readonly IOrganizationAnchorExerciseRepository _anchorExerciseRepository;

    public OrganizationAnchorExerciseService(IOrganizationAnchorExerciseRepository anchorExerciseRepository)
    {
        _anchorExerciseRepository = anchorExerciseRepository;
    }

    public OrganizationAnchorExerciseService()
        : this(new OrganizationAnchorExerciseRepository())
    {
    }

    public async Task<List<OrganizationAnchorExercise>> GetAnchorsAsync(Guid organizationId)
    {
        return await _anchorExerciseRepository.GetByOrganizationAsync(organizationId);
    }

    public async Task<OrganizationAnchorExerciseError> SetAnchorsAsync(Guid organizationId, IReadOnlyList<Guid> exerciseIds)
    {
        if (organizationId == Guid.Empty)
        {
            return OrganizationAnchorExerciseError.OrgNotResolved;
        }

        List<Guid> desired = new();
        foreach (Guid exerciseId in exerciseIds)
        {
            if (exerciseId == Guid.Empty)
            {
                return OrganizationAnchorExerciseError.InvalidExercise;
            }

            if (desired.Contains(exerciseId))
            {
                return OrganizationAnchorExerciseError.DuplicateAnchor;
            }

            desired.Add(exerciseId);
        }

        List<OrganizationAnchorExercise> existing = await _anchorExerciseRepository.GetByOrganizationAsync(organizationId);

        foreach (OrganizationAnchorExercise row in existing)
        {
            if (!desired.Contains(row.ExerciseId))
            {
                if (!await _anchorExerciseRepository.DeleteAsync(row.Id))
                {
                    return OrganizationAnchorExerciseError.DBWriteError;
                }
            }
        }

        foreach (Guid exerciseId in desired)
        {
            OrganizationAnchorExercise? row = existing.FirstOrDefault(candidate => candidate.ExerciseId == exerciseId);
            row ??= new OrganizationAnchorExercise(organizationId, exerciseId);

            if (!await _anchorExerciseRepository.UpsertAsync(row))
            {
                return OrganizationAnchorExerciseError.DBWriteError;
            }
        }

        return OrganizationAnchorExerciseError.NoError;
    }

    public async Task<OrganizationAnchorExerciseError> RemoveAsync(Guid organizationId, Guid exerciseId)
    {
        if (organizationId == Guid.Empty)
        {
            return OrganizationAnchorExerciseError.OrgNotResolved;
        }

        if (exerciseId == Guid.Empty)
        {
            return OrganizationAnchorExerciseError.InvalidExercise;
        }

        List<OrganizationAnchorExercise> existing = await _anchorExerciseRepository.GetByOrganizationAsync(organizationId);
        OrganizationAnchorExercise? row = existing.FirstOrDefault(candidate => candidate.ExerciseId == exerciseId);
        if (row is null)
        {
            return OrganizationAnchorExerciseError.NoError;
        }

        bool deleted = await _anchorExerciseRepository.DeleteAsync(row.Id);
        return deleted ? OrganizationAnchorExerciseError.NoError : OrganizationAnchorExerciseError.DBWriteError;
    }
}