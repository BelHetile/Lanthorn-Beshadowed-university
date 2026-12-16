using UnityEngine;

namespace ARTD
{
    public class AudioManager : MonoBehaviour
    {
        const string MusicKey = "artd.music";
        const string SfxKey = "artd.sfx";

        public static AudioManager Instance { get; private set; }

        [Header("Music")]
        [SerializeField] AudioClip m_Music;
        [SerializeField] float m_MusicVolume = 0.45f;

        [Header("UI / game events (2D)")]
        public AudioClip click;
        public AudioClip coin;
        public AudioClip build;
        public AudioClip upgrade;
        public AudioClip sell;
        public AudioClip error;
        public AudioClip place;
        public AudioClip waveStart;
        public AudioClip baseHit;
        public AudioClip victory;
        public AudioClip defeat;

        [Header("World (3D)")]
        public AudioClip hit;
        public AudioClip explosion;
        public AudioClip frostHit;
        public AudioClip enemyDie;
        public AudioClip plagueHit;
        public AudioClip heal;
        public AudioClip bossRoar;
        public AudioClip mineDrop;
        public AudioClip mineBlast;

        [SerializeField] int m_Voices = 12;
        [SerializeField] float m_MinDistance = 0.25f;
        [SerializeField] float m_MaxDistance = 4f;

        AudioSource m_MusicSource;
        AudioSource m_UiSource;
        AudioSource[] m_Pool;
        int m_Next;

        public static bool musicEnabled
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); if (Instance != null) Instance.ApplySettings(); }
        }

        public static bool sfxEnabled
        {
            get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
            set { PlayerPrefs.SetInt(SfxKey, value ? 1 : 0); if (Instance != null) Instance.ApplySettings(); }
        }

        void Awake()
        {
            Instance = this;

            m_MusicSource = gameObject.AddComponent<AudioSource>();
            m_MusicSource.clip = m_Music;
            m_MusicSource.loop = true;
            m_MusicSource.playOnAwake = false;
            m_MusicSource.spatialBlend = 0f;
            m_MusicSource.priority = 0;

            m_UiSource = gameObject.AddComponent<AudioSource>();
            m_UiSource.playOnAwake = false;
            m_UiSource.spatialBlend = 0f;

            m_Pool = new AudioSource[m_Voices];
            for (int i = 0; i < m_Voices; i++)
            {
                var go = new GameObject($"Voice {i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = m_MinDistance;
                src.maxDistance = m_MaxDistance;
                src.dopplerLevel = 0f;
                m_Pool[i] = src;
            }

            ApplySettings();
        }

        void Start()
        {
            if (m_Music != null && musicEnabled)
            {
                m_MusicSource.volume = 0f;
                m_MusicSource.Play();
            }
        }

        void Update()
        {
            float target = musicEnabled ? m_MusicVolume : 0f;
            m_MusicSource.volume = Mathf.MoveTowards(m_MusicSource.volume, target, Time.unscaledDeltaTime * 0.5f);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void ApplySettings()
        {
            if (m_MusicSource == null)
                return;
            if (musicEnabled && !m_MusicSource.isPlaying && m_Music != null)
                m_MusicSource.Play();
            if (!musicEnabled)
                m_MusicSource.Stop();
        }

        public void PlayUI(AudioClip clip, float volume = 1f)
        {
            if (clip == null || !sfxEnabled)
                return;
            m_UiSource.PlayOneShot(clip, volume);
        }

        public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0f)
        {
            if (clip == null || !sfxEnabled)
                return;
            var src = m_Pool[m_Next];
            m_Next = (m_Next + 1) % m_Pool.Length;
            src.transform.position = position;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.volume = volume;
            src.clip = clip;
            src.Play();
        }

        public static void Click()
        {
            if (Instance != null)
                Instance.PlayUI(Instance.click, 0.7f);
        }
    }
}
