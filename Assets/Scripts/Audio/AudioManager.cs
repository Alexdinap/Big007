using System;
using UnityEngine;

public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Optional replacements")]
    public AudioClip shootClip;
    public AudioClip emptyClip;
    public AudioClip reloadClip;
    public AudioClip shieldClip;
    public AudioClip shieldBlockClip;
    public AudioClip hitClip;
    public AudioClip turnClip;
    public AudioClip timerTickClip;
    public AudioClip tapClip;
    public AudioClip victoryClip;
    public AudioClip defeatClip;

    [SerializeField] private float masterVolume = 0.8f;
    private AudioSource source;

    public bool Muted
    {
        get => PlayerPrefs.GetInt("AudioMuted", 0) == 1;
        set
        {
            PlayerPrefs.SetInt("AudioMuted", value ? 1 : 0);
            PlayerPrefs.Save();
            if (source)
                source.mute = value;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.mute = Muted;
        EnsureProceduralClips();
    }

    private void EnsureProceduralClips()
    {
        shootClip ??= CreateNoiseClip("shoot", 0.16f, 2200f, 0.85f);
        emptyClip ??= CreateToneClip("empty", 0.09f, 1400f, 0.35f);
        reloadClip ??= CreateDoubleClack("reload");
        shieldClip ??= CreateToneClip("shield", 0.25f, 420f, 0.45f);
        shieldBlockClip ??= CreateToneClip("shield-block", 0.14f, 780f, 0.65f);
        hitClip ??= CreateNoiseClip("hit", 0.28f, 180f, 0.9f);
        turnClip ??= CreateToneClip("turn", 0.16f, 260f, 0.25f);
        timerTickClip ??= CreateToneClip("tick", 0.05f, 880f, 0.18f);
        tapClip ??= CreateToneClip("tap", 0.035f, 520f, 0.16f);
        victoryClip ??= CreateToneClip("victory", 0.5f, 660f, 0.5f);
        defeatClip ??= CreateToneClip("defeat", 0.5f, 130f, 0.5f);
    }

    public void PlayShoot() => Play(shootClip);
    public void PlayEmpty() => Play(emptyClip);
    public void PlayReload() => Play(reloadClip);
    public void PlayShield() => Play(shieldClip);
    public void PlayShieldBlock() => Play(shieldBlockClip);
    public void PlayHit() => Play(hitClip);
    public void PlayTurn() => Play(turnClip);
    public void PlayTimerTick() => Play(timerTickClip);
    public void PlayTap() => Play(tapClip);
    public void PlayVictory() => Play(victoryClip);
    public void PlayDefeat() => Play(defeatClip);

    public void ToggleMute()
    {
        Muted = !Muted;
    }

    public void Vibrate()
    {
        if (PlayerPrefs.GetInt("VibrationEnabled", 1) == 0)
            return;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    private void Play(AudioClip clip)
    {
        if (!source || Muted || !clip)
            return;

        source.PlayOneShot(clip, masterVolume);
    }

    private static AudioClip CreateNoiseClip(string name, float duration, float cutoff, float amplitude)
    {
        int samples = Mathf.CeilToInt(AudioSettings.outputSampleRate * duration);
        float[] data = new float[samples];
        float previous = 0f;
        float smoothing = Mathf.Clamp01(cutoff / AudioSettings.outputSampleRate);

        for (int i = 0; i < samples; i++)
        {
            float noise = UnityEngine.Random.Range(-1f, 1f);
            previous = Mathf.Lerp(previous, noise, smoothing);
            float envelope = Mathf.Pow(1f - (float)i / samples, 2f);
            data[i] = previous * envelope * amplitude;
        }

        return CreateClip(name, data);
    }

    private static AudioClip CreateToneClip(string name, float duration, float frequency, float amplitude)
    {
        int samples = Mathf.CeilToInt(AudioSettings.outputSampleRate * duration);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / AudioSettings.outputSampleRate;
            float envelope = Mathf.Pow(1f - t / duration, 2f);
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * amplitude;
        }

        return CreateClip(name, data);
    }

    private static AudioClip CreateDoubleClack(string name)
    {
        int samples = Mathf.CeilToInt(AudioSettings.outputSampleRate * 0.24f);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / AudioSettings.outputSampleRate;
            float pulse = (t < 0.08f ? 1f : 0f) + (t > 0.13f && t < 0.21f ? 1f : 0f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 950f * t) * pulse) *
                      Mathf.Max(0f, 1f - t / 0.24f) * 0.45f;
        }

        return CreateClip(name, data);
    }

    private static AudioClip CreateClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, AudioSettings.outputSampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
