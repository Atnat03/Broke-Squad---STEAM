using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Application = UnityEngine.Device.Application;

namespace Gameplay.PlayerData
{
    [Serializable]
    public class ChannelData
    {
        public string id;
        public float volume = 1f;
        public bool muted = false;
    }

    [Serializable]
    public class SettingsData
    {
        public int version = 1;
        
        public float mouseSensitivity = 1f;
        public List<ChannelData> channels = new();
        
        public bool showFps = false;
        public int fpsLimit = 60;
        
    }
    public static class PlayerSettingsStoring
    {
        private static SettingsData _data;
        private static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");
        public static SettingsData Data => _data ??= Load();

        private static SettingsData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    return JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath)) ?? new SettingsData();
                }
            }
            catch (Exception e) { Debug.LogWarning($"Settings load failed: {e.Message}"); }
            return new SettingsData();
        }
        
        public static void Save() => File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        
        public static ChannelData GetChannel(string id)
        {
            ChannelData channel = Data.channels.Find(c => c.id == id);
            if (channel == null)
            {
                channel = new ChannelData { id = id };
                Data.channels.Add(channel);
            }
            return channel;
        }
    }
}