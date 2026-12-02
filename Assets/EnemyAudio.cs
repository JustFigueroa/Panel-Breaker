using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class EnemyAudio : MonoBehaviour
{
    public AudioSource audioSource;

    public AudioClip hitSound1;
    public AudioClip hitSound2;

    public AudioClip deathSound1;
    public AudioClip deathSound2;

    public AudioClip knockbackSound1;
    public AudioClip knockbackSound2;

    public AudioClip attackSound1;
    public AudioClip attackSound2;

    public AudioClip chaseSound1;
    public AudioClip chaseSound2;

    public AudioClip scatterSound1;
    public AudioClip scatterSound2;

    public AudioClip patrolSound1;
    public AudioClip patrolSound2;

    public float patrolSoundMinDelay = 3f;
    public float patrolSoundMaxDelay = 7f;

    public float chaseSoundMinDelay = 4f;
    public float chaseSoundMaxDelay = 8f;

    private float nextPatrolSoundTime;
    private float nextChaseSoundTime;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        SetNextPatrolSoundTime();
        SetNextChaseSoundTime();
    }

    private AudioClip ChooseSound(AudioClip sound1, AudioClip sound2)
    {
        return Random.value < 0.5f ? sound1 : sound2;
    }

    private void PlaySound(AudioClip sound1, AudioClip sound2)
    {
        AudioClip selectedSound = ChooseSound(sound1, sound2);

        if (selectedSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(selectedSound);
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
        PlaySound(hitSound1, hitSound2);
    }

    public void PlayKnockbackSound()
    {
        PlaySound(knockbackSound1, knockbackSound2);
    }

    public void PlayAttackSound()
    {
        PlaySound(attackSound1, attackSound2);
    }

    public void PlayChaseSound()
    {
        PlaySound(chaseSound1, chaseSound2);
    }

    public void PlayScatterSound()
    {
        PlaySound(scatterSound1, scatterSound2);
    }

    public void PlayPatrolSound()
    {
        PlaySound(patrolSound1, patrolSound2);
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
        AudioClip selectedSound = ChooseSound(deathSound1, deathSound2);

        if (selectedSound != null)
        {
            AudioSource.PlayClipAtPoint(selectedSound, transform.position);
        }
    }
}