using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Привязывает кнопки world-space Canvas уже в runtime, чтобы callbacks сохранялись в сценах.
public class SceneUIController : MonoBehaviour
{
    void Start()
    {
        foreach (var button in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!button.gameObject.scene.IsValid()) continue;
            if (button.name == "НАЧАТЬ ТРЕНИРОВКУ") Bind(button, StartTraining);
            else if (button.name == "НАСТРОЙКИ") Bind(button, OpenSettings);
            else if (button.name == "ВОЙТИ В КАБИНЕТ") Bind(button, ReturnToMenu);
            else if (button.name == "СБРОСИТЬ ПРОГРЕСС") Bind(button, ResetProgress);
            else if (button.name == "ГОТОВО — В МЕНЮ") Bind(button, ReturnToMenu);
            else if (button.name == "РЕСТАРТ") Bind(button, RestartTraining);
            else if (button.name == "В ГЛАВНОЕ МЕНЮ") Bind(button, ReturnToMenu);
            else if (button.name == "ВЫЙТИ ИЗ ИГРЫ") Bind(button, QuitGame);
        }
    }

    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    void ClickSound()
    {
        var audioFeedback = FindAnyObjectByType<AudioFeedback>();
        if (audioFeedback != null) audioFeedback.PlayClick();
    }

    public void StartTraining()
    {
        ClickSound();
        if (ProgressManager.Instance != null) ProgressManager.Instance.StartTraining();
    }

    public void OpenSettings()
    {
        ClickSound();
        SceneManager.LoadScene("Settings");
    }

    public void ReturnToMenu()
    {
        ClickSound();
        if (ProgressManager.Instance != null) ProgressManager.Instance.ReturnToMenu();
        else SceneManager.LoadScene("Hub");
    }

    public void ResetProgress()
    {
        ClickSound();
        if (ProgressManager.Instance != null) ProgressManager.Instance.ResetProgress();
    }

    public void RestartTraining()
    {
        ClickSound();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        ClickSound();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
