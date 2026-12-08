using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Reads and writes the player's save as JSON in Application.persistentDataPath.
/// Works the same on Android and PC. The file has a version field so later changes
/// to PlayerData can migrate old saves instead of losing them.
/// </summary>
public static class SaveSystem
{
    /// <summary>Bump when a change to PlayerData needs a migration step in <see cref="Migrate"/>.</summary>
    public const int CurrentVersion = 1;
    public const string FileName = "save.json";

    public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

    [Serializable]
    public class SaveFile
    {
        public int version;
        public PlayerData player;
    }

    //====================================================================================================
    public static string ToJson(PlayerData playerData)
    {
        var file = new SaveFile { version = CurrentVersion, player = playerData };
        return JsonUtility.ToJson(file, Debug.isDebugBuild);
    }
    //====================================================================================================
    /// <summary>
    /// Parses a save. Returns null when the text is empty or not a valid save.
    /// The result is repaired against the current ship list (see PlayerData.AfterLoad).
    /// </summary>
    public static PlayerData FromJson(string json, Player_SO[] players)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        SaveFile file;
        try
        {
            file = JsonUtility.FromJson<SaveFile>(json);
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(SaveSystem)}] Save file could not be parsed: {e.Message}");
            return null;
        }

        if (file == null || file.player == null)
        {
            Debug.LogError($"[{nameof(SaveSystem)}] Save file has no player data.");
            return null;
        }

        if (file.version > CurrentVersion)
        {
            Debug.LogWarning($"[{nameof(SaveSystem)}] Save version {file.version} is newer than this build ({CurrentVersion}). Loading what this build understands.");
        }

        Migrate(file);
        file.player.AfterLoad(players);
        return file.player;
    }
    //====================================================================================================
    /// <summary>Upgrades an older save to <see cref="CurrentVersion"/>. Add a case per version bump.</summary>
    private static void Migrate(SaveFile file)
    {
        // Example for the future:
        // if (file.version < 2) { /* fill new fields from old ones */ file.version = 2; }
        file.version = Mathf.Max(file.version, CurrentVersion);
    }
    //====================================================================================================
    /// <summary>Writes the save. Writes to a temp file first so a crash mid-write can't corrupt the old save.</summary>
    public static bool Save(PlayerData playerData, string path)
    {
        if (playerData == null) return false;

        string tempPath = path + ".tmp";
        try
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            File.WriteAllText(tempPath, ToJson(playerData));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tempPath, path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(SaveSystem)}] Could not write save to {path}: {e.Message}");
            return false;
        }
    }
    //====================================================================================================
    /// <summary>
    /// Loads the save at <paramref name="path"/>. Returns null when there is no save yet,
    /// or when it is corrupt (the bad file is kept next to it as ".corrupt" for debugging).
    /// </summary>
    public static PlayerData Load(string path, Player_SO[] players)
    {
        string tempPath = path + ".tmp";
        if (!File.Exists(path) && File.Exists(tempPath))
        {
            // The last save was interrupted between delete and move: the temp file is the newest save.
            path = tempPath;
        }

        if (!File.Exists(path)) return null;

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(SaveSystem)}] Could not read save at {path}: {e.Message}");
            return null;
        }

        PlayerData playerData = FromJson(json, players);
        if (playerData == null)
        {
            KeepCorruptFile(path);
        }
        return playerData;
    }
    //====================================================================================================
    public static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
    }
    //====================================================================================================
    private static void KeepCorruptFile(string path)
    {
        try
        {
            string corruptPath = path + ".corrupt";
            if (File.Exists(corruptPath)) File.Delete(corruptPath);
            File.Move(path, corruptPath);
            Debug.LogWarning($"[{nameof(SaveSystem)}] Corrupt save moved to {corruptPath}. Starting a new profile.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(SaveSystem)}] Could not move corrupt save: {e.Message}");
        }
    }
    //====================================================================================================
}
