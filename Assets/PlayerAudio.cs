using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerAudio : MonoBehaviour
{
    public AudioSource audioSource;

    public AudioClip hitSound1;
    public AudioClip hitSound2;

    public AudioClip deathSound1;
    public AudioClip deathSound2;

    public AudioClip attackSound1;
    public AudioClip attackSound2;

    public AudioClip jumpSound1;
    public AudioClip jumpSound2;

    public AudioClip dashSound1;
    public AudioClip dashSound2;

    public AudioClip landSound1;
    public AudioClip landSound2;

    public AudioClip footstepSound1;
    public AudioClip footstepSound2;

    public float footstepMinDelay = 0.25f;
    public float footstepMaxDelay = 0.4f;

    private float nextFootstepSoundTime;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        SetNextFootstepSoundTime();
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

    private void SetNextFootstepSoundTime()
    {
        nextFootstepSoundTime = Time.time + Random.Range(footstepMinDelay, footstepMaxDelay);
    }

    public void PlayHitSound()
    {
        PlaySound(hitSound1, hitSound2);
    }

    public void PlayAttackSound()
    {
        PlaySound(attackSound1, attackSound2);
    }

    public void PlayJumpSound()
    {
        PlaySound(jumpSound1, jumpSound2);
    }

    public void PlayDashSound()
    {
        PlaySound(dashSound1, dashSound2);
    }

    public void PlayLandSound()
    {
        PlaySound(landSound1, landSound2);
    }

    public void PlayFootstepSound()
    {
        PlaySound(footstepSound1, footstepSound2);
    }

    public void TryPlayFootstepSound()
    {
        if (Time.time >= nextFootstepSoundTime)
        {
            PlayFootstepSound();
            SetNextFootstepSoundTime();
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