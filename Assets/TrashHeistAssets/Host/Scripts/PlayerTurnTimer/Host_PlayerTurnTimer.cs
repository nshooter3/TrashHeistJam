using System.Collections.Generic;
using DG.Tweening;
using Quantum;

using UnityEngine;
using UnityEngine.UI;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;
using System.Collections;
using Photon.Deterministic;
using System;

public class Host_PlayerTurnTimer : DevhouseBasicModal
{
    #region Variables

    [Title("Settings")]

    [SerializeField]
    private GameObject stateTimeGroup;

    [SerializeField]
    private TextMeshProUGUI stateTimeRemainingTextField;

    [SerializeField]
    private TextMeshProUGUI currentRoundTextField;

    [SerializeField]
    private Transform roundTickerHolder;

    [SerializeField]
    private Transform roundTickPrefab;

    [SerializeField]
    private Color preEscapeColor; //TODO move these to a central color database

    [SerializeField]
    private Color escapeColor; //TODO move these to a central color database

    [SerializeField]
    private Sprite expendedRoundSprite;

    [SerializeField]
    private Sprite futureRoundSprite;

    [SerializeField]
    private Image stopwatchFillImage;

    [SerializeField]
    private Image stopwatchFillMask;

    [SerializeField]
    private Image stopwatchOuterFrameImage;

    [SerializeField] 
    private Gradient stopwatchFillGradient; //TODO move these to a central color database

    [SerializeField]
    private THAudioSO[] countdownSFX;

    [SerializeField]
    private int nextVOSeconds = 10;

    private Coroutine timerRoutine;

    private int totalTime = -1;          

    private int lastPlayedVOTime = -1;   

    private bool timesUpPlayed = false;

    #endregion

    #region Unity Methods

    protected override void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    protected override void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);

        if (timerRoutine != null)
        {
            StopCoroutine(timerRoutine);
            timerRoutine = null;
        }

        base.OnDisable();
    }

    #endregion

    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        switch (callback.newState)
        {
            case TrashHeistGameState.DecideTurn:
                MatchUIToTimedState(f);
                break;
            default:
                break;
        }
    }

    #endregion

    #region Core Methods

    private void MatchUIToTimedState(Frame f)
    {
        if (!f.TryGetSingleton(out GameManagerSystemData gmSysData))
            return;

        if (gmSysData.currentState.timedState)
        {
            stateTimeGroup.SetActive(true);

            if (timerRoutine != null)
                StopCoroutine(timerRoutine);
            timerRoutine = StartCoroutine(UpdateTimerRoutine());
        }
        else
        {
            stateTimeGroup.SetActive(false);

            if (timerRoutine != null)
            {
                StopCoroutine(timerRoutine);
                timerRoutine = null;
            }
        }
    }

    private IEnumerator UpdateTimerRoutine()
    {
        int lastDisplayedTime = -1;
        int totalTimeInSeconds = 0;

        bool played20SecondVO = false;
        bool played10SecondVO = false;

        var f = QuantumRunner.Default.Game.Frames.Verified;

        UpdateRoundData(f);

        if (f.TryGetSingleton(out GameManagerSystemData gmSysData))
        {
            // calculate total time in seconds manually
            int totalFrames = gmSysData.currentState.stateTime.TargetFrame - gmSysData.currentState.stateTime.StartFrame;
            FP totalTimeFP = totalFrames * f.DeltaTime;
            totalTimeInSeconds = (int)totalTimeFP.AsFloat;
        }

        while (true)
        {
            var frame = QuantumRunner.Default.Game.Frames.Verified;

            if (frame.TryGetSingleton(out gmSysData) && gmSysData.currentState.timedState)
            {
                int timeRemaining = (int)gmSysData.currentState.stateTime.RemainingSeconds(QuantumRunner.Default.Game.Frames.Verified);

                UpdateStopwatchGraphic(totalTimeInSeconds, timeRemaining);

                if (timeRemaining != lastDisplayedTime)
                {
                    lastDisplayedTime = timeRemaining;
                    // Format as mm:ss
                    TimeSpan timeRemaining_Formatted = TimeSpan.FromSeconds(timeRemaining);
                    stateTimeRemainingTextField.text = string.Format("{0:D2}:{1:D2}", timeRemaining_Formatted.Minutes, timeRemaining_Formatted.Seconds);

                    // VO at 20s
                    if (!played20SecondVO && timeRemaining == 20)
                    {
                        TrashHeistAudioController.Instance.PlayAudio("COUNTDOWN20SEC", 0, 1f);
                        played20SecondVO = true;
                    }

                    // VO at 10s
                    if (!played10SecondVO && timeRemaining == 10)
                    {
                        TrashHeistAudioController.Instance.PlayAudio("COUNTDOWN10SEC", 0, 1f);
                        played10SecondVO = true;
                    }

                    if (timeRemaining == 0 && !timesUpPlayed)
                    {
                        TrashHeistAudioController.Instance.PlayAudio("TIMESUP", 0, 1f);
                        timesUpPlayed = true;
                    }
                }
            }

            yield return null; 
        }
    }

    private void UpdateRoundData(Frame f)
    {
        MissionDefinitionAsset missionData = GetMissionData(f);

        if (missionData != null)
        {
            if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
                return;

            int preEscapeRounds = missionData.numberOfTurnsToStartEscape;
            int escapeRounds = missionData.numberOfTurnsToEscape;
            int currentRound = tmSysData.currentHeistRound.roundNumber;

            currentRoundTextField.text = "ROUND " + currentRound;
            //if(missionData.showRoundNumbers)
            PopulateRoundTicks(preEscapeRounds, escapeRounds, currentRound);
        }
    }

    private void PopulateRoundTicks(int preEscapeRounds, int escapeRounds, int currentRound)
    {
        int numberOfTotalRounds = preEscapeRounds + escapeRounds;

        //destroy all children and rebuild
        for (int i = roundTickerHolder.childCount - 1; i >= 0; i--)
            Destroy(roundTickerHolder.GetChild(i).gameObject);

        var newTicks = new List<RectTransform>(numberOfTotalRounds);
        for (int i = 0; i < numberOfTotalRounds; i++)
        {
            var t = Instantiate(roundTickPrefab, roundTickerHolder);
            var rt = t.GetComponent<RectTransform>();
            newTicks.Add(rt);
        }

        // Update sprites and colors
        for (int i = 0; i < numberOfTotalRounds; i++)
        {
            var img = newTicks[i].GetComponent<Image>();
            if (img)
            {
                img.sprite = (i <= currentRound - 1) ? expendedRoundSprite : futureRoundSprite;
                img.color = (i < preEscapeRounds) ? preEscapeColor : escapeColor;
            }
        }

        HighlightCurrentRound(currentRound, newTicks);
    }

    private void HighlightCurrentRound(int currentRound, List<RectTransform> ticks)
    {
        if (ticks.Count == 0) return;

        var cur = ticks[currentRound - 1];
        cur.DOKill();
        cur.DOSizeDelta(cur.sizeDelta * 1.5f, 1f)
           .SetEase(Ease.OutBack)
           .SetDelay(1f)
           .SetLink(cur.gameObject, LinkBehaviour.KillOnDestroy);
    }

    private void UpdateStopwatchGraphic(int totalTime, int timeRemaining)
    {
        float progress = 1f - ((float)Mathf.Max(0, timeRemaining) / Mathf.Max(1, totalTime));
        stopwatchFillMask.fillAmount = progress;

        //set color based on time remaining
        Color progressBasedColor = stopwatchFillGradient.Evaluate(progress);
        stopwatchFillImage.color = progressBasedColor;
        stopwatchOuterFrameImage.color = progressBasedColor;
        stateTimeRemainingTextField.color = progressBasedColor;
    }

    #endregion

    #region Helpers
    MissionDefinitionAsset GetMissionData(Frame f)
    {
        if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
            return null;

        return missionDef;
    }


    #endregion
}
