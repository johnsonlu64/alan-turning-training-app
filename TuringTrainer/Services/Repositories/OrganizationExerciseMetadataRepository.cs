using System;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class OrganizationExerciseMetadataRepository : IOrganizationExerciseMetadataRepository
{
    private readonly Supabase.Client _client = Database.getClient();

    public async Task<List<OrganizationExerciseMetadata>> GetByOrganizationAsync(Guid organizationId)
    {
        try
        {
            var response = await _client.From<OrganizationExerciseMetadata>()
                .Where(row => row.OrganizationId == organizationId)
                .Get();

            return response.Models.ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error fetching organization exercise metadata: " + ex.Message);
            return new List<OrganizationExerciseMetadata>();
        }
    }

    public async Task<OrganizationExerciseMetadata?> GetAsync(Guid organizationId, Guid exerciseId)
    {
        try
        {
            var response = await _client.From<OrganizationExerciseMetadata>()
                .Where(row => row.OrganizationId == organizationId)
                .Where(row => row.ExerciseId == exerciseId)
                .Get();

            return response.Models.FirstOrDefault();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error fetching organization exercise metadata for exercise: " + ex.Message);
            return null;
        }
    }

    public async Task<bool> UpsertAsync(OrganizationExerciseMetadata row)
    {
        try
        {
            if (row.Id != Guid.Empty)
            {
                await _client.From<OrganizationExerciseMetadata>().Update(row);
            }
            else
            {
                row.Id = Guid.NewGuid();
                await _client.From<OrganizationExerciseMetadata>().Insert(row);
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error writing organization exercise metadata: " + ex.Message);
            return false;
        }
    }

    public async Task<bool> DeleteAsync(Guid organizationExerciseMetadataId)
    {
        try
        {
            await _client.From<OrganizationExerciseMetadata>()
                .Where(row => row.Id == organizationExerciseMetadataId)
                .Delete();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error deleting organization exercise metadata: " + ex.Message);
            return false;
        }
    }
}
