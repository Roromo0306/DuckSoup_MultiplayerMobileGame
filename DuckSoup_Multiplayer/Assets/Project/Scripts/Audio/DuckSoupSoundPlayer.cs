using System.Collections;
using DuckSoup.Features.PowerUps;
using DuckSoup.Features.GameFeel.Menu;
using UnityEngine;

namespace DuckSoup.Features.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class DuckSoupSoundPlayer : MonoBehaviour
    {
        [Header("Audio Source - DuckSoupMixer / SFX")]
        [SerializeField] private AudioSource sfxSource;

        [Header("Medal AudioSource - optional, created automatically")]
        [SerializeField] private AudioSource medalRewardSource;

        [Header("Main Menu")]
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip closeWindow;

        [Header("Countdown")]
        [SerializeField] private AudioClip countdownSequence;
        [SerializeField] private AudioClip countdownTick;
        [SerializeField] private AudioClip countdownGo;

        [Header("Gameplay")]
        [SerializeField] private AudioClip ingredientTap;
        [SerializeField] private AudioClip correctIngredient;
        [SerializeField] private AudioClip incorrectIngredient;
        [SerializeField] private AudioClip recipeCompleted;
        [SerializeField] private AudioClip timeUp;

        [Header("Card lock - Multiplayer")]
        [SerializeField] private AudioClip cardLocked;

        [Header("Combos - Both Modes")]
        [SerializeField] private AudioClip comboX2;
        [SerializeField] private AudioClip comboX3;

        [Header("Special Tokens - Both Modes")]
        [SerializeField] private AudioClip wildcardDuckUsed;
        [SerializeField] private AudioClip poopUsed;
        [SerializeField] private AudioClip completeRecipeUsed;
        [SerializeField] private AudioClip extraComboTimeUsed;

        [Header("Medal reward popup")]
        [SerializeField] private AudioClip bronzeMedalReward;
        [SerializeField] private AudioClip silverMedalReward;
        [SerializeField] private AudioClip goldMedalReward;
        [SerializeField] private AudioClip masterMedalReward;

        [Header("Medals in table selector")]
        [SerializeField] private AudioClip medalSelectorPop;

        [Header("Last 3 seconds of gameplay")]
        [SerializeField] private AudioClip lastSecondsTick;

        [Header("Two Player Results")]
        [SerializeField] private AudioClip winner;
        [SerializeField] private AudioClip confetti;

        [Header("Duck Voices")]
        [SerializeField]
        private AudioClip[] duckVoices = new AudioClip[4];

        [Header("Debug")]
        [SerializeField] private bool warnAboutMissingClips;

        private static DuckSoupSoundPlayer instance;

        private Coroutine medalFade;
        private float medalNormalVolume = 1f;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (sfxSource == null)
                sfxSource = GetComponent<AudioSource>();

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.pitch = 1f;

            PrepareMedalSource();

            DontDestroyOnLoad(gameObject);
        }

        public static void Play(DuckSoupSoundId soundId)
        {
            if (instance == null)
                return;

            AudioClip clip = instance.GetClip(soundId);

            if (IsMedalReward(soundId))
                instance.PlayMedalClip(clip, soundId.ToString());
            else
                instance.PlayClip(clip, soundId.ToString());
        }

        public static void PlayCombo(int multiplier)
        {
            if (multiplier == 2)
                Play(DuckSoupSoundId.ComboX2);
            else if (multiplier == 3)
                Play(DuckSoupSoundId.ComboX3);
        }

        public static void PlayPowerUp(PowerTokenKind kind)
        {
            switch (kind)
            {
                case PowerTokenKind.WildcardDuck:
                    Play(DuckSoupSoundId.WildcardDuckUsed);
                    break;

                case PowerTokenKind.Poison:
                    Play(DuckSoupSoundId.PoopUsed);
                    break;

                case PowerTokenKind.CompleteRecipe:
                    Play(DuckSoupSoundId.CompleteRecipeUsed);
                    break;

                case PowerTokenKind.ExtraComboTime:
                    Play(DuckSoupSoundId.ExtraComboTimeUsed);
                    break;
            }
        }

        public static void PlayMedalReward(MedalRewardKind kind)
        {
            switch (kind)
            {
                case MedalRewardKind.Bronze:
                    Play(DuckSoupSoundId.BronzeMedalReward);
                    break;

                case MedalRewardKind.Silver:
                    Play(DuckSoupSoundId.SilverMedalReward);
                    break;

                case MedalRewardKind.Gold:
                    Play(DuckSoupSoundId.GoldMedalReward);
                    break;

                case MedalRewardKind.Master:
                    Play(DuckSoupSoundId.MasterMedalReward);
                    break;
            }
        }

        public static void PlayDuck(int duckIndex)
        {
            if (instance == null)
                return;

            if (instance.duckVoices == null ||
                duckIndex < 0 ||
                duckIndex >= instance.duckVoices.Length)
            {
                Debug.LogWarning(
                    "[DuckSoupAudio] Invalid duck index: " +
                    duckIndex);

                return;
            }

            instance.PlayClip(
                instance.duckVoices[duckIndex],
                "Duck " + (duckIndex + 1));
        }

        private static bool IsMedalReward(DuckSoupSoundId id)
        {
            return id == DuckSoupSoundId.BronzeMedalReward ||
                   id == DuckSoupSoundId.SilverMedalReward ||
                   id == DuckSoupSoundId.GoldMedalReward ||
                   id == DuckSoupSoundId.MasterMedalReward;
        }

        private void PrepareMedalSource()
        {
            if (medalRewardSource == null ||
                medalRewardSource == sfxSource)
            {
                medalRewardSource =
                    gameObject.AddComponent<AudioSource>();
            }

            medalRewardSource.playOnAwake = false;
            medalRewardSource.loop = false;
            medalRewardSource.spatialBlend = 0f;
            medalRewardSource.pitch = 1f;

            if (sfxSource != null)
            {
                medalRewardSource.outputAudioMixerGroup =
                    sfxSource.outputAudioMixerGroup;
            }
        }

        private void PlayMedalClip(
            AudioClip clip,
            string label)
        {
            StopMedalNow();

            if (clip == null)
            {
                if (warnAboutMissingClips)
                {
                    Debug.LogWarning(
                        "[DuckSoupAudio] Missing clip: " + label,
                        this);
                }

                return;
            }

            PrepareMedalSource();

            medalNormalVolume =
                sfxSource != null ? sfxSource.volume : 1f;

            medalRewardSource.volume = medalNormalVolume;
            medalRewardSource.mute =
                sfxSource != null && sfxSource.mute;

            medalRewardSource.clip = clip;
            medalRewardSource.Play();
        }

        public static void FadeOutMedalReward(float seconds)
        {
            if (instance != null)
                instance.BeginMedalFade(seconds);
        }

        public static void StopMedalReward()
        {
            if (instance != null)
                instance.StopMedalNow();
        }

        private void BeginMedalFade(float seconds)
        {
            if (medalFade != null)
            {
                StopCoroutine(medalFade);
                medalFade = null;
            }

            if (medalRewardSource == null ||
                !medalRewardSource.isPlaying ||
                seconds <= 0f ||
                !isActiveAndEnabled)
            {
                StopMedalNow();
                return;
            }

            medalFade = StartCoroutine(FadeMedal(seconds));
        }

        private IEnumerator FadeMedal(float seconds)
        {
            float initialVolume = medalRewardSource.volume;
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / seconds);

                medalRewardSource.volume = Mathf.Lerp(
                    initialVolume,
                    0f,
                    Mathf.SmoothStep(0f, 1f, t));

                yield return null;
            }

            medalRewardSource.Stop();
            medalRewardSource.clip = null;
            medalRewardSource.volume = medalNormalVolume;

            medalFade = null;
        }

        private void StopMedalNow()
        {
            if (medalFade != null)
            {
                StopCoroutine(medalFade);
                medalFade = null;
            }

            if (medalRewardSource == null)
                return;

            medalRewardSource.Stop();
            medalRewardSource.clip = null;
            medalRewardSource.volume = medalNormalVolume;
        }

        private void PlayClip(
            AudioClip clip,
            string label)
        {
            if (sfxSource == null)
                return;

            if (clip == null)
            {
                if (warnAboutMissingClips)
                {
                    Debug.LogWarning(
                        "[DuckSoupAudio] Missing clip: " + label,
                        this);
                }

                return;
            }

            sfxSource.PlayOneShot(clip);
        }

        private AudioClip GetClip(DuckSoupSoundId id)
        {
            switch (id)
            {
                case DuckSoupSoundId.ButtonClick:
                    return buttonClick;
                case DuckSoupSoundId.CloseWindow:
                    return closeWindow;
                case DuckSoupSoundId.CountdownSequence:
                    return countdownSequence;
                case DuckSoupSoundId.CountdownTick:
                    return countdownTick;
                case DuckSoupSoundId.CountdownGo:
                    return countdownGo;
                case DuckSoupSoundId.IngredientTap:
                    return ingredientTap;
                case DuckSoupSoundId.CorrectIngredient:
                    return correctIngredient;
                case DuckSoupSoundId.IncorrectIngredient:
                    return incorrectIngredient;
                case DuckSoupSoundId.RecipeCompleted:
                    return recipeCompleted;
                case DuckSoupSoundId.TimeUp:
                    return timeUp;
                case DuckSoupSoundId.Winner:
                    return winner;
                case DuckSoupSoundId.Confetti:
                    return confetti;
                case DuckSoupSoundId.CardLocked:
                    return cardLocked;
                case DuckSoupSoundId.ComboX2:
                    return comboX2;
                case DuckSoupSoundId.ComboX3:
                    return comboX3;
                case DuckSoupSoundId.WildcardDuckUsed:
                    return wildcardDuckUsed;
                case DuckSoupSoundId.PoopUsed:
                    return poopUsed;
                case DuckSoupSoundId.CompleteRecipeUsed:
                    return completeRecipeUsed;
                case DuckSoupSoundId.ExtraComboTimeUsed:
                    return extraComboTimeUsed;
                case DuckSoupSoundId.BronzeMedalReward:
                    return bronzeMedalReward;
                case DuckSoupSoundId.SilverMedalReward:
                    return silverMedalReward;
                case DuckSoupSoundId.GoldMedalReward:
                    return goldMedalReward;
                case DuckSoupSoundId.MasterMedalReward:
                    return masterMedalReward;
                case DuckSoupSoundId.MedalSelectorPop:
                    return medalSelectorPop;
                case DuckSoupSoundId.LastSecondsTick:
                    return lastSecondsTick;
                default:
                    return null;
            }
        }

        private void OnDisable()
        {
            StopMedalNow();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}