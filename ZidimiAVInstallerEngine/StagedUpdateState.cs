using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZidimiAVInstallerEngine;

/// <summary>
/// The little the installer has to know about the last run of the updater: which version
/// waits in the staging folder. The updater itself keeps the whole record in its own file.
/// </summary>
public sealed class StagedUpdateState
{
    /// <summary>The version that waits in the staging folder and has not been installed yet.</summary>
    [JsonPropertyName("pendingSoftwareVersion")]
    public string PendingSoftwareVersion { get; set; } = string.Empty;

    /// <summary>
    /// Reads the state of the last run. A file that is not there, or that cannot be read,
    /// means: there is no new version waiting.
    /// </summary>
    public static StagedUpdateState Load()
    {
        try
        {
            string file = ZidimiInstallerPaths.UpdateStatusFile;
            if (!File.Exists(file)) return new StagedUpdateState();

            string json = File.ReadAllText(file);
            return JsonSerializer.Deserialize<StagedUpdateState>(json) ?? new StagedUpdateState();
        }
        catch (IOException)
        {
            return new StagedUpdateState();
        }
        catch (UnauthorizedAccessException)
        {
            return new StagedUpdateState();
        }
        catch (JsonException)
        {
            return new StagedUpdateState();
        }
    }
}
