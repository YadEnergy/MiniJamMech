using UnityEngine;

namespace MySummerFactory
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField]
        private AudioSource ambienceSource;

        [SerializeField]
        private AudioSource sfxSource;

        [SerializeField]
        private AudioSource footstepSource;

        [Header("Ambience")]
        [SerializeField]
        private AudioClip factoryAmbienceLoop;

        [SerializeField, Range(0f, 1f)]
        private float ambienceVolume = 0.35f;

        [Header("General SFX")]
        [SerializeField]
        private AudioClip pickupPartClip;

        [SerializeField]
        private AudioClip installPartClip;

        [SerializeField]
        private AudioClip throwPartClip;

        [SerializeField, Range(0f, 1f)]
        private float sfxVolume = 1f;

        [Header("Footsteps")]
        [SerializeField]
        private AudioClip[] footstepClips;

        [SerializeField, Range(0f, 1f)]
        private float footstepVolume = 0.6f;

        [SerializeField, Min(0.01f)]
        private float footstepInterval = 0.28f;

        [SerializeField]
        private float footstepPitchMin = 0.95f;

        [SerializeField]
        private float footstepPitchMax = 1.05f;

        [Header("Mini-Game SFX")]
        [SerializeField]
        private AudioClip wheelPumpActionClip;

        [SerializeField]
        private AudioClip doorAlignActionClip;

        [SerializeField]
        private AudioClip trunkSequenceCorrectClip;

        [SerializeField]
        private AudioClip trunkSequenceWrongClip;

        [SerializeField]
        private AudioClip hoodTimingPressClip;

        [SerializeField, Range(0f, 1f)]
        private float miniGameSfxVolume = 1f;

        [Header("Master")]
        [SerializeField]
        private bool enableAudio = true;

        public float FootstepInterval => footstepInterval;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Instance.AbsorbMissingClips(this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ResolveAudioSources();
            ConfigureAudioSources();
            PreloadShortSfx();
            StartAmbienceIfAvailable();
        }

        public void PlayPickupPart()
        {
            PlayGeneralSfx(pickupPartClip);
        }

        public void PlayInstallPart()
        {
            PlayGeneralSfx(installPartClip);
        }

        public void PlayThrowPart()
        {
            PlayGeneralSfx(throwPartClip);
        }

        public void PlayWheelPumpAction()
        {
            PlayMiniGameSfx(wheelPumpActionClip);
        }

        public void PlayDoorAlignAction()
        {
            PlayMiniGameSfx(doorAlignActionClip);
        }

        public void PlayTrunkSequenceCorrect()
        {
            PlayMiniGameSfx(trunkSequenceCorrectClip);
        }

        public void PlayTrunkSequenceWrong()
        {
            PlayMiniGameSfx(trunkSequenceWrongClip);
        }

        public void PlayHoodTimingPress()
        {
            PlayMiniGameSfx(hoodTimingPressClip);
        }

        public void PlayFootstep()
        {
            if (!enableAudio
                || footstepSource == null
                || footstepClips == null
                || footstepClips.Length == 0)
            {
                return;
            }

            AudioClip clip = GetRandomAssignedFootstepClip();
            if (clip == null)
            {
                return;
            }

            footstepSource.pitch = Random.Range(footstepPitchMin, footstepPitchMax);
            footstepSource.PlayOneShot(clip, footstepVolume);
        }

        public void StopFootsteps()
        {
            if (footstepSource != null && footstepSource.isPlaying)
            {
                footstepSource.Stop();
            }
        }

        private void PlayGeneralSfx(AudioClip clip)
        {
            PlayOneShot(sfxSource, clip, sfxVolume);
        }

        private void PlayMiniGameSfx(AudioClip clip)
        {
            PlayOneShot(sfxSource, clip, miniGameSfxVolume);
        }

        private void PlayOneShot(AudioSource source, AudioClip clip, float volume)
        {
            if (!enableAudio || source == null || clip == null)
            {
                return;
            }

            source.PlayOneShot(clip, volume);
        }

        private AudioClip GetRandomAssignedFootstepClip()
        {
            int startIndex = Random.Range(0, footstepClips.Length);

            for (int offset = 0; offset < footstepClips.Length; offset++)
            {
                AudioClip clip = footstepClips[(startIndex + offset) % footstepClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }

        private void ResolveAudioSources()
        {
            AudioSource[] sources = GetComponents<AudioSource>();

            if (ambienceSource == null && sources.Length > 0)
            {
                ambienceSource = sources[0];
            }

            if (sfxSource == null && sources.Length > 1)
            {
                sfxSource = sources[1];
            }

            if (footstepSource == null && sources.Length > 2)
            {
                footstepSource = sources[2];
            }
        }

        private void ConfigureAudioSources()
        {
            if (ambienceSource != null)
            {
                ambienceSource.playOnAwake = false;
                ambienceSource.loop = true;
                ambienceSource.volume = ambienceVolume;
                ambienceSource.ignoreListenerPause = true;
            }

            ConfigureOneShotSource(sfxSource);
            ConfigureOneShotSource(footstepSource);
        }

        private static void ConfigureOneShotSource(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.playOnAwake = false;
            source.loop = false;
        }

        private void StartAmbienceIfAvailable()
        {
            if (!enableAudio || ambienceSource == null || factoryAmbienceLoop == null)
            {
                return;
            }

            if (ambienceSource.clip != factoryAmbienceLoop)
            {
                ambienceSource.Stop();
                ambienceSource.clip = factoryAmbienceLoop;
            }

            ambienceSource.volume = ambienceVolume;
            if (!ambienceSource.isPlaying)
            {
                ambienceSource.Play();
            }
        }

        private void AbsorbMissingClips(GameAudioManager duplicate)
        {
            if (duplicate == null)
            {
                return;
            }

            factoryAmbienceLoop ??= duplicate.factoryAmbienceLoop;
            pickupPartClip ??= duplicate.pickupPartClip;
            installPartClip ??= duplicate.installPartClip;
            throwPartClip ??= duplicate.throwPartClip;
            wheelPumpActionClip ??= duplicate.wheelPumpActionClip;
            doorAlignActionClip ??= duplicate.doorAlignActionClip;
            trunkSequenceCorrectClip ??= duplicate.trunkSequenceCorrectClip;
            trunkSequenceWrongClip ??= duplicate.trunkSequenceWrongClip;
            hoodTimingPressClip ??= duplicate.hoodTimingPressClip;

            if ((footstepClips == null || footstepClips.Length == 0)
                && duplicate.footstepClips != null)
            {
                footstepClips = duplicate.footstepClips;
            }

            PreloadShortSfx();
            ConfigureAudioSources();
            StartAmbienceIfAvailable();
        }

        private void PreloadShortSfx()
        {
            LoadClip(pickupPartClip);
            LoadClip(installPartClip);
            LoadClip(throwPartClip);
            LoadClip(wheelPumpActionClip);
            LoadClip(doorAlignActionClip);
            LoadClip(trunkSequenceCorrectClip);
            LoadClip(trunkSequenceWrongClip);
            LoadClip(hoodTimingPressClip);

            if (footstepClips == null)
            {
                return;
            }

            foreach (AudioClip clip in footstepClips)
            {
                LoadClip(clip);
            }
        }

        private static void LoadClip(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            ambienceVolume = Mathf.Clamp01(ambienceVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            footstepVolume = Mathf.Clamp01(footstepVolume);
            miniGameSfxVolume = Mathf.Clamp01(miniGameSfxVolume);
            footstepInterval = Mathf.Max(0.01f, footstepInterval);
            footstepPitchMin = Mathf.Max(0.01f, footstepPitchMin);
            footstepPitchMax = Mathf.Max(0.01f, footstepPitchMax);

            if (footstepPitchMin > footstepPitchMax)
            {
                (footstepPitchMin, footstepPitchMax) =
                    (footstepPitchMax, footstepPitchMin);
            }

            if (Application.isPlaying && Instance == this)
            {
                ConfigureAudioSources();
                StartAmbienceIfAvailable();
            }
        }
    }
}
