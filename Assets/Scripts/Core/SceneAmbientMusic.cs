using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneAmbientMusic : MonoBehaviour
{
    const string EnabledKey = "VRFirstAid.MusicEnabled";
    const string VolumeKey = "VRFirstAid.MusicVolume";
    const string MasterVolumeKey = "VRFirstAid.Volume";
    const string ResolutionKey = "VRFirstAid.Resolution";
    static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720), new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };
    static SceneAmbientMusic instance;
    AudioSource source;
    AudioClip activeClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        int resolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, 2), 0, Resolutions.Length - 1);
        var resolution = Resolutions[resolutionIndex];
        Screen.SetResolution(resolution.x, resolution.y, FullScreenMode.ExclusiveFullScreen);
        AudioListener.volume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        if (instance != null) return;
        var go = new GameObject("SceneAmbientMusic");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneAmbientMusic>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = PlayerPrefs.GetFloat(VolumeKey, 0.35f);
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (SceneManager.GetActiveScene().IsValid()) LoadSceneTrack(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => LoadSceneTrack(scene.name);

    void LoadSceneTrack(string sceneName)
    {
        if (source == null) return;
        if (activeClip != null) source.Stop();

        string trackName = sceneName switch
        {
            "Hub" => "Morning-Routine-Lofi-Study-Music(chosic.com)",
            "PackAssembly" => "Colorful-Flowers(chosic.com)",
            "Settings" => "Transcendence-chosic.com_",
            _ => null
        };
        activeClip = string.IsNullOrEmpty(trackName) ? null : Resources.Load<AudioClip>("Music/" + trackName);
        source.clip = activeClip;
        ApplyEnabled();
    }

    void ApplyEnabled()
    {
        bool enabled = PlayerPrefs.GetInt(EnabledKey, 1) != 0;
        source.mute = !enabled || activeClip == null;
        if (!source.mute && source.clip != null && !source.isPlaying) source.Play();
        if (source.mute && source.isPlaying) source.Stop();
    }

    public static void SetMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (instance != null) instance.ApplyEnabled();
    }

    public static void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (instance != null && instance.source != null) instance.source.volume = volume;
    }
}
