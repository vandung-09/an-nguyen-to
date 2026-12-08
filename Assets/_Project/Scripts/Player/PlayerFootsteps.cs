using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(PlayerController))]
public class PlayerFootsteps : MonoBehaviour
{
    public AudioClip footstepSound;

    PlayerController player;
    Rigidbody2D body;
    AudioSource source;

    void Start()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.clip = footstepSound;
        source.outputAudioMixerGroup = Resources.Load<AudioMixer>("GameMixer").FindMatchingGroups("SFX")[0];
    }

    void LateUpdate()
    {
        bool running = Time.timeScale > 0f && player.Grounded && !player.IsRolling && !player.Locked
            && !player.InWater && !player.Sinking && !player.Stunned
            && GameInput.Horizontal != 0f && Mathf.Abs(body.linearVelocity.x) > 0.5f;
        if (running)
        {
            source.volume = 0.35f * Settings.SfxVolume * (AudioManager.Instance != null ? AudioManager.Instance.effectVolume : 1f);
            if (!source.isPlaying) source.Play();
        }
        else if (source.isPlaying) source.Stop();
    }

    void OnDisable() { if (source != null) source.Stop(); }
}
