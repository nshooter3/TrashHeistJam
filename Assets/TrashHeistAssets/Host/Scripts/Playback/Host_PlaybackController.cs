using System;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using Devhouse.Tools.UI.Modals;
using Devhouse.Tools.Utilities;
using SomethingSpecial.TrashHeist;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;
using UnityEngine.UI;
using System.Linq;

public class Host_PlaybackController : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")]

    [SerializeField]
    public float timeToShowItemUI;

    [SerializeField]
    private GameObject itemUI;

    [SerializeField] 
    private Image realItem;

    [SerializeField]
    private TextMeshProUGUI realItemText;

    [SerializeField]
    private TextMeshProUGUI playerNameText;

    [SerializeField]
    private GameObject rainbowShotDescription;

    [SerializeField]
    private Sprite debugFallbackItemSprite;

    //[SerializeField]
    //private GameObject playerAvatar;

    //[SerializeField]
    //private PlayerAvatar avatar;

    public static Host_PlaybackController Instance;

    public ItemDatabase itemDatabase;

    [SerializeField]
    private Animator animator;

    private HashSet<TrashHeistNamingItem> shownItemsEnums = new();
    [Title("Preview")]

    // track items already shown
    private List<ItemDefinition> shownItems = new List<ItemDefinition>();

    #endregion
    #region Unity Methods
    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;

        switch (callback.newState)
        {
            case TrashHeistGameState.DecideTurn:

                //if (tmSysData.IsTraitorActive && !traitorAssignedShown)
                //    HandleTraitorActivation();
                //else
                //    Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.DecideTurn);
                break;

            default:
                break;
        }
    }

    #endregion
    #region Core Methods

    public void HandleItemActivation(PlayerRef playerRef)
    {
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Playback);

        string playerName = QuantumHelper.GetPlayerNickname(playerRef);

        rainbowShotDescription.SetActive(false);
        realItemText.gameObject.SetActive(true);

        // Try get a named item for this player
        //if (Host_NamingItemController.Instance.TryGetRandomNamedItemForPlayer(playerRef, out TrashHeistNamingItem namedEnum, out string playerNamedItem, out PlayerRef playerWhoNamed))
        //{
        //    Debug.Log("[NAMING] Entered player named item");
        //    if (!itemDatabase.TryGetDefinitionFromEnum(namedEnum, out ItemDefinition namedItem))
        //    {
        //        Debug.LogWarning($"[NAMING] Couldn't find ItemDefinition for {namedEnum}");
        //        return;
        //    }

        //    // Use player-named version
        //    realItem.sprite = namedItem.itemSprite;
        //    realItemText.text = playerNamedItem;
        //    playerNameText.text = $"{playerName} found:";

        //    Host_PlayerListController.Instance.TryGetOpenPlayerSpeechBubble(playerWhoNamed);
        //}
        //else
        //{
            // fallback: random item from level
            List<TrashHeistNamingItem> availableEnums = Host_LevelChangeController.Instance.GetAvailableItemEnumsForCurrentLevel();

            if (availableEnums == null || availableEnums.Count == 0)
            {
                Debug.LogWarning("[NAMING] No item enums available for this level.");
                return;
            }

            // filter out shown items
            List<TrashHeistNamingItem> unseen = availableEnums
                .Where(enumVal => !shownItemsEnums.Contains(enumVal))
                .ToList();

            if (unseen.Count == 0)
            {
                shownItemsEnums.Clear();
                unseen = new List<TrashHeistNamingItem>(availableEnums);
            }

            TrashHeistNamingItem randomEnum = unseen[Random.Range(0, unseen.Count)];
            shownItemsEnums.Add(randomEnum);

            if (!itemDatabase.TryGetDefinitionFromEnum(randomEnum, out ItemDefinition fallbackItem))
            {
                Debug.LogWarning($"[NAMING] Missing fallback item definition for {randomEnum}");
                return;
            }

            realItem.sprite = fallbackItem.itemSprite;
            realItemText.text = fallbackItem.itemName;
            playerNameText.text = $"{playerName} found:";
     //   }

        // Show UI animation and fade
        itemUI.SetActive(true);

        if (animator != null)
        {
            animator.Play("SparkleFX");
        }

        CanvasGroup canvasGroup = itemUI.GetComponent<CanvasGroup>() ?? itemUI.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        StartCoroutine(FadeCanvasGroup(canvasGroup, 0f, 1f, 0.5f, () =>
        {
            TaskRoutine.Delay(timeToShowItemUI, () =>
            {
                StartCoroutine(FadeCanvasGroup(canvasGroup, 1f, 0f, 0.1f, () =>
                {
                    itemUI.SetActive(false);
                    //Host_PlayerListController.Instance.TryGetClosePlayerSpeechBubble();
                }));
            }, realtime: true);
        }));
    }

    public void HandleRainbowItemActivation(PlayerRef playerRef)
    {
        //was this needed?
        //Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Playback);

        string playerName = QuantumHelper.GetPlayerNickname(playerRef);

        rainbowShotDescription.SetActive(true);
        realItemText.gameObject.SetActive(false);

        List<TrashHeistNamingItem> availableEnums = Host_LevelChangeController.Instance.GetAvailableItemEnumsForCurrentLevel();

        if (QuantumHelper.CurrentGame != null)
        {
            if (availableEnums == null || availableEnums.Count == 0)
            {
                Debug.LogWarning("[NAMING] No item enums available for this level.");
                return;
            }

            // filter out shown items
            List<TrashHeistNamingItem> unseen = availableEnums
                .Where(enumVal => !shownItemsEnums.Contains(enumVal))
                .ToList();

            if (unseen.Count == 0)
            {
                shownItemsEnums.Clear();
                unseen = new List<TrashHeistNamingItem>(availableEnums);
            }

            TrashHeistNamingItem randomEnum = unseen[Random.Range(0, unseen.Count)];
            shownItemsEnums.Add(randomEnum);

            if (!itemDatabase.TryGetDefinitionFromEnum(randomEnum, out ItemDefinition fallbackItem))
            {
                Debug.LogWarning($"[NAMING] Missing fallback item definition for {randomEnum}");
                return;
            }

            realItem.sprite = fallbackItem.itemSprite;
        }
        else 
        {
            realItem.sprite = debugFallbackItemSprite;
        }

        ///realItemText.text = $"Your next shots power is boosted!";
        playerNameText.text = $"Powershot Found!";


        // Show UI animation and fade
        itemUI.SetActive(true);

        if (animator != null)
        {
            animator.Play("SparkleFX");
        }

        CanvasGroup canvasGroup = itemUI.GetComponent<CanvasGroup>() ?? itemUI.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        StartCoroutine(FadeCanvasGroup(canvasGroup, 0f, 1f, 0.5f, () =>
        {
            TaskRoutine.Delay(timeToShowItemUI, () =>
            {
                StartCoroutine(FadeCanvasGroup(canvasGroup, 1f, 0f, 0.1f, () =>
                {
                    itemUI.SetActive(false);
                }));
            }, realtime: true);
        }));
    }


    #endregion
    #region Helpers

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration, Action onComplete = null)
    {
        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // Use unscaled time to respect pause/slow motion
            group.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        group.alpha = to;

        group.interactable = to > 0.95f;
        group.blocksRaycasts = to > 0.95f;

        onComplete?.Invoke();
    }


    #endregion
}
