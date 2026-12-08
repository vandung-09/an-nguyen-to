using UnityEngine;

[DefaultExecutionOrder(-100)]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioSource musicSource;
    public AudioSource effectSource;

    [Range(0f, 1f)] public float musicVolume = 1f;
    [Range(0f, 1f)] public float effectVolume = 1f;
    public float hearDistance = 14f;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        Sound.UpdateMusicVolume();
    }
}
