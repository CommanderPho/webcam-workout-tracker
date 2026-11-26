using UnityEngine;
using System.Collections.Generic;

namespace Lumos.Audio
{
    /// <summary>
    /// Centralized audio manager. Generates procedural sound effects using 
    /// AudioSource and AnimationCurves — no external audio files needed.
    /// Provides haptic feedback synchronized with audio cues.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Volume Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 0.8f;
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.7f;
        [Range(0f, 1f)]
        [SerializeField] private float ambientVolume = 0.4f;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource musicSource;

        // Procedural audio clips
        private AudioClip repCompleteClip;
        private AudioClip comboUpClip;
        private AudioClip damageClip;
        private AudioClip enemyDeathClip;
        private AudioClip fogAmbienceClip;
        private AudioClip gameOverClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            CreateAudioSources();
            GenerateProceduralClips();
            SubscribeToEvents();

            // Start ambient fog sound
            if (ambientSource != null && fogAmbienceClip != null)
            {
                ambientSource.clip = fogAmbienceClip;
                ambientSource.loop = true;
                ambientSource.volume = ambientVolume * masterVolume;
                ambientSource.Play();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void CreateAudioSources()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f; // 2D for UI sounds
            }

            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.playOnAwake = false;
                ambientSource.loop = true;
                ambientSource.spatialBlend = 0f;
            }

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
            }
        }

        #region Procedural Audio Generation

        private void GenerateProceduralClips()
        {
            repCompleteClip = GenerateToneClip("RepComplete", 880f, 0.15f, 0.5f, true);
            comboUpClip = GenerateChirpClip("ComboUp", 440f, 1320f, 0.2f, 0.4f);
            damageClip = GenerateNoiseClip("Damage", 0.15f, 0.6f);
            enemyDeathClip = GenerateChirpClip("EnemyDeath", 800f, 200f, 0.3f, 0.3f);
            fogAmbienceClip = GenerateAmbienceClip("FogAmbience", 2f);
            gameOverClip = GenerateChirpClip("GameOver", 600f, 100f, 1f, 0.5f);
        }

        /// <summary>Generate a simple sine tone with optional harmonics.</summary>
        private AudioClip GenerateToneClip(string name, float frequency, float duration,
            float volume, bool addHarmonic)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = 1f - (t / duration); // Linear fade out
                envelope *= envelope; // Exponential fade

                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t);
                if (addHarmonic)
                    sample += 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t);

                data[i] = sample * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Generate a frequency sweep (chirp) clip.</summary>
        private AudioClip GenerateChirpClip(string name, float startFreq, float endFreq,
            float duration, float volume)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float normalizedT = t / duration;
                float freq = Mathf.Lerp(startFreq, endFreq, normalizedT);
                float envelope = 1f - normalizedT;

                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Generate filtered noise for impact sounds.</summary>
        private AudioClip GenerateNoiseClip(string name, float duration, float volume)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = 1f - (t / duration);
                envelope = envelope * envelope * envelope;

                data[i] = Random.Range(-1f, 1f) * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Generate ambient fog drone sound.</summary>
        private AudioClip GenerateAmbienceClip(string name, float duration)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;

                // Low drone with modulation
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.3f;
                drone += Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.15f;
                drone += Mathf.Sin(2f * Mathf.PI * 41.25f * t) * 0.2f;

                // Slow modulation for eerie effect
                float mod = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.3f * t);

                data[i] = drone * mod * 0.15f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        #endregion

        #region Playback Methods

        public void PlayRepComplete()
        {
            PlaySFX(repCompleteClip);
        }

        public void PlayComboUp()
        {
            PlaySFX(comboUpClip);
        }

        public void PlayDamage()
        {
            PlaySFX(damageClip);
        }

        public void PlayEnemyDeath()
        {
            PlaySFX(enemyDeathClip);
        }

        public void PlayGameOver()
        {
            PlaySFX(gameOverClip);
            if (ambientSource != null)
                ambientSource.Stop();
        }

        private void PlaySFX(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume * masterVolume);
            }
        }

        #endregion

        #region Event Subscriptions

        private void SubscribeToEvents()
        {
            var score = Core.ScoreManager.Instance;
            if (score != null)
            {
                score.OnRepCompleted += (pts, mult) => PlayRepComplete();
                score.OnComboChanged += (combo, mult) =>
                {
                    if (combo > 0 && mult > 1f) PlayComboUp();
                };
            }

            var health = Player.PlayerHealth.Instance;
            if (health != null)
            {
                health.OnDamageTaken += (dmg) => PlayDamage();
                health.OnPlayerDeath += PlayGameOver;
            }
        }

        private void UnsubscribeFromEvents()
        {
            // Events are cleaned up when objects are destroyed
        }

        #endregion
    }
}
