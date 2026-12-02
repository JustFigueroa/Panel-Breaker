using UnityEngine;

public class PlayerAudioManager : MonoBehaviour
{
    public static PlayerAudioManager instance;

    public AudioSource playerSoundEffectAudio;

    public AudioClip runSound1;
    public AudioClip runSound2;
    public float runVolume = 1f;

    public AudioClip jumpGruntSound1;
    public AudioClip jumpGruntSound2;
    public float jumpGruntVolume = 1f;

    public AudioClip jumpSound1;
    public AudioClip jumpSound2;
    public float jumpVolume = 1f;

    public AudioClip dashGruntSound1;
    public AudioClip dashGruntSound2;
    public float dashGruntVolume = 1f;

    public AudioClip dashSound1;
    public AudioClip dashSound2;
    public float dashVolume = 1f;

    public AudioClip hurtSound1;
    public AudioClip hurtSound2;
    public float hurtVolume = 1f;

    public AudioClip deathSound;
    public float deathVolume = 1f;

    public AudioClip loseSound;
    public float loseVolume = 1f;

    public AudioClip enemyHurtSound1;
    public AudioClip enemyHurtSound2;
    public float enemyHurtVolume = 1f;

    public AudioClip enemyDeathSound1;
    public AudioClip enemyDeathSound2;
    public float enemyDeathVolume = 1f;

    public AudioClip powSound1;
    public AudioClip powSound2;
    public float powVolume = 1f;


    private void Awake()
    {
        if (instance == null)
        {
            instance = this;

            if (playerSoundEffectAudio == null)
            {
                playerSoundEffectAudio = GetComponent<AudioSource>();
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }


    private AudioClip ChooseSound(AudioClip sound1, AudioClip sound2)
    {
        return Random.value < 0.5f ? sound1 : sound2;
    }


    public void PlaySound(AudioClip sound1, AudioClip sound2, float volume)
    {
        AudioClip selectedSound = ChooseSound(sound1, sound2);

        if (selectedSound != null && playerSoundEffectAudio != null)
        {
            playerSoundEffectAudio.PlayOneShot(selectedSound, volume);
        }
    }


    public void PlaySingleSound(AudioClip sound, float volume)
    {
        if (sound != null && playerSoundEffectAudio != null)
        {
            playerSoundEffectAudio.PlayOneShot(sound, volume);
        }
    }


    public void PlayRunSound()
    {
        PlaySound(runSound1, runSound2, runVolume);
    }


    public void PlayJumpGruntSound()
    {
        PlaySound(jumpGruntSound1, jumpGruntSound2, jumpGruntVolume);
    }


    public void PlayJumpSound()
    {
        PlaySound(jumpSound1, jumpSound2, jumpVolume);
    }


    public void PlayDashGruntSound()
    {
        PlaySound(dashGruntSound1, dashGruntSound2, dashGruntVolume);
    }


    public void PlayDashSound()
    {
        PlaySound(dashSound1, dashSound2, dashVolume);
    }


    public void PlayHurtSound()
    {
        PlaySound(hurtSound1, hurtSound2, hurtVolume);
    }


    public void PlayDeathSound()
    {
        PlaySingleSound(deathSound, deathVolume);
    }


    public void PlayLoseSound()
    {
        PlaySingleSound(loseSound, loseVolume);
    }


    public void PlayEnemyHurtSound()
    {
        PlaySound(enemyHurtSound1, enemyHurtSound2, enemyHurtVolume);
    }


    public void PlayEnemyDeathSound()
    {
        PlaySound(enemyDeathSound1, enemyDeathSound2, enemyDeathVolume);
    }


    public void PlayPowSound()
    {
        PlaySound(powSound1, powSound2, powVolume);
    }
}