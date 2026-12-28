using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Хранит отметки комплектации между сценами приложения.
public class ProgressManager : MonoBehaviour
{
    public static ProgressManager Instance { get; private set; }
    public const int RequiredCount = 4;
    readonly HashSet<string> packed = new HashSet<string>();
    const string SaveKey = "VRFirstAid.Progress";
    [Serializable] class SaveData { public List<string> packed = new List<string>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }
    public bool IsPacked(string id) => packed.Contains(id);
    public int Count => packed.Count;
    public bool IsComplete => Count >= RequiredCount;
    public void MarkPacked(string id)
    {
        if (string.IsNullOrEmpty(id) || !packed.Add(id)) return;
        Save();
    }
    public void ResetProgress() { packed.Clear(); Save(); }
    public void StartTraining() => SceneManager.LoadScene("PackAssembly");
    public void ReturnToMenu() => SceneManager.LoadScene("Hub");
    void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { packed = new List<string>(packed) }));
        PlayerPrefs.Save();
    }
    void Load()
    {
        packed.Clear();
        var json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return;
        try { var data = JsonUtility.FromJson<SaveData>(json); if (data?.packed != null) packed.UnionWith(data.packed); }
        catch (Exception e) { Debug.LogWarning("Не удалось прочитать сохранение аптечки: " + e.Message); }
    }
}