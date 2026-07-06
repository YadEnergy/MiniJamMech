using UnityEngine;
using UnityEngine.UI;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class AudioSettingsPopup : MonoBehaviour
    {
        [SerializeField]
        private GameObject popupRoot;

        [SerializeField]
        private Toggle musicToggle;

        [SerializeField]
        private Toggle soundsToggle;

        [SerializeField]
        private Button closeButton;

        public bool IsOpen => popupRoot != null && popupRoot.activeSelf;

        private void Awake()
        {
            BindControls();

            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        public void Open()
        {
            SyncToggleStates();

            if (popupRoot != null)
            {
                popupRoot.SetActive(true);
            }
        }

        public void Close()
        {
            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        private void BindControls()
        {
            if (musicToggle != null)
            {
                musicToggle.onValueChanged.RemoveListener(HandleMusicChanged);
                musicToggle.onValueChanged.AddListener(HandleMusicChanged);
            }

            if (soundsToggle != null)
            {
                soundsToggle.onValueChanged.RemoveListener(HandleSoundsChanged);
                soundsToggle.onValueChanged.AddListener(HandleSoundsChanged);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }
        }

        private void SyncToggleStates()
        {
            GameAudioManager audioManager = GameAudioManager.Instance;
            bool musicEnabled = audioManager != null
                ? audioManager.IsMusicEnabled
                : PlayerPrefs.GetInt(GameAudioManager.MusicEnabledKey, 1) != 0;
            bool soundsEnabled = audioManager != null
                ? audioManager.IsSoundsEnabled
                : PlayerPrefs.GetInt(GameAudioManager.SoundsEnabledKey, 1) != 0;

            if (musicToggle != null)
            {
                musicToggle.SetIsOnWithoutNotify(musicEnabled);
            }

            if (soundsToggle != null)
            {
                soundsToggle.SetIsOnWithoutNotify(soundsEnabled);
            }
        }

        private static void HandleMusicChanged(bool enabled)
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.SetMusicEnabled(enabled);
                return;
            }

            SaveFallbackSetting(GameAudioManager.MusicEnabledKey, enabled);
        }

        private static void HandleSoundsChanged(bool enabled)
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.SetSoundsEnabled(enabled);
                return;
            }

            SaveFallbackSetting(GameAudioManager.SoundsEnabledKey, enabled);
        }

        private static void SaveFallbackSetting(string key, bool enabled)
        {
            PlayerPrefs.SetInt(key, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (musicToggle != null)
            {
                musicToggle.onValueChanged.RemoveListener(HandleMusicChanged);
            }

            if (soundsToggle != null)
            {
                soundsToggle.onValueChanged.RemoveListener(HandleSoundsChanged);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }
        }
    }
}
