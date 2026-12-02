using UnityEngine;
using System.Collections.Generic;

public class LevelAudioManager : MonoBehaviour
{ public static LevelAudioManager instance;

    public AudioSource levelSoundEffectAudio;

    public AudioClip winSound;

    public AudioClip themeSound;



    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            PlaySound(themeSound, 1f);

        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PlaySound(AudioClip sound, float volume)
    {
        if (sound != null && levelSoundEffectAudio != null)
        {
            levelSoundEffectAudio.PlayOneShot(sound, volume);
        }
    }
    public void PlayWinSound(AudioClip sound, float volume)
    {
        PlaySound(sound, volume);
    }

    public void StopOtherAudio(AudioSource audioToKeep)
{
    AudioSource[] allAudioSources = FindObjectsOfType<AudioSource>();

    foreach (AudioSource audioSource in allAudioSources)
    {
        if (audioSource != audioToKeep)
        {
            audioSource.Stop();
            audioSource.mute = true;
        }
    }

    if (audioToKeep != null)
    {
        audioToKeep.Stop();
        audioToKeep.mute = false;
    }
}
}
