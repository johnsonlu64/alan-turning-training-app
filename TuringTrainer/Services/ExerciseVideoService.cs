using System.Diagnostics;
using TuringTrainer.Models;
using TuringTrainer.Pages;

namespace TuringTrainer.Services;

/// <summary>
/// Finds the tutorial video of an exercise and opens it. The links live in the
/// video_url column of the exercise table. They are read once and kept in memory.
/// An exercise is matched by its id when it has one, otherwise by its name
/// (ignoring capitals and extra spaces).
/// </summary>
public static class ExerciseVideoService
{
    private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
    private static Dictionary<Guid, string>? _byId;
    private static Dictionary<string, string>? _byName;

    /// <summary>Reads the exercise table if it has not been read yet.</summary>
    public static async Task EnsureLoadedAsync()
    {
        if (_byId != null)
            return;

        await Gate.WaitAsync();
        try
        {
            if (_byId != null)
                return;

            var response = await Database.getClient().From<ExerciseVideo>().Get();

            Dictionary<Guid, string> byId = new Dictionary<Guid, string>();
            Dictionary<string, string> byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (ExerciseVideo row in response.Models)
            {
                if (string.IsNullOrWhiteSpace(row.VideoUrl))
                    continue;

                string url = row.VideoUrl.Trim();

                if (row.ExerciseId != Guid.Empty)
                    byId[row.ExerciseId] = url;

                string name = Normalize(row.Name);
                if (name.Length > 0)
                    byName[name] = url;
            }

            _byId = byId;
            _byName = byName;

            Debug.WriteLine($"[Videos] Read {response.Models.Count} exercise row(s); {byId.Count} have a video link.");
        }
        catch (Exception ex)
        {
            // Leave the cache empty so the next page tries again. The exercises
            // simply show no video button until the table can be read.
            Debug.WriteLine("[Videos] Could not read the exercise table: " + ex.Message);
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>The video link of an exercise, or null when it has none.</summary>
    public static string? UrlFor(Guid exerciseId, string exerciseName)
    {
        if (_byId == null || _byName == null)
            return null;

        if (exerciseId != Guid.Empty && _byId.TryGetValue(exerciseId, out string? byId))
            return byId;

        if (_byName.TryGetValue(Normalize(exerciseName), out string? byName))
            return byName;

        Debug.WriteLine($"[Videos] No link found for exercise '{exerciseName}'.");
        return null;
    }

    /// <summary>Gives every exercise that has a video its link. Never removes a link.</summary>
    public static async Task AttachAsync(IEnumerable<BuilderExercise> exercises)
    {
        await EnsureLoadedAsync();

        foreach (BuilderExercise exercise in exercises)
        {
            string? url = UrlFor(exercise.ExerciseId, exercise.Name);
            if (url != null)
                exercise.VideoUrl = url;
        }
    }

    /// <summary>Opens a video in the YouTube app or the browser. Only web links are opened.</summary>
    public static async Task<bool> OpenAsync(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        try
        {
            return await Launcher.Default.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[Videos] Could not open video: " + ex.Message);
            return false;
        }
    }

    private static string Normalize(string? name)
    {
        return string.Join(" ", (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
