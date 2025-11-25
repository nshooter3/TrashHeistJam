using System.Collections;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Coroutines.TaskRoutines;

namespace SomethingSpecial.TrashHeist
{
    public class TrashHeistBackgroundAudio : DevhouseMonoBehaviour
    {
        #region Variables

        [Title("Settings")]

        [SerializeField]
        private float fadeDuration = 2.0f;
        
        [SerializeField]
        private float audioChangeDelay = 0f;
        
        [SerializeField]
        private float minigameFinishAudioDelay = 0f;

        [SerializeField] 
        private float cinematicFadeIn = 0.15f;

        [SerializeField] 
        private float cinematicFadeOut = 0.20f;

        [Title("Preview")]
        
        [SerializeField, ReadOnly]
        private string currentAudioID = "";

        [SerializeField, ReadOnly]
        private Coroutine oneShotCoroutine;

        [SerializeField, ReadOnly]
        private int activeOneShotToken = 0;   // non-zero means a one-shot owns resume rights

        [SerializeField, ReadOnly]
        private int nextOneShotToken = 1;

        public static TrashHeistBackgroundAudio Instance;

        private string suspendedBGMID = null;  // what BGM we paused
        private string activeCinematicAudioID = null; // currently playing story track

        #endregion
        #region Unity Methods

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
            QuantumEvent.Subscribe<EventOnMinigameStarted>(this, Quantum_OnMinigameStarted);
            QuantumEvent.Subscribe<EventOnMinigameCountdownStart>(this, Quantum_OnMinigameCountdownStart);
            QuantumEvent.Subscribe<EventOnMinigameFinished>(this, Quantum_OnMinigameFinished);
        }

        private void OnDisable()
        {
            QuantumEvent.UnsubscribeListener(this);
            CancelOneShotIfAny();
        }

        #endregion
        #region Quantum Callbacks

        private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
        {
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
            {
                suspendedBGMID = GetIDFromGameState(callback.newState);
                return;
            }

            CancelOneShotIfAny();

            string newAudioID = "";

            newAudioID = GetIDFromGameState(callback.newState);

            //avoid restarting the same music unnecessarily
            if (currentAudioID == newAudioID)
                return;

            TaskRoutine.Start(ChangePlayingAudio(newAudioID));
        }

        private void Quantum_OnMinigameStarted(EventOnMinigameStarted callback)
        {
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
                return;

            CancelOneShotIfAny();

            if (!string.IsNullOrEmpty(currentAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(currentAudioID, fadeDuration);
            }
        }

        private void Quantum_OnMinigameCountdownStart(EventOnMinigameCountdownStart callback)
        {
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
                return;

            CancelOneShotIfAny();

            currentAudioID = "MINIGAMEMUSIC";
            TrashHeistAudioController.Instance.PlayAudio(currentAudioID, fadeDuration, 1f);
        }

        private void Quantum_OnMinigameFinished(EventOnMinigameFinished callback)
        {
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
                return;

            CancelOneShotIfAny();

            Frame f = callback.Game.Frames.Verified;
            
            if (!f.TryGetCurrentGameState(out TimedStateSettings stateSettings))
                return;
        
            string newAudioID = GetIDFromGameState(stateSettings.state);
            
            if (!string.IsNullOrEmpty(currentAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(currentAudioID, fadeDuration);
            }
            
            currentAudioID = newAudioID;
            
            TaskRoutine.Delay(minigameFinishAudioDelay, () => TrashHeistAudioController.Instance.PlayAudio(currentAudioID, fadeDuration, 1f));
        }

        private string GetIDFromGameState(TrashHeistGameState state)
        {
            //decide which background music to use based on game state
            switch (state)
            {
                case TrashHeistGameState.DecideCharacter:
                    return "SELECTION";

                case TrashHeistGameState.DecideTurn:
                    return "PLANNING";

                case TrashHeistGameState.HeistPlayback:
                    return "GAMEPLAY";

                case TrashHeistGameState.NamingItem:
                    {
                        Frame f = QuantumHelper.LatestVerifiedFrame;

                        if (f.TryGetSingleton(out NamingItemManagerSystemData sysData) &&
                            f.TryFindAsset(sysData.dataAsset, out NamingItemManagerData managerData))
                        {
                            if (!managerData.canTriggerNamingItem)
                            {
                                return null; 
                            }
                        }
                        return "NAMEITEM";
                    }
                
                case TrashHeistGameState.HeistResults:
                    return "HEISTEND_MUSIC";

                default:
                    //optionally fallback to DEFAULT or stop playing
                    return null;

            }
        }

        private IEnumerator ChangePlayingAudio(string newAudioID, bool useChangeDelay = true)
        {
            if (!string.IsNullOrEmpty(newAudioID))
            {
                TrashHeistAudioController.Instance.PlayAudio(newAudioID, fadeDuration, 1f);
                
                if(useChangeDelay)
                    yield return new WaitForSeconds(audioChangeDelay);
            }
            
            if (!string.IsNullOrEmpty(currentAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(currentAudioID, fadeDuration);
            }

            currentAudioID = newAudioID;
        }

        public IEnumerator PauseBackgroundAndPlayOneShot(string oneShotID, float oneShotDuration)
        {
            CancelOneShotIfAny();

            // Stop any existing one-shot coroutine
            if (oneShotCoroutine != null)
            {
                StopCoroutine(oneShotCoroutine);
                oneShotCoroutine = null;
            }

            oneShotCoroutine = StartCoroutine(PlayOneShotRoutine(oneShotID, oneShotDuration));
            yield return oneShotCoroutine;
        }

        private IEnumerator PlayOneShotRoutine(string oneShotID, float oneShotDuration)
        {
            string previousAudioID = currentAudioID;

            int myToken = nextOneShotToken++;
            activeOneShotToken = myToken;

            if (!string.IsNullOrEmpty(currentAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(currentAudioID, 0f);
            }

            // mark that no bgm is active while suspended
            currentAudioID = null;

            TrashHeistAudioController.Instance.PlayAudio(oneShotID, 0f, 1f);

            // Use realtime so slow mo doesn't stretch this forever
            yield return new WaitForSecondsRealtime(oneShotDuration);

            // Only resume if (a) this one shot is still the active owner and (b) nothing else started bgm
            if (activeOneShotToken == myToken && string.IsNullOrEmpty(currentAudioID) && !string.IsNullOrEmpty(previousAudioID))
            {
                TrashHeistAudioController.Instance.PlayAudio(previousAudioID, fadeDuration, 1f);
                currentAudioID = previousAudioID;
            }

            // cleanup
            if (oneShotCoroutine != null)
            {
                StopCoroutine(oneShotCoroutine);
                oneShotCoroutine = null;
            }

            if (activeOneShotToken == myToken)
                activeOneShotToken = 0;
        }

        private void CancelOneShotIfAny()
        {
            if (oneShotCoroutine != null)
            {
                StopCoroutine(oneShotCoroutine);
                oneShotCoroutine = null;
            }

            //if a cinematic/story track is playing, kill it immediately
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(activeCinematicAudioID, 0f);
                activeCinematicAudioID = null;
            }

            //drop ownership and any pending resume
            activeOneShotToken = 0;
            suspendedBGMID = null;
        }

        public int BeginCinematicHold(string audioID)
        {
            if (activeOneShotToken != 0 && activeCinematicAudioID == audioID)
                return activeOneShotToken;

            if (oneShotCoroutine != null)
            {
                StopCoroutine(oneShotCoroutine);
                oneShotCoroutine = null;
            }
            activeOneShotToken = 0;

            if (!string.IsNullOrEmpty(activeCinematicAudioID) && activeCinematicAudioID != audioID)
            {
                TrashHeistAudioController.Instance.StopAudio(activeCinematicAudioID, 0f);
                activeCinematicAudioID = null;
            }

            var previous = currentAudioID;
            if (!string.IsNullOrEmpty(previous))
                TrashHeistAudioController.Instance.StopAudio(previous, fadeDuration);

            suspendedBGMID = previous;
            currentAudioID = null;
            activeCinematicAudioID = string.IsNullOrEmpty(audioID) ? null : audioID;

            int myToken = nextOneShotToken++;
            activeOneShotToken = myToken;

            if (!string.IsNullOrEmpty(activeCinematicAudioID))
                TrashHeistAudioController.Instance.PlayAudio(activeCinematicAudioID, cinematicFadeIn, 1f);

            return myToken;
        }

        public void EndCinematicHold(int token)
        {
            if (activeOneShotToken != token)
                return; // stale caller

            // Fade out story track if any
            if (!string.IsNullOrEmpty(activeCinematicAudioID))
            {
                TrashHeistAudioController.Instance.StopAudio(activeCinematicAudioID, cinematicFadeOut);
            }

            // If nothing is currently playing, resume suspended BGM OR fallback to GAMEPLAY
            if (string.IsNullOrEmpty(currentAudioID))
            {
                string resumeID = !string.IsNullOrEmpty(suspendedBGMID) ? suspendedBGMID : "GAMEPLAY";
                if (!string.IsNullOrEmpty(resumeID))
                {
                    TrashHeistAudioController.Instance.PlayAudio(resumeID, fadeDuration, 1f);
                    currentAudioID = resumeID;
                }
            }

            // clear state
            activeCinematicAudioID = null;
            suspendedBGMID = null;
            activeOneShotToken = 0;
        }

        #endregion
    }
}
