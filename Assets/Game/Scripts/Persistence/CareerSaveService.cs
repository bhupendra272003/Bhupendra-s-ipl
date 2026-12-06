using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using IPLLegends.Core;
using IPLLegends.Franchise;

namespace IPLLegends.Persistence
{
    /// <summary>Local-only career slot storage. Each career has an independent JSON file and backup.</summary>
    public sealed class CareerSaveService
    {
        private const int CurrentSchemaVersion = 1;
        private readonly string directory;

        public CareerSaveService(string rootDirectory = null)
        {
            directory = string.IsNullOrWhiteSpace(rootDirectory)
                ? Path.Combine(Application.persistentDataPath, "IPL_LEGENDS", "Careers")
                : rootDirectory;
        }

        public CareerSave CreateCareer(string careerName, GameMode gameMode, string seasonId, FranchiseRecord franchise)
        {
            if (string.IsNullOrWhiteSpace(careerName)) throw new ArgumentException("Career name is required.", nameof(careerName));
            if (franchise == null) throw new ArgumentNullException(nameof(franchise));
            FranchiseService.ValidateBranding(franchise.branding);
            if (franchise.finance == null || franchise.finance.startingBudget <= 0)
                throw new ArgumentException("A valid franchise budget is required.", nameof(franchise));
            var career = CareerSave.Create(careerName, gameMode, seasonId, franchise);
            SaveCareer(career);
            return career;
        }

        public void SaveCareer(CareerSave career)
        {
            Validate(career);
            Directory.CreateDirectory(directory);
            career.schemaVersion = CurrentSchemaVersion;
            career.modifiedUtcTicks = DateTime.UtcNow.Ticks;
            var path = GetPath(career.careerId);
            var temp = path + ".tmp";
            var backup = path + ".bak";
            File.WriteAllText(temp, JsonUtility.ToJson(career, true));
            if (File.Exists(path))
            {
                if (File.Exists(backup)) File.Delete(backup);
                File.Copy(path, backup);
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        public CareerSave LoadCareer(string careerId)
        {
            var path = GetPath(careerId);
            var backup = path + ".bak";
            if (!File.Exists(path) && File.Exists(backup)) File.Copy(backup, path);
            if (!File.Exists(path)) return null;
            try
            {
                return Validate(JsonUtility.FromJson<CareerSave>(File.ReadAllText(path)));
            }
            catch (InvalidOperationException)
            {
                // A newer save must never be silently replaced by an older backup.
                throw;
            }
            catch
            {
                if (!File.Exists(backup)) throw;
                return Validate(JsonUtility.FromJson<CareerSave>(File.ReadAllText(backup)));
            }
        }

        public List<CareerSave> ListCareers()
        {
            var result = new List<CareerSave>();
            if (!Directory.Exists(directory)) return result;
            foreach (var path in Directory.GetFiles(directory, "career_*.json"))
            {
                try
                {
                    var save = Validate(JsonUtility.FromJson<CareerSave>(File.ReadAllText(path)));
                    if (save != null) result.Add(save);
                }
                catch (InvalidOperationException) { throw; }
                catch { /* Ignore corrupt catalog entries; the slot can still be restored from its .bak. */ }
            }
            result.Sort((a, b) => b.modifiedUtcTicks.CompareTo(a.modifiedUtcTicks));
            return result;
        }

        public bool DeleteCareer(string careerId)
        {
            var path = GetPath(careerId);
            var existed = File.Exists(path) || File.Exists(path + ".bak");
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            return existed;
        }

        private string GetPath(string careerId)
        {
            if (string.IsNullOrWhiteSpace(careerId) || careerId.Length != 32)
                throw new ArgumentException("Career ID must be a 32-character GUID.", nameof(careerId));
            for (var i = 0; i < careerId.Length; i++)
                if (!Uri.IsHexDigit(careerId[i])) throw new ArgumentException("Career ID contains invalid characters.", nameof(careerId));
            return Path.Combine(directory, "career_" + careerId + ".json");
        }

        private static CareerSave Validate(CareerSave career)
        {
            if (career == null || string.IsNullOrWhiteSpace(career.careerId) ||
                string.IsNullOrWhiteSpace(career.careerName) || career.franchise == null)
                throw new InvalidDataException("Career save is incomplete or corrupt.");
            if (career.schemaVersion > CurrentSchemaVersion)
                throw new InvalidOperationException("Career save was created by a newer game version.");
            if (career.schemaVersion < 1)
                throw new InvalidDataException("Career save schema version is invalid.");
            FranchiseService.ValidateBranding(career.franchise.branding);
            return career;
        }
    }
}
