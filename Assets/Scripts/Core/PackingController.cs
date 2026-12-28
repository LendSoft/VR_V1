using UnityEngine;
using TMPro;

// Обновляет чек-лист и открывает условный финал после четырёх правильных предметов.
public class PackingController : MonoBehaviour
{
    public TMP_Text checklist;
    public GameObject finishButton;
    static readonly string[] ids = { "bandage", "gauze", "gloves", "thermometer" };
    static readonly string[] labels = { "Бинт", "Стерильная марля", "Перчатки", "Термометр" };
    void Start() { Refresh(); }
    public void ItemPacked(string id)
    {
        if (ProgressManager.Instance != null) ProgressManager.Instance.MarkPacked(id);
        var audioFeedback = FindAnyObjectByType<AudioFeedback>();
        if (audioFeedback != null) audioFeedback.PlaySuccess();
        Refresh();
    }
    public void Refresh()
    {
        int count = 0;
        var lines = "ЧЕК-ЛИСТ АПТЕЧКИ\n";
        for (int i = 0; i < ids.Length; i++)
        {
            bool done = ProgressManager.Instance != null && ProgressManager.Instance.IsPacked(ids[i]);
            if (done) count++;
            lines += (done ? "✓ " : "○ ") + labels[i] + "\n";
        }
        lines += "\nГотово: " + count + "/4";
        if (checklist != null) checklist.text = lines;
        if (finishButton != null) finishButton.SetActive(count == ids.Length);
    }
}