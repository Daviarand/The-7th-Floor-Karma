using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Pengaturan pemain, disimpan antar-permainan.</summary>
    public static class GameSettings
    {
        const string VolumeKey = "Volume", MouseKey = "KepekaanMouse";

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = Volume;
            }
        }

        static float mouse = -1f;

        /// <summary>Pengali kepekaan mouse, 1 berarti bawaan.</summary>
        public static float Mouse
        {
            get => mouse > 0f ? mouse : mouse = PlayerPrefs.GetFloat(MouseKey, 1f);
            set
            {
                mouse = Mathf.Clamp(value, 0.2f, 3f);
                PlayerPrefs.SetFloat(MouseKey, mouse);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            mouse = -1f;
            AudioListener.volume = Volume;
        }
    }
}
