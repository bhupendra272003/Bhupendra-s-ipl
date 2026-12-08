using System;
using System.IO;
using UnityEngine;
using IPLLegends.Core;
namespace IPLLegends.Persistence
{
    /// <summary>M1 offline JSON profile persistence; career records migrate to SQLite in a later milestone.</summary>
    public sealed class LocalSaveService
    {
        private const string ProfileFileName = "profile.json";
        private const string BackupFileName = "profile.json.bak";
        private readonly string directory;
        public LocalSaveService(string rootDirectory = null) { directory = string.IsNullOrWhiteSpace(rootDirectory) ? Path.Combine(UnityEngine.Application.persistentDataPath, "IPL_LEGENDS") : rootDirectory; }
        public string ProfilePath => Path.Combine(directory, ProfileFileName);
        private string BackupPath => Path.Combine(directory, BackupFileName);
        public void SaveProfile(LocalProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            Directory.CreateDirectory(directory);
            profile.saveSchemaVersion = GameConfig.SaveSchemaVersion;
            profile.lastSavedUtcTicks = DateTime.UtcNow.Ticks;
            var tempPath = ProfilePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(profile, true));
            if (File.Exists(ProfilePath)) { if (File.Exists(BackupPath)) File.Delete(BackupPath); File.Copy(ProfilePath, BackupPath); }
            if (File.Exists(ProfilePath)) File.Delete(ProfilePath);
            File.Move(tempPath, ProfilePath);
        }
        public LocalProfile LoadProfile()
        {
            if (!File.Exists(ProfilePath) && File.Exists(BackupPath)) File.Copy(BackupPath, ProfilePath);
            if (!File.Exists(ProfilePath)) return null;
            try { return Validate(JsonUtility.FromJson<LocalProfile>(File.ReadAllText(ProfilePath))); }
            catch (InvalidOperationException) { throw; }
            catch { if (!File.Exists(BackupPath)) throw; return Validate(JsonUtility.FromJson<LocalProfile>(File.ReadAllText(BackupPath))); }
        }
        private static LocalProfile Validate(LocalProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.profileId)) throw new InvalidDataException("Profile file is empty or invalid.");
            if (profile.saveSchemaVersion > GameConfig.SaveSchemaVersion) throw new InvalidOperationException("Save was created by a newer game version.");
            return profile;
        }
    }
}
