using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Panel volume dan kepekaan mouse, dipakai di menu utama dan menu jeda.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        public Slider volume, mouse;
        public TMP_Text volumeText, mouseText;

        void OnEnable()
        {
            volume.SetValueWithoutNotify(GameSettings.Volume);
            mouse.SetValueWithoutNotify(GameSettings.Mouse);
            volume.onValueChanged.AddListener(SetVolume);
            mouse.onValueChanged.AddListener(SetMouse);
            Show();
        }

        void OnDisable()
        {
            volume.onValueChanged.RemoveListener(SetVolume);
            mouse.onValueChanged.RemoveListener(SetMouse);
            PlayerPrefs.Save();
        }

        void SetVolume(float v) { GameSettings.Volume = v; Show(); }
        void SetMouse(float v) { GameSettings.Mouse = v; Show(); }

        void Show()
        {
            volumeText.text = $"{Mathf.RoundToInt(GameSettings.Volume * 100f)}%";
            mouseText.text = $"{GameSettings.Mouse:0.0}x";
        }
    }
}
