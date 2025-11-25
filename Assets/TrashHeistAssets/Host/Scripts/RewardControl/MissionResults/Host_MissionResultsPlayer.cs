using Quantum;

using UnityEngine;
using UnityEngine.UI;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using Devhouse.Tools.Profiles.Color;
using DG.Tweening;

using System.Collections.Generic;
using System.Collections;

public class Host_MissionResultsPlayer : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")]

    [SerializeField]
    private PlayerAvatar avatar;

    [SerializeField]
    private Slider totalStarSlider;

    [SerializeField]
    private Image totalStarFill;

    [SerializeField]
    private TextMeshProUGUI totalStarCountText;

    [SerializeField]
    private Slider levelStarSlider;

    [SerializeField]
    private Image levelStarFill;

    [SerializeField]
    private float timeToTweenLevelSlider;

    [SerializeField]
    private Ease slideEase;

    [Header("Award Label")]

    [SerializeField]
    private TextMeshProUGUI awardLabel;

    [SerializeField]
    private float awardLabelFadeTime = 0.15f;

    [SerializeField]
    private Vector2 awardLabelOffset = new Vector2(0, 28f);

    [Title("Preview")]

    [SerializeField, ReadOnly]
    private PlayerRef thisPlayer;

    [SerializeField, ReadOnly]
    private bool hasLevelObjectives;

    [SerializeField, ReadOnly]
    private int minTotalFloor;

    [SerializeField, ReadOnly]
    private Color playerTextColor = Color.white;

    [SerializeField, ReadOnly] 
    private int targetTotal;

    public PlayerRef Player => thisPlayer;

    public bool HasLevelObjectives => hasLevelObjectives;

    #endregion
    #region Unity Methods



    #endregion
    #region Core Methods

    public void AssignPlayer(Frame f, PlayerRef player)
    {
        thisPlayer = player;

        avatar.AssignPlayer(player);
        avatar.MatchAvatarColorToAssignedPlayer();
        MatchSliderToPlayerColor();

        //match to current class if they have one, else unknown avatar
        MatchClass(f);

        //if has an objective, set amount txt
        MatchScore(f);
    }

    #endregion
    #region Helpers

    private void MatchClass(Frame f)
    {
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot match player avatar.");
            return;
        }

        AnimalClasses aClass = tmSysData.GetPlayerClass(f, thisPlayer);

        if (aClass == AnimalClasses.None)
            return;

        avatar.MatchAvatarIconToClass(aClass);
        avatar.SwitchToDefaultAvatar(force: true);
    }

    private void MatchSliderToPlayerColor()
    {
        if (thisPlayer == PlayerRef.None)
        {
            LogError($"No player assigned to grab color from, avatar will not change color");
            return;
        }

        if (!THColorPalette.TryGetDefaultTheme(out THColorPalette palette))
        {
            LogError($"Could not get TH color palette, avatar will not change color");
            return;
        }

        if (!palette.TryGetPlayerColor(thisPlayer, out SmartColor color))
        {
            LogError($"Unable to get player color for player: {thisPlayer}, avatar will not change color");
            return;
        }

        playerTextColor = color.Color;

        totalStarFill.color = color.Color;

        // also apply to total star text
        totalStarCountText.color = color.Color;

        Color originalColor = color.Color;
        float lightenAmount = 0.5f;
        Color lighterColor = Color.Lerp(originalColor, Color.white, lightenAmount);
        levelStarFill.color = lighterColor;

        if (awardLabel != null)
        {
            var c = playerTextColor; c.a = 0f;
            awardLabel.color = c;
        }
    }

    public void MatchScore(Frame f)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        //set both to total objectives collected, will animate level stars collected from this point

        int totalScore = omSysData.GetTotalObjectivesForPlayer(thisPlayer);
        int levelScore = omSysData.GetLevelObjectivesForPlayer(thisPlayer);

        if (levelScore > 0)
            hasLevelObjectives = true;

        int preBankedScore = totalScore - levelScore;
        minTotalFloor = preBankedScore;

        int displayFloor = Mathf.Max(0, preBankedScore);
        totalStarSlider.value = displayFloor;
        levelStarSlider.value = displayFloor;

        totalStarCountText.text = $"x{displayFloor}";

        targetTotal = totalScore;
    }

    public void ShowLevelStarGain(Frame f)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        int totalScore = omSysData.GetTotalObjectivesForPlayer(thisPlayer);
        int levelScore = omSysData.GetLevelObjectivesForPlayer(thisPlayer);

        int preBankedScore = totalScore - levelScore;
        int postBankedScore = totalScore;

        levelStarSlider.value = preBankedScore;
        levelStarSlider.DOValue(postBankedScore, timeToTweenLevelSlider).SetEase(slideEase);

        DOTween.To(() => preBankedScore, x => {
            totalStarCountText.text = $"x{x}";
        }, postBankedScore, timeToTweenLevelSlider).SetEase(slideEase);
    }

    public IEnumerator PlayAwardsSequentially(IEnumerable<Host_MissionResultsTracker.Award> awards, float perAwardDuration, Ease ease)
    {
        foreach (var a in awards)
        {
            if (a.Points == 0) continue;
            // pass the category display name so the label shows it
            yield return TweenAddStars(a.Points, a.Name, perAwardDuration, ease);
        }
    }

    public IEnumerator PlayAward(Host_MissionResultsTracker.Award award, float duration, Ease ease, System.Action onComplete)
    {
        if (award.Points != 0)
            yield return TweenAddStars(award.Points, award.Name, duration, ease);

        onComplete?.Invoke();
    }

    // tween the active (level) slider up by delta and keep the total text in sync
    private IEnumerator TweenAddStars(int delta, string categoryName, float duration, Ease ease)
    {
        if (awardLabel != null)
        {
            // set text and color (same as player's color)
            var sign = delta >= 0 ? "+" : "";
            awardLabel.text = $"{categoryName}  {sign}{delta}";
            var labelColor = playerTextColor; labelColor.a = 0f;
            awardLabel.color = labelColor;

            // fade in / float up / fade out alongside the bar tween
            var fadeIn = awardLabel.DOFade(1f, awardLabelFadeTime);
            //var floatUp = awardLabel.rectTransform
            //    .DOAnchorPos(awardLabelOffset, duration)
            //    .SetRelative(true).SetEase(Ease.OutSine);
            var fadeOut = awardLabel
                .DOFade(0f, awardLabelFadeTime)
                .SetDelay(Mathf.Max(0f, duration - awardLabelFadeTime));
        }

        float start = levelStarSlider.value;
        float unclampedEnd = Mathf.Max(minTotalFloor, start + delta);
        float end = Mathf.Clamp(unclampedEnd, totalStarSlider.minValue, totalStarSlider.maxValue);

        levelStarSlider.value = start;
        var tween = levelStarSlider.DOValue(end, duration).SetEase(ease);

        // also tick up the visible total text; we base it on slider’s end
        int startCount = Mathf.RoundToInt(start);
        int endCount = Mathf.RoundToInt(end);
        DOTween.To(() => startCount, x => { totalStarCountText.text = $"x{x}"; }, endCount, duration).SetEase(ease);

        yield return tween.WaitForCompletion();

        // reset label offset so the next award starts from the baseline
        //awardLabel.rectTransform.anchoredPosition -= awardLabelOffset;
    }

    public void ConfigureScale(int maxValue)
    {
        // set both sliders ranges and restore our prebanked floor value
        totalStarSlider.maxValue = maxValue;
        levelStarSlider.maxValue = maxValue;

        // we stored the starting value in minTotalFloor, make sure the bar shows that floor
        float floor = Mathf.Clamp(minTotalFloor, totalStarSlider.minValue, maxValue);
        totalStarSlider.value = floor;
        levelStarSlider.value = floor;
    }

    #endregion
}
