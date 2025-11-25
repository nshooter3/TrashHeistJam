using System;
using Quantum;

using UnityEngine;
using UnityEngine.UI;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using Devhouse.Tools.Profiles.Color;
using SomethingSpecial.TrashHeist;
using DG.Tweening;
using System.Collections;

public class PlayerAvatar : DevhouseMonoBehaviour
{
    #region Variables
    
    [Title("Settings")] 
    
    [SerializeField]
    private TextMeshProUGUI playerNameText;
    
    [SerializeField]
    protected Image avatarImage;
    
    [SerializeField]
    private Image unknownAvatarImage;

    [SerializeField] 
    private bool startUnknown;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool isUnknown; 
    
    [SerializeField, ReadOnly]
    protected PlayerRef thisPlayer;

    [SerializeField, ReadOnly]
    protected Shared_AnimalArt avatarFace;

    [SerializeField, ReadOnly]
    protected Host_AnimalArt animatedAvatar;

    [SerializeField, ReadOnly]
    private Vector3 originalScale;

    [SerializeField, ReadOnly]
    private bool isPlayingEmotion;

    [SerializeField, ReadOnly]
    private float emotionDuration = 2.0f; 

    [SerializeField, ReadOnly]
    private Coroutine emotionCoroutine;

    private Material originalMaterial;
    private Material instanceMaterial;


    
    #endregion
    #region Unity Methods

    protected void Start()
    {
        if(startUnknown)
            SwitchToUnknownAvatar(true);
        else
            SwitchToDefaultAvatar(true);

        originalScale = avatarImage.transform.localScale;
    }

    #endregion
    #region Core Methods

    public void AssignPlayer(PlayerRef player)
    {
        thisPlayer = player;
        
        string nickname = QuantumHelper.GetPlayerNickname(thisPlayer);
        playerNameText.text = nickname;
    }

    public virtual void MatchAvatarIconToClass(AnimalClasses currentSelectedClass)
    {
        if (Shared_AnimalDataSO.Instance == null)
        {
            LogError($"Player_AnimalDataSO is null, cannot update class selection ui to animal: {currentSelectedClass}");
            return;
        }

        if (!Shared_AnimalDataSO.Instance.TryGetAnimalArtFromClass(currentSelectedClass, out Shared_AnimalArt animalArt))
        {
            LogError($"Could not get animal art for class: {currentSelectedClass}, cannot update class selection ui");
            return;
        }

        avatarFace = animalArt;

        avatarImage.sprite = avatarFace.avatarSprite;
    }
    
    public void MatchAvatarColorToAssignedPlayer()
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
        
        if(avatarImage)
            originalMaterial = avatarImage.material;
        
        Material instanceMaterial = new Material(originalMaterial);
        
        instanceMaterial.SetColor("_Color", color.Color);
        
        if(avatarImage)
            avatarImage.material = instanceMaterial;
    }

    public void SwitchToUnknownAvatar(bool force = false)
    {
        if (!force && isUnknown)
            return;
        
        avatarImage.enabled = false;
        unknownAvatarImage.enabled = true;
        
        isUnknown = true;
    }
    
    public void SwitchToDefaultAvatar(bool force = false)
    {
        if (!force && !isUnknown)
            return;
        
        unknownAvatarImage.enabled = false;
        avatarImage.enabled = true;
        
        isUnknown = false;
    }

    public void ApplyEmotions(EmotionType emotionType, bool doShake = true)
    {
        if (avatarFace == null)
        {
            LogError("No avatar face data assigned. Call MatchAvatarIconToClass first.");
            return;
        }

        if (isPlayingEmotion && emotionCoroutine != null)
            StopCoroutine(emotionCoroutine);

        PauseAnimation();
        isPlayingEmotion = true;

        avatarImage.sprite = avatarFace.GetEmotionSprite(emotionType);

        if (!doShake)
            return;

        Vector3 scaledUp = new Vector3(originalScale.x * 1.5f, originalScale.y * 1.5f, originalScale.z);

        switch (emotionType)
        {
            case EmotionType.Default:
                break;

            case EmotionType.Happy:
            case EmotionType.Hurt:
            case EmotionType.Evil:
                avatarImage.transform.DOScale(scaledUp, 0.5f)
                    .OnComplete(() =>
                        avatarImage.transform.DOScale(originalScale, 1f));

                avatarImage.transform.DOShakePosition(2f, 5)
                    .OnComplete(() =>
                        avatarImage.sprite = avatarFace.GetEmotionSprite(EmotionType.Default));
                break;

            default:
                break;
        }

        emotionCoroutine = StartCoroutine(EndEmotionAfterDelay(emotionDuration));
    }

    private IEnumerator EndEmotionAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        isPlayingEmotion = false;
        ResumeAnimation();
    }

    public virtual void PauseAnimation() { }
    public virtual void ResumeAnimation() { }

    #endregion
    #region Helpers

    #endregion
}
