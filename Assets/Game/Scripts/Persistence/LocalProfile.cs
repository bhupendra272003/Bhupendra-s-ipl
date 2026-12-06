using System;
namespace IPLLegends.Persistence
{
    [Serializable]
    public sealed class LocalProfile
    {
        public string profileId;
        public string displayName;
        public int saveSchemaVersion;
        public long createdUtcTicks;
        public long lastSavedUtcTicks;
        public string selectedCareerId;
        public static LocalProfile Create(string displayName)
        {
            var now = DateTime.UtcNow.Ticks;
            return new LocalProfile { profileId = Guid.NewGuid().ToString("N"), displayName = string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName.Trim(), saveSchemaVersion = Core.GameConfig.SaveSchemaVersion, createdUtcTicks = now, lastSavedUtcTicks = now, selectedCareerId = string.Empty };
        }
    }
}
