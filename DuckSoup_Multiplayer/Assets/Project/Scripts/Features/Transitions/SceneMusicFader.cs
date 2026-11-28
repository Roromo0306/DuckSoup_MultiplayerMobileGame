using System.Collections;
using UnityEngine;

namespace DuckSoup.Features.Transitions
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class SceneMusicFader : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;

        [Header("Menu: true / Gameplay: false")]
        [SerializeField] private bool playOnStart = true;

        [SerializeField, Min(0.01f)]
        private float fadeInSeconds = 0.65f;

        [SerializeField, Min(0.01f)]
        private float fadeOutSeconds = 0.30f;

        private float normalVolume = 1f;
        private float fadeVolume;

        private float duckMultiplier = 1f;
        private float duckTarget = 1f;

        private bool prepared;

        private Coroutine currentFade;
        private Coroutine currentDuck;

        public float DuckingTargetMultiplier => duckTarget;

        private bool Prepare()
        {
            if (prepared)
                return true;

            if (musicSource == null)
                musicSource = GetComponent<AudioSource>();

            if (musicSource == null)
                return false;

            normalVolume = musicSource.volume;
            fadeVolume = 0f;

            musicSource.playOnAwake = false;

            prepared = true;

            ApplyVolume();

            return true;
        }

        private void Awake()
        {
            Prepare();
        }

        private void Start()
        {
            if (playOnStart)
                FadeInAndPlay();
        }

        private void ApplyVolume()
        {
            if (musicSource != null)
            {
                musicSource.volume =
                    fadeVolume * duckMultiplier;
            }
        }

        public void FadeInAndPlay()
        {
            if (!Prepare() || musicSource.clip == null)
                return;

            StopCurrentFade();

            if (!musicSource.isPlaying)
                musicSource.Play();

            if (!isActiveAndEnabled)
            {
                fadeVolume = normalVolume;
                ApplyVolume();
                return;
            }

            currentFade = StartCoroutine(
                FadeTo(normalVolume, fadeInSeconds, false));
        }

        public void FadeOutAndStop()
        {
            if (!Prepare())
                return;

            StopCurrentFade();

            if (!musicSource.isPlaying || !isActiveAndEnabled)
            {
                fadeVolume = 0f;
                ApplyVolume();
                musicSource.Stop();
                return;
            }

            currentFade = StartCoroutine(
                FadeTo(0f, fadeOutSeconds, true));
        }

        private IEnumerator FadeTo(
            float target,
            float seconds,
            bool stopAtEnd)
        {
            float initial = fadeVolume;
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, seconds);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed / duration);

                fadeVolume = Mathf.Lerp(
                    initial,
                    target,
                    Mathf.SmoothStep(0f, 1f, t));

                ApplyVolume();

                yield return null;
            }

            fadeVolume = target;
            ApplyVolume();

            if (stopAtEnd)
                musicSource.Stop();

            currentFade = null;
        }

        public void SetDucking(float multiplier, float seconds)
        {
            if (!Prepare())
                return;

            duckTarget = Mathf.Clamp01(multiplier);

            if (currentDuck != null)
            {
                StopCoroutine(currentDuck);
                currentDuck = null;
            }

            if (seconds <= 0f || !isActiveAndEnabled)
            {
                duckMultiplier = duckTarget;
                ApplyVolume();
                return;
            }

            currentDuck = StartCoroutine(
                FadeDucking(duckTarget, seconds));
        }

        private IEnumerator FadeDucking(
            float target,
            float seconds)
        {
            float initial = duckMultiplier;
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed / seconds);

                duckMultiplier = Mathf.Lerp(
                    initial,
                    target,
                    Mathf.SmoothStep(0f, 1f, t));

                ApplyVolume();

                yield return null;
            }

            duckMultiplier = target;
            ApplyVolume();

            currentDuck = null;
        }

        private void StopCurrentFade()
        {
            if (currentFade == null)
                return;

            StopCoroutine(currentFade);
            currentFade = null;
        }

        private void OnDisable()
        {
            StopCurrentFade();

            if (currentDuck != null)
                StopCoroutine(currentDuck);

            currentDuck = null;
        }
    }
}