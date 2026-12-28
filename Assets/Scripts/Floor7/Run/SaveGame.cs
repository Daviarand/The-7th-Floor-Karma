using System;
using System.Linq;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Satu simpanan otomatis, ditulis di awal tiap percobaan. Mode developer tidak pernah menyentuhnya,
    /// jadi menguji game tidak menghapus permainan yang sedang berjalan.
    /// </summary>
    public static class SaveGame
    {
        const string Key = "Floor7Simpanan";

        [Serializable]
        public class Data
        {
            public int seed, loop, attempt, difficulty, deaths;
            public bool repeating;
            public float elapsed;
            public int[] notes, rooms, explored;
        }

        /// <summary>true selama mengukur FPS, supaya simpanan pemain di komputer itu tidak tertimpa.</summary>
        public static bool Locked { get; set; }

        public static bool Exists => PlayerPrefs.HasKey(Key);

        public static void Write()
        {
            if (Locked || DevMode.Active || !RunSession.Started) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(RunSession.Export()));
            PlayerPrefs.Save();
        }

        /// <returns>false jika tidak ada simpanan yang bisa dibaca.</returns>
        public static bool Load()
        {
            if (!Exists) return false;
            try
            {
                var data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key));
                if (data == null || data.seed == 0 || !Enum.IsDefined(typeof(Difficulty), data.difficulty)) return false;
                RunSession.Import(data);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static void Delete()
        {
            if (Locked || DevMode.Active) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Waktu tercepat menamatkan cerita di komputer ini, untuk tiap kesulitan.</summary>
    public static class Records
    {
        static string Key(Difficulty d) => "Floor7Rekor" + d;

        /// <summary>null jika belum pernah ada yang menamatkannya.</summary>
        public static float? Best(Difficulty d) => PlayerPrefs.HasKey(Key(d)) ? PlayerPrefs.GetFloat(Key(d)) : (float?)null;

        /// <returns>true jika waktu ini menjadi rekor baru.</returns>
        public static bool Submit(Difficulty d, float seconds)
        {
            if (DevMode.Active || seconds <= 0f || Best(d) <= seconds) return false;
            PlayerPrefs.SetFloat(Key(d), seconds);
            PlayerPrefs.Save();
            return true;
        }

        public static string Format(float seconds)
        {
            var t = TimeSpan.FromSeconds(Mathf.Floor(seconds));
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
        }
    }
}
