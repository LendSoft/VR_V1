using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SettingsMenuController : MonoBehaviour
{
    const string ResolutionKey = "VRFirstAid.Resolution";
    const string VolumeKey = "VRFirstAid.Volume";
    const string MusicVolumeKey = "VRFirstAid.MusicVolume";
    const string MusicEnabledKey = "VRFirstAid.MusicEnabled";
    public Button resolutionButton;
    public TextMeshProUGUI resolutionLabel;
    public Slider volumeSlider;
    public Slider musicVolumeSlider;
    public Toggle musicToggle;

    static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720), new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };
    int selectedResolution;

    void Start()
    {
        selectedResolution = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, 2), 0, Resolutions.Length - 1);
        UpdateResolutionLabel();
        if (resolutionButton != null) BindButton(resolutionButton, CycleResolution);
        foreach (var button in GetComponentsInChildren<Button>(true))
        {
            if (button.name == "СОХРАНИТЬ НАСТРОЙКИ") BindButton(button, SaveSettings);
            else if (button.name == "В ГЛАВНОЕ МЕНЮ") BindButton(button, ReturnToMenu);
        }

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume);
            volumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);
        }
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.minValue = 0f;
            musicVolumeSlider.maxValue = 1f;
            musicVolumeSlider.value = PlayerPrefs.GetFloat(MusicVolumeKey, 0.35f);
            musicVolumeSlider.onValueChanged.AddListener(SceneAmbientMusic.SetMusicVolume);
            SceneAmbientMusic.SetMusicVolume(musicVolumeSlider.value);
        }
        if (musicToggle != null)
        {
            musicToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(MusicEnabledKey, 1) != 0);
            musicToggle.onValueChanged.AddListener(SceneAmbientMusic.SetMusicEnabled);
            SceneAmbientMusic.SetMusicEnabled(musicToggle.isOn);
        }
    }

    void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick.AddListener(() =>
        {
            var feedback = FindAnyObjectByType<AudioFeedback>();
            if (feedback != null) feedback.PlayClick();
            action();
        });
    }

    void UpdateResolutionLabel()
    {
        var r = Resolutions[selectedResolution];
        if (resolutionLabel != null) resolutionLabel.text = r.x + " x " + r.y;
    }

    public void CycleResolution()
    {
        selectedResolution = (selectedResolution + 1) % Resolutions.Length;
        UpdateResolutionLabel();
    }

    public void SaveSettings()
    {
        float volume = volumeSlider != null ? volumeSlider.value : AudioListener.volume;
        float musicVolume = musicVolumeSlider != null ? musicVolumeSlider.value : PlayerPrefs.GetFloat(MusicVolumeKey, 0.35f);
        var resolution = Resolutions[selectedResolution];
        Screen.SetResolution(resolution.x, resolution.y, FullScreenMode.ExclusiveFullScreen);
        AudioListener.volume = volume;
        SceneAmbientMusic.SetMusicVolume(musicVolume);
        PlayerPrefs.SetInt(ResolutionKey, selectedResolution);
        PlayerPrefs.SetFloat(VolumeKey, volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        if (musicToggle != null) PlayerPrefs.SetInt(MusicEnabledKey, musicToggle.isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void ReturnToMenu() => SceneManager.LoadScene("Hub");
}
