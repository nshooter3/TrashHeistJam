using Quantum;
using Quantum.Collections;

using UnityEngine;
using UnityEngine.UI;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using Devhouse.Tools.Profiles.Color;
using DG.Tweening;
using System;
using System.Collections;

public class Host_PlayerListPlayer : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private GameObject decidingTurnObject;
    
    [SerializeField] 
    private GameObject turnDecidedObject;

    [SerializeField]
    private GameObject escapedObject;

    [SerializeField]
    private TextMeshProUGUI turnOrderLabel;
    
    //[SerializeField]
    //public PlayerAvatar avatar;

    //[SerializeField]
    //public Host_CharacterSelectAvatar avatar;

    [SerializeField]
    private Image avatarBackgroundImage;

    [SerializeField]
    private Image avatarAbilityHolderImage;

    [SerializeField] 
    private Transform slidingTransform;

    //[SerializeField]
    //private float hidePosY_localPos;

    [SerializeField] 
    private float bottomPosY_localPos;
    
    [SerializeField] 
    private float topPosY_localPos;

    [SerializeField] 
    private float timeToSlide;
    
    [SerializeField] 
    private Ease slideEase;

    [SerializeField]
    private TextMeshProUGUI scoreText;

    [SerializeField]
    private GameObject playerSpeechBubble;

    [SerializeField, FoldoutGroup("Ability")]
    private Image[] abilitySlotImages;  // drag the 3 images under AbilityHolder

    [SerializeField, FoldoutGroup("Ability")]
    private Image[] abilitySlotCircles;

    [SerializeField] 
    private Color emptySlotTint = new Color(1, 1, 1, 0.25f);

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private PlayerRef thisPlayer;
    
    private bool watchingTurn = false;

    private AnimalClasses currentAnimalClass;

    #endregion
    #region Unity Methods

    protected void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlayerClassChanged>(this, Quantum_OnPlayerClassChanged);
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
        QuantumEvent.Subscribe<EventOnPlayerTurnDataLockedIn>(this, Quantum_OnPlayerTurnDataLockedIn);
        
        //do something when this character's turn is being played
        QuantumEvent.Subscribe<EventOnPlaybackTurn>(this, Quantum_OnPlaybackTurn);
        
        QuantumEvent.Subscribe<EventOnPlayerCompleteObjective>(this, Quantum_OnPlayerCompletedObjective);
        
        QuantumEvent.Subscribe<EventOnPlayerStoleObjective>(this, Quantum_OnPlayerStoleObjective);
        
        QuantumEvent.Subscribe<EventOnPlayerGainedEscapeStar>(this, Quantum_OnPlayerGainedEscapeStar);

        QuantumEvent.Subscribe<EventOnPlayerAbilityChanged>(this, Quantum_OnPlayerAbilityChanged);
    }

    protected void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void Update()
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;

        MatchScoreAndShow(f, false);
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnPlayerClassChanged(EventOnPlayerClassChanged callback)
    {
        if (callback.player != thisPlayer)
            return;

        PlayerClassConfirmed(callback.newClass);
    }

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.DecideAbility)
        {
            PlayerDecidingTurn();
        }

        if (callback.newState == TrashHeistGameState.DecideTurn)
        {
            watchingTurn = false;
            PlayerDecidingTurn();
        }

        if (callback.newState == TrashHeistGameState.HeistPlayback)
        {
            watchingTurn = true;
            TurnOffTurnObjects();
            GoToBottomPosition(false);
        }
    }
    
    private void Quantum_OnPlayerTurnDataLockedIn(EventOnPlayerTurnDataLockedIn callback)
    {
        if (callback.player != thisPlayer)
            return;

        if (!watchingTurn)
        {
            PlayerTurnLockedIn();
            GoToBottomPosition(false);
        }

    }
    
    private void Quantum_OnPlaybackTurn(EventOnPlaybackTurn callback)
    {
        if (callback.turn.player != thisPlayer)
            return;
        
        //show animal face change
    }
    
    private void Quantum_OnPlayerCompletedObjective(EventOnPlayerCompleteObjective callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        MatchScoreAndShow(f, false);
    }

    private void Quantum_OnPlayerStoleObjective(EventOnPlayerStoleObjective callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (callback.gainingPlayer == thisPlayer || callback.losingPlayer == thisPlayer)
        {
            MatchScoreAndShow(f, false);
        }
    }
    
    private void Quantum_OnPlayerGainedEscapeStar(EventOnPlayerGainedEscapeStar callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (callback.player == thisPlayer)
        {
            MatchScoreAndShow(f, false);
        }
    }

    private void Quantum_OnPlayerAbilityChanged(EventOnPlayerAbilityChanged callback)
    {
        if (callback.player != thisPlayer) return;
        if (callback.newAbility == null) return;

        // Fill the next empty slot with the icon of the chosen ability
        SetNextEmptyAbilitySlot(callback.newAbility.abilityIcon);
        PlayerTurnLockedIn();
    }

    #endregion
    #region Core Methods

    public void AssignPlayer(Frame f, PlayerRef player)
    {
        thisPlayer = player;
        
        //avatar.AssignPlayer(player);
        //avatar.MatchAvatarColorToAssignedPlayer();
        MatchBackgroundToPlayerColor();
        
        //match to current class if they have one, else unknown avatar
        MatchClass(f);
        
        //update turn status bubble
        MatchGameState(f);
        
        //if has an objective, set amount txt and move to top position
        MatchScoreAndShow(f, true);
    
        //ability
        ClearAbilitySlots();
        FillAbilitySlotsFromHistory(f);
    }

    private void PlayerClassConfirmed(AnimalClasses classSelected)
    {
        //avatar.MatchAvatarIconToClass(classSelected);
        //avatar.SwitchToDefaultAvatar();
    }

    private void PlayerDecidingTurn()
    {
        turnDecidedObject.SetActive(false);
        decidingTurnObject.SetActive(true);
        GoToTopPosition(false);
    }

    private void PlayerTurnLockedIn()
    {
        decidingTurnObject.SetActive(false);
        turnDecidedObject.SetActive(true);
    }

    private void TurnOffTurnObjects()
    {
        decidingTurnObject.SetActive(false);
        turnDecidedObject.SetActive(false);
    }

    public void SetEscaped()
    {
        decidingTurnObject.SetActive(false);
        turnDecidedObject.SetActive(false);
        escapedObject.SetActive(true);
    }

    private void MatchScoreAndShow(Frame f, bool instant)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;
        
        int score = omSysData.GetLevelObjectivesForPlayer(thisPlayer);
        
        scoreText.text = $"{score}";
    }

    public void SetSubmitOrderText(string text)
    {
        if (turnOrderLabel != null)
        {
            turnOrderLabel.text = text;
            turnOrderLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }

    private void ClearAbilitySlots()
    {
        if (abilitySlotImages == null) return;
        foreach (var img in abilitySlotImages)
        {
            if (!img) continue;
            img.sprite = null;
            img.enabled = false; 
            img.preserveAspect = true;
        }


        if (abilitySlotCircles == null) return;
        foreach (var img in abilitySlotCircles)
        {
            if (!img) continue;
            img.color = emptySlotTint;
            img.enabled = true;
            img.preserveAspect = true;
        }
    }

    private int GetNextEmptySlotIndex()
    {
        if (abilitySlotImages == null) return -1;
        for (int i = 0; i < abilitySlotImages.Length; i++)
        {
            if (abilitySlotImages[i] && abilitySlotImages[i].sprite == null)
                return i;
        }
        return -1;
    }

    private void SetNextEmptyAbilitySlot(Sprite icon)
    {
        if (!icon || abilitySlotImages == null) return;

        int idx = GetNextEmptySlotIndex();
        if (idx < 0) idx = abilitySlotImages.Length - 1; // if full, overwrite last (safe fallback)

        var img = abilitySlotImages[idx];
        if (!img) return;

        img.sprite = icon;
        img.enabled = true;
        img.preserveAspect = true;

        // set ability color circle to player color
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

        var circleImg = abilitySlotCircles[idx];
        if (!circleImg) return;

        circleImg.color = color.Color;
        circleImg.enabled = true;
        circleImg.preserveAspect = true;
    }

    private void FillAbilitySlotsFromHistory(Frame f)
    {
        if (!f.TryGetSingleton(out AbilityManagerSystemData sysData))
            return;

        var entry = sysData.abilityHistoryByPlayer[thisPlayer];

        if (!f.TryResolveList(entry.abilities, out QList<AssetRef<Ability>> qlist))
            return;

        ClearAbilitySlots();

        int filled = 0;
        foreach (var aref in qlist)
        {
            if (!aref.IsValid) continue;
            if (!f.TryFindAsset(aref, out Ability ab) || ab == null) continue;

            if (filled >= (abilitySlotImages?.Length ?? 0))
                break;

            SetNextEmptyAbilitySlot(ab.abilityIcon);
            filled++;
        }
    }

    #endregion
    #region Helpers

    private void MatchBackgroundToPlayerColor()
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

        float darkenFactor = 0.75f;
        float veryDarkFactor = 0.25f;

        Color originalColor = color.Color;
        Color darkenedColor = new Color(originalColor.r * darkenFactor, originalColor.g * darkenFactor, originalColor.b * darkenFactor, originalColor.a);
        Color veryDarkenedColor = new Color(originalColor.r * veryDarkFactor, originalColor.g * veryDarkFactor, originalColor.b * veryDarkFactor, originalColor.a);
        avatarBackgroundImage.color = darkenedColor;
        avatarAbilityHolderImage.color = veryDarkenedColor;
        escapedObject.GetComponent<Image>().color = veryDarkenedColor;
    }

    private void MatchClass(Frame f)
    {
        if(!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot match player avatar.");
            return;
        }
        
        AnimalClasses aClass = tmSysData.GetPlayerClass(f, thisPlayer);

        if (aClass == AnimalClasses.None)
            return;

        currentAnimalClass = aClass;
        
        //avatar.MatchAvatarIconToClass(aClass);
        //avatar.SwitchToDefaultAvatar(force:true);
        //avatar.AnimateFace();
    }

    private void MatchGameState(Frame f)
    {
        if (!f.TryGetSingleton(out GameManagerSystemData gmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot change decide turn ui.");
            return;
        }

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot change decide turn ui.");
            return;
        }

        if (gmSysData.currentState.state == TrashHeistGameState.DecideTurn)
        {
            if (tmSysData.IsPlayerTurnSubmitted(f, thisPlayer))
                PlayerTurnLockedIn();
            else
                PlayerDecidingTurn();

            if (tmSysData.IsPlayerEscaped(thisPlayer))
                SetEscaped();
        }

        if (gmSysData.currentState.state == TrashHeistGameState.HeistPlayback)
        {
            TurnOffTurnObjects();
        }

    }
    /*
    [Button("Go To Hide Position")]
    public void GoToHidePosition(bool instant)
    {
        if (instant)
        {
            slidingTransform.localPosition = new Vector3(0, hidePosY_localPos, 0);
        }

        slidingTransform.DOLocalMoveY(hidePosY_localPos, timeToSlide).SetEase(slideEase);
    }
    */

    [Button("Go To Bottom Position")]
    public void GoToBottomPosition(bool instant)
    {
        if (instant)
        {
            slidingTransform.localPosition = new Vector3(0, bottomPosY_localPos, 0);
        }

        slidingTransform.DOLocalMoveY(bottomPosY_localPos, timeToSlide).SetEase(slideEase);
    }
    
    [Button("Go To Top Position")]
    public void GoToTopPosition(bool instant)
    {
        if (instant)
        {
            slidingTransform.localPosition = new Vector3(0, topPosY_localPos, 0);
        }

        slidingTransform.DOLocalMoveY(topPosY_localPos, timeToSlide).SetEase(slideEase);
    }

    public AnimalClasses GetCurrentAnimalClass()
    {
        return currentAnimalClass;
    }

    public void OpenPlayerSpeechBubble()
    {
        playerSpeechBubble.SetActive(true);
    }

    public void ClosePlayerSpeechBubble()
    {
        playerSpeechBubble.SetActive(false);
    }

    #endregion
}
