using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.Audio;

public class SoundManager : MonoBehaviour
{
    private static SoundManager _instance;
    public static SoundManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SoundManager>();
                if (_instance == null)
                {
                    GameObject go = new("SoundManager");
                    _instance = go.AddComponent<SoundManager>();
                }
            }
            return _instance;
        }
    }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    private Dictionary<string, AudioClip> audioClips = new();

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void InitializeAudioSources()
    {
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }
    }

    /// <summary>
    /// Loads an AudioClip from Resources. Caches it for future use.
    /// Path relative to Resources folder.
    /// </summary>
    private AudioClip LoadClip(string path)
    {
        if (audioClips.TryGetValue(path, out AudioClip clip))
        {
            return clip;
        }

        clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogWarning($"[SoundManager] AudioClip not found at path: {path}");
            return null;
        }

        audioClips.Add(path, clip);
        return clip;
    }

    public void PlayBGM(string bgmName, float volume = 1.0f)
    {
        // Assuming BGM is stored in Resources/Sounds/BGM/
        string path = $"Sounds/BGM/{bgmName}";
        AudioClip clip = LoadClip(path);

        if (clip != null)
        {
            if (bgmSource.clip == clip && bgmSource.isPlaying) return; // Don't restart if same BGM

            bgmSource.clip = clip;
            bgmSource.volume = volume;
            bgmSource.Play();
        }
    }

    public void StopBGM()
    {
        bgmSource.Stop();
    }

    public void PlaySFX(string sfxName, float volume = 1.0f)
    {
        // Assuming SFX is stored in Resources/Sounds/SFX/
        string path = $"Sounds/SFX/{sfxName}";
        AudioClip clip = LoadClip(path);

        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }

    public void SetVolumeSFX(float volume)
    {
        sfxSource.volume = volume;
    }

    public void SetVolumeBGM(float volume)
    {
        bgmSource.volume = volume;
    }
}
