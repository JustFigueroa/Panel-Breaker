using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class EnemyAudio : MonoBehaviour
{
    public AudioSource audioSource;
    public float maxSoundDistance = 10f;

    public AudioClip hitSound1;
    public AudioClip hitSound2;
    public float hitVolume = 1f;

    public AudioClip deathSound1;
    public AudioClip deathSound2;
    public float deathVolume = 1f;

    public AudioClip knockbackSound1;
    public AudioClip knockbackSound2;
    public float knockbackVolume = 1f;

    public AudioClip attackSound1;
    public AudioClip attackSound2;
    public float attackVolume = 1f;

    public AudioClip chaseSound1;
    public AudioClip chaseSound2;
    public float chaseVolume = 1f;

    public AudioClip scatterSound1;
    public AudioClip scatterSound2;
    public float scatterVolume = 1f;

    public AudioClip patrolSound1;
    public AudioClip patrolSound2;
    public float patrolVolume = 1f;

    public float patrolSoundMinDelay = 3f;
    public float patrolSoundMaxDelay = 7f;

    public float chaseSoundMinDelay = 4f;
    public float chaseSoundMaxDelay = 8f;

    private Transform player;
    private float nextPatrolSoundTime;
    private float nextChaseSoundTime;


    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }


    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        SetNextPatrolSoundTime();
        SetNextChaseSoundTime();
    }


    private bool IsPlayerCloseEnough()
    {
        if (player == null)
        {
            return false;
        }

        float distanceFromPlayer = Vector2.Distance(transform.position, player.position);

        return distanceFromPlayer <= maxSoundDistance;
    }


    private AudioClip ChooseSound(AudioClip sound1, AudioClip sound2)
    {
        return Random.value < 0.5f ? sound1 : sound2;
    }


    private void PlaySound(AudioClip sound1, AudioClip sound2, float volume, bool interruptCurrent)
    {
        if (!IsPlayerCloseEnough())
        {
            return;
        }

        AudioClip selectedSound = ChooseSound(sound1, sound2);

        if (selectedSound != null && audioSource != null)
        {
            if (audioSource.isPlaying && !interruptCurrent)
            {
                return;
            }

            if (interruptCurrent)
            {
                audioSource.Stop();
            }

            audioSource.PlayOneShot(selectedSound, volume);
        }
    }


    private void SetNextPatrolSoundTime()
    {
        nextPatrolSoundTime = Time.time + Random.Range(patrolSoundMinDelay, patrolSoundMaxDelay);
    }


    private void SetNextChaseSoundTime()
    {
        nextChaseSoundTime = Time.time + Random.Range(chaseSoundMinDelay, chaseSoundMaxDelay);
    }


    public void PlayHitSound()
    {
        PlaySound(hitSound1, hitSound2, hitVolume, true);
    }


    public void PlayKnockbackSound()
    {
        PlaySound(knockbackSound1, knockbackSound2, knockbackVolume, false);
    }


    public void PlayAttackSound()
    {
        PlaySound(attackSound1, attackSound2, attackVolume, true);
    }


    public void PlayChaseSound()
    {
        PlaySound(chaseSound1, chaseSound2, chaseVolume, false);
    }


    public void PlayScatterSound()
    {
        PlaySound(scatterSound1, scatterSound2, scatterVolume, false);
    }


    public void PlayPatrolSound()
    {
        PlaySound(patrolSound1, patrolSound2, patrolVolume, false);
    }


    public void TryPlayPatrolSound()
    {
        if (Time.time >= nextPatrolSoundTime)
        {
            PlayPatrolSound();
            SetNextPatrolSoundTime();
        }
    }


    public void TryPlayChaseSound()
    {
        if (Time.time >= nextChaseSoundTime)
        {
            PlayChaseSound();
            SetNextChaseSoundTime();
        }
    }


    public void PlayDeathSound()
    {
        if (!IsPlayerCloseEnough())
        {
            return;
        }

        AudioClip selectedSound = ChooseSound(deathSound1, deathSound2);

        if (selectedSound != null)
        {
            if (audioSource != null)
            {
                audioSource.Stop();
            }

            AudioSource.PlayClipAtPoint(selectedSound, transform.position, deathVolume);
        }
    }
}