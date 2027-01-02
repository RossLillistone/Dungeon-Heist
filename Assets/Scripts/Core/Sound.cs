using System.Collections.Generic;
using UnityEngine;

// Plays sounds by name from Assets/Resources/Sounds, so any script can write
// Sound.Play("Key") without needing an Audio Source of its own.
public static class Sound
{
    private const string VolumeKey = "Volume";

    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static AudioSource effects;
    private static AudioSource music;

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, value);
            AudioListener.volume = value;
        }
    }

    // pitchVariation makes repeated sounds, like footsteps, less robotic.
    public static void Play(string name, float volume = 1f, float pitchVariation = 0f)
    {
        CreateSources();
        effects.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        effects.PlayOneShot(Load(name), volume);
    }

    public static void PlayMusic(string name, float volume)
    {
        CreateSources();
        AudioClip clip = Load(name);
        if (music.clip == clip && music.isPlaying) return; // carry on between levels

        music.clip = clip;
        music.volume = volume;
        music.Play();
    }

    private static AudioClip Load(string name)
    {
        if (!clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            clips[name] = clip;
        }
        return clip;
    }

    // Made the first time something plays, and kept when the scene changes.
    private static void CreateSources()
    {
        if (effects != null) return;

        GameObject holder = new GameObject("Sound");
        Object.DontDestroyOnLoad(holder);
        effects = holder.AddComponent<AudioSource>();
        music = holder.AddComponent<AudioSource>();
        music.loop = true;
        AudioListener.volume = Volume;
    }
}
