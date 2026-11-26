using UnityEngine;

namespace Lumos.Audio
{
    public class MusicController : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.3f;
        [SerializeField] private float intensityLerpSpeed = 1f;

        private AudioSource bassDroneSource;
        private AudioSource tensionSource;
        private float currentIntensity;

        private void Start() { CreateMusicLayers(); }

        private void Update()
        {
            var gm = Core.GameManager.Instance;
            if (gm == null || gm.CurrentState != Core.GameManager.GameState.Playing) return;

            float target = 0.2f;
            var lumos = Core.LumosManager.Instance;
            if (lumos != null) target += (1f - lumos.LumosNormalized) * 0.4f;
            var score = Core.ScoreManager.Instance;
            if (score != null && score.CurrentCombo > 0)
                target += Mathf.Clamp01(score.ComboMultiplier / 8f) * 0.3f;

            currentIntensity = Mathf.Lerp(currentIntensity, Mathf.Clamp01(target), intensityLerpSpeed * Time.deltaTime);

            if (bassDroneSource) bassDroneSource.volume = musicVolume * 0.6f;
            if (tensionSource) tensionSource.volume = musicVolume * currentIntensity * 0.4f;
        }

        private void CreateMusicLayers()
        {
            bassDroneSource = MakeLayer("Bass", GenDrone(55f, 4f), musicVolume * 0.6f);
            tensionSource = MakeLayer("Tension", GenDrone(330f, 4f), 0f);
        }

        private AudioSource MakeLayer(string n, AudioClip c, float v)
        {
            var obj = new GameObject($"Music_{n}");
            obj.transform.SetParent(transform);
            var s = obj.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.volume = v; s.spatialBlend = 0f; s.playOnAwake = false; s.Play();
            return s;
        }

        private AudioClip GenDrone(float freq, float dur)
        {
            int sr = 44100; int n = (int)(sr * dur); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                d[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.3f +
                         Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.2f) *
                        (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.15f * t)) * 0.15f;
            }
            var c = AudioClip.Create("drone", n, 1, sr, false); c.SetData(d, 0); return c;
        }
    }
}
