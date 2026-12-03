using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
                Debug.LogError("AudioManager is NULL");
            return _instance;
        }
    }

    [Header("AudioSources")]
    [SerializeField] private AudioSource _sfxAudioSource;

    private void Awake()
    {
        if (_instance != null & _instance != this)
        {
            // Only this script: the buttons in this scene play their sounds through our AudioSource.
            Destroy(this);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlaySfxClip(AudioClip _clip)
    {
        if (_clip != null)
        {
            _sfxAudioSource.clip = _clip;
            _sfxAudioSource.Play();
        }
    }
}
