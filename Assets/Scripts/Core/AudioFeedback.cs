using UnityEngine;

// Two audio sources: a quiet original ambient pad and spatial interaction feedback.
public class AudioFeedback : MonoBehaviour
{
    AudioSource music, spatial;
    public bool playAmbient = true;

    void Awake()
    {
        if (playAmbient)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.spatialBlend = 0f; music.volume = 0.12f;
            music.clip = MakeAmbient(); music.Play();
        }
        spatial = gameObject.AddComponent<AudioSource>();
        spatial.spatialBlend = 1f; spatial.minDistance = 1f; spatial.maxDistance = 8f;
        spatial.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    AudioClip MakeAmbient()
    {
        const int rate = 22050, seconds = 8;
        var data = new float[rate * seconds];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float fade = Mathf.Min(1f, Mathf.Min(t / 0.3f, (seconds - t) / 0.3f));
            float swell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.11f * t);
            data[i] = fade * swell * (0.25f * Mathf.Sin(2f * Mathf.PI * 110f * t) + 0.12f * Mathf.Sin(2f * Mathf.PI * 164.81f * t));
        }
        var clip = AudioClip.Create("Clinic ambient pad", data.Length, 1, rate, false);
        clip.SetData(data, 0); return clip;
    }

    public void PlaySuccess()
    {
        if (spatial == null) return;
        spatial.transform.position = transform.position;
        spatial.PlayOneShot(Tone(620f, 0.22f, "Soft success tone"), 0.55f);
    }

    public void PlayClick()
    {
        if (spatial == null) return;
        spatial.PlayOneShot(Tone(440f, 0.07f, "UI click"), 0.25f);
    }

    static AudioClip Tone(float hz, float duration, string name)
    {
        int rate = 22050, count = Mathf.RoundToInt(rate * duration);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            data[i] = 0.18f * Mathf.Sin(2f * Mathf.PI * hz * t) * (1f - (float)i / count);
        }
        var c = AudioClip.Create(name, count, 1, rate, false); c.SetData(data, 0); return c;
    }
}
