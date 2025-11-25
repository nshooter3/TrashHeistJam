using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using DG.Tweening;
using SomethingSpecial.TrashHeist;
using UnityEngine;
using Quantum.TrashHeist;
using Devhouse.Tools.Profiles.Color;
using UnityEngine.UI;
using Photon.Realtime;
using DG.Tweening.Plugins.Options;
using Unity.Cinemachine;
using UnityEngine.Rendering;

public class Host_InteractableTestEscape : Host_BaseInteractableObject
{
    [SerializeField]
    private float timeItTakesToEnter;

    [SerializeField]
    private float delayToShowSeats;

    [SerializeField, FoldoutGroup("Player Scale")]
    private float timeToScalePlayer;

    [SerializeField, FoldoutGroup("Player Scale")]
    private Ease scaleDownPlayerEase;

    [SerializeField, FoldoutGroup("Player Scale")]
    private float preShrinkPlayerDelay;

    [SerializeField, FoldoutGroup("Star Reward")]
    private Transform starHolder;

    [SerializeField, FoldoutGroup("Seats Available")]
    private Transform seatsOpenHolder;

    [SerializeField, FoldoutGroup("Seats Available")]
    private GameObject seatPrefab;

    [SerializeField, FoldoutGroup("Star Reward")]
    private float starScaleTime;

    [SerializeField, FoldoutGroup("Star Reward")]
    private Ease starScaleEase;

    [SerializeField, FoldoutGroup("Star Reward")]
    private List<Host_WorldStar> allStars;

    [SerializeField, FoldoutGroup("Van Seats To Fill")]
    private List<Host_VanSeat> allSeats;
    [SerializeField, FoldoutGroup("Van Seats To Fill")]
    private int debugPlayerCount = 3;

    [SerializeField, FoldoutGroup("Van Seat cost")]
    private int baseSingleSeatCost = 6;        // last seat target at 2 players
    [SerializeField, FoldoutGroup("Van Seat cost")]
    private int slopePerPlayer = 1;            // how much last seat rises per extra player
    [SerializeField, FoldoutGroup("Van Seat cost")]
    private int firstCostWhenTwoSeats = 2;     // first seat when there are exactly 2 seats
    [SerializeField, FoldoutGroup("Van Seat cost")]
    private int firstCostWhenThreePlus = 1;    // first seat when there are 3+ seats

    [SerializeField]
    public float overscaleAmountForSeats = 3;
    [SerializeField] private float holdDurationAtOverscale = 1f;

    [SerializeField]
    private SpriteRenderer[] vanUndersideHightlight_Sprites;
    private Dictionary<SpriteRenderer, Color> vanUndersideHighlight_OriginalColor = new();

    private HashSet<Host_WorldStar> usedStars = new();

    private readonly Dictionary<PlayerRef, Host_VanSeat> seatByPlayer = new();

    public float EntranceTime => timeItTakesToEnter; // read-only to other scripts
    public float SeatDelay => delayToShowSeats; // read-only to other scripts

    [SerializeField, FoldoutGroup("VanDrivingPath")]
    private Transform vanModelToMoveOnPath;
    [SerializeField, FoldoutGroup("VanDrivingPath")]
    private List<Transform> vanEnterPath;
    [SerializeField, FoldoutGroup("VanDrivingPath")]
    private List<Transform> vanExitPath;

    private const int TicketSortStride = 10;

    private void Start()
    {
        // Initialize the dictionary before use
        vanUndersideHighlight_OriginalColor = new Dictionary<SpriteRenderer, Color>();

        // Build dictionary with original colors
        foreach (SpriteRenderer spriteRenderer in vanUndersideHightlight_Sprites)
        {
            if (spriteRenderer == null)
                continue;

            vanUndersideHighlight_OriginalColor[spriteRenderer] = spriteRenderer.color;
        }
    }

    public void UpdateVanSeats()
    {
        // Rebuild the list from children (prevents duplicates)
        allSeats.Clear();
        foreach (Transform child in seatsOpenHolder)
        {
            var seat = child.GetComponent<Host_VanSeat>();
            if (seat != null) allSeats.Add(seat);
        }

        int currentlyConnectedPlayers = 0;

        if (QuantumHelper.CurrentGame == null)
            currentlyConnectedPlayers = debugPlayerCount;
        else
        {
            Frame f = QuantumHelper.LatestVerifiedFrame;
            f.TryGetValidNonHostPlayers(out var allPlayers);
            if (allPlayers != null) currentlyConnectedPlayers = allPlayers.Count;
        }

        // Half the players, floored, never below 1
        int seatsAvailable = Mathf.Max(1, (currentlyConnectedPlayers + 1) / 2);

        // Grow to target
        while (allSeats.Count < seatsAvailable)
        {
            GameObject newSeat = Instantiate(seatPrefab, seatsOpenHolder);
            var newSeatLogic = newSeat.GetComponent<Host_VanSeat>() ?? newSeat.AddComponent<Host_VanSeat>();
            allSeats.Add(newSeatLogic);

        }

        // Shrink to target (destroy extra GOs then remove)
        if (allSeats.Count > seatsAvailable)
        {
            for (int i = seatsAvailable; i < allSeats.Count; i++)
            {
                if (allSeats[i] != null) Destroy(allSeats[i].gameObject);
            }
            int removeCount = allSeats.Count - seatsAvailable;             // <-- key fix
            allSeats.RemoveRange(seatsAvailable, removeCount);
        }

        // Pricing
        List<int> costs = BuildSeatCosts(currentlyConnectedPlayers, allSeats.Count);
        for (int i = 0; i < allSeats.Count; i++)
            allSeats[i].costOfSeat = costs[i];

        // Layout
        LayoutSeatsCentered();
        
        //arrange ticket sort order
        UpdateTicketSortOrder();
        
        if (QuantumHelper.CurrentGame != null)
            TrashHeistCommandDispatcher.SendVanSeatCount(seatsAvailable);
    }

    private List<int> BuildSeatCosts(int players, int seatCount)
    {
        var costs = new List<int>(seatCount);
        if (seatCount <= 0) return costs;

        // Single seat case: make it the "battle" seat so it can't be rushed
        if (seatCount == 1)
        {
            int single = baseSingleSeatCost + Mathf.Max(0, players - 2) * slopePerPlayer;
            costs.Add(Mathf.Max(1, single));
            return costs;
        }

        // Multi-seat: set first/last targets, then geometric in between
        int lastTarget = baseSingleSeatCost + Mathf.Max(0, players - 2) * slopePerPlayer;
        int firstTarget = (seatCount >= 3) ? firstCostWhenThreePlus : firstCostWhenTwoSeats;

        firstTarget = Mathf.Max(1, firstTarget);
        lastTarget = Mathf.Max(firstTarget + 1, lastTarget); // ensure last > first

        float ratio = Mathf.Pow((float)lastTarget / firstTarget, 1f / (seatCount - 1));

        int prev = 0;
        for (int i = 0; i < seatCount; i++)
        {
            int c = Mathf.RoundToInt(firstTarget * Mathf.Pow(ratio, i));
            c = Mathf.Max(1, c);

            // enforce strictly increasing pricing
            if (i > 0 && c <= prev) c = prev + 1;

            costs.Add(c);
            prev = c;
        }

        return costs;
    }

    void LayoutSeatsCentered()
    {
        float spacing = 5;

        int n = allSeats.Count;
        if (n == 0) return;

        float start = -spacing * 0.5f * (n - 1); // symmetric around 0
        for (int i = 0; i < n; i++)
        {
            var t = allSeats[i].transform;
            float x = start + i * spacing;
            t.localPosition = new Vector3(x, 0f, 0f); // centered under parent
        }
    }

    void UpdateTicketSortOrder()
    {
        if (allSeats == null || allSeats.Count == 0) return;

        // use the first seats layer as the canonical layer for everything
        int layerId = allSeats[0].seatSprite != null
            ? allSeats[0].seatSprite.sortingLayerID
            : 0;

        for (int i = 0; i < allSeats.Count; i++)
        {
            var seat = allSeats[i];
            if (!seat) continue;
            int baseOrder = i * TicketSortStride;
            ForceSeatSorting(seat, layerId, baseOrder);
        }
    }

    void ForceSeatSorting(Host_VanSeat seat, int layerId, int baseOrder)
    {
        if (seat.seatSprite)
        {
            seat.seatSprite.sortingLayerID = layerId;
            seat.seatSprite.sortingOrder = baseOrder + 0;
        }

        if (seat.starSprite)
        {
            seat.starSprite.sortingLayerID = layerId;
            seat.starSprite.sortingOrder = baseOrder + 1;
        }

        if (seat.costText)
        {
            seat.costText.sortingLayerID = layerId;
            seat.costText.sortingOrder = baseOrder + 2;
        }

        if (seat.seatAvatarRoot)
        {
            var c = seat.seatAvatarRoot.GetComponent<Canvas>();
            if (c)
            {
                c.overrideSorting = true;
                c.sortingLayerID = layerId;
                c.sortingOrder = baseOrder + 3;
            }
        }
    }

    void BringSeatToFront(Host_VanSeat seat)
    {
        if (!seat) return;

        int layerId = seat.seatSprite ? seat.seatSprite.sortingLayerID : 0;

        int topBase = (allSeats.Count * TicketSortStride);

        ForceSeatSorting(seat, layerId, topBase);
    }

    private void SetTicketDrawOrder()
    {
        foreach (var seat in allSeats)
        {
            int positionIndex = seat.transform.GetSiblingIndex();
            seat.seatSprite.sortingOrder = positionIndex;
            seat.starSprite.sortingOrder = positionIndex + 1;
            seat.costText.sortingOrder = positionIndex + 2;
            seat.seatAvatarRoot.GetComponent<Canvas>().sortingOrder = positionIndex + 3;
        }
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTestEscape)}");

        float playersStars;
        Frame f = null;

        if (QuantumHelper.CurrentGame != null)
        {
            f = QuantumHelper.LatestVerifiedFrame;

            if (!f.TryGetCurrentGameState(out TimedStateSettings stateSettings))
                return false;

            if (stateSettings.state != TrashHeistGameState.HeistPlayback)
                return false;

            if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
                return false;


            //get players star count
            playersStars = omSysData.GetLevelObjectivesForPlayer(interactingAnimal.Player);
        }
        else
        {
            playersStars = 10;
        }

        //see if you can afford a seat
        foreach (var seat in allSeats)
        {
            if (!seat.isSeatTaken)
            {
                //get current van seat requirement
                float currentSeatCost = seat.costOfSeat;

                //if star count is equal or greater allow them in
                if (playersStars >= currentSeatCost)
                {
                    if (QuantumHelper.CurrentGame != null && f != null)
                        TaskRoutine.Start(HandlePlayerEscape(f, interactingAnimal));

                    //change base color to Red
                    foreach (SpriteRenderer spriteRenderer in vanUndersideHightlight_Sprites)
                    {
                        if (spriteRenderer == null)
                            continue;

                        Color spritesOriginalColor = vanUndersideHighlight_OriginalColor[spriteRenderer];
                        float brightness = spriteRenderer.color.grayscale;
                        Color yellowColor = new Color(brightness * 1.1f, brightness * 0.95f, brightness * 0.2f, spritesOriginalColor.a);
                        StartCoroutine(TemporarilyChangeHighlightColor(spriteRenderer, yellowColor, 2));
                    }
                    return true;
                }
            }
        }

        //push away if not enough stars
        //change base color to Red
        foreach (SpriteRenderer spriteRenderer in vanUndersideHightlight_Sprites)
        {
            if (spriteRenderer == null)
                continue;

            Color spritesOriginalColor = vanUndersideHighlight_OriginalColor[spriteRenderer];
            float brightness = spriteRenderer.color.grayscale;
            Color redColor = new Color(brightness, 0f, 0f, spritesOriginalColor.a);
            StartCoroutine(TemporarilyChangeHighlightColor(spriteRenderer, redColor, 1.5f));
        }

        Vector3 pushDir = (interactingAnimal.transform.position - transform.position).normalized;
        float pushForce = 2500f;
        interactingAnimal.Rigidbody.AddForce(pushDir * pushForce, ForceMode.Impulse);
        StartCoroutine(OpenAndCloseUIPopUp(interactingAnimal));

        return false;
    }

    private IEnumerator TemporarilyChangeHighlightColor(SpriteRenderer spriteRenderer, Color newColor, float durationOfChange)
    {
        spriteRenderer.color = newColor;
        yield return new WaitForSeconds(durationOfChange);
        spriteRenderer.color = vanUndersideHighlight_OriginalColor[spriteRenderer];
    }

    private IEnumerator OpenAndCloseUIPopUp(Host_SpawnedAnimal interactingAnimal)
    {
        Host_PlayerListController.Instance.TryGetOpenPlayerSpeechBubble(interactingAnimal.Player);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Hurt);
        yield return new WaitForSeconds(3f);
        Host_PlayerListController.Instance.TryGetClosePlayerSpeechBubble(interactingAnimal.Player);
    }

    [Button("Show Stars"), FoldoutGroup("Debug Functions")]
    public void ShowStars()
    {
        starHolder.DOScale(Vector3.one, starScaleTime).SetEase(starScaleEase);

        foreach (var star in allStars)
            star.starVisual.DOScale(Vector3.one, starScaleTime).SetEase(starScaleEase);
    }


    [Button("Hide Stars"), FoldoutGroup("Debug Functions")]
    public void HideStars()
    {
        starHolder.DOScale(Vector3.zero, starScaleTime).SetEase(starScaleEase);

        foreach (var star in allStars)
            star.starVisual.DOScale(Vector3.zero, starScaleTime).SetEase(starScaleEase);
    }

    [Button("Show Seats")]
    public void ShowAvailableSeats()
    {
        UpdateTicketSortOrder();
        AnimateSeatAtIndex(0);
    }

    private void AnimateSeatAtIndex(int index)
    {
        if (index >= allSeats.Count) return;

        var seat = allSeats[index];
        if (!seat) { AnimateSeatAtIndex(index + 1); return; }

        //normalize baseline first
        UpdateTicketSortOrder();

        //ensure the one thats about to grow is on top
        BringSeatToFront(seat);

        Transform t = seat.transform;
        DOTween.Kill(t);

        Sequence seq = DOTween.Sequence();
        seq.Append(t.DOScale(Vector3.one * overscaleAmountForSeats, starScaleTime).SetEase(starScaleEase));
        seq.AppendInterval(holdDurationAtOverscale);
        seq.Append(t.DOScale(Vector3.one, starScaleTime * 0.5f).SetEase(Ease.InOutQuad));
        seq.OnComplete(() =>
        {
            //put everything back to the clean baseline then move on
            UpdateTicketSortOrder();
            AnimateSeatAtIndex(index + 1);
        });
    }

    public void HideSeats()
    {
        print("scaling seats down");

        foreach (var seat in allSeats)
            seat.transform.DOScale(Vector3.zero, starScaleTime).SetEase(starScaleEase);
    }

    private IEnumerator HandlePlayerEscape(Frame f, Host_SpawnedAnimal interactingAnimal)
    {
        interactingAnimal.SetEscaping(true);

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        TrashHeistAudioController.Instance.PlayAudio("PLAYEREXIT", 0, 1f);

        //end this interacting player's playback
        interactingAnimal.Rigidbody.linearVelocity = Vector3.zero;
        
        ////shoot star at player and wait for it to reach them
        //if (TryGetNextAvailableStar(out Host_WorldStar star))
        //{
        //    star.MoveToObject(interactingAnimal.gameObject);
        //    yield return new WaitForSeconds(star.ParabolaTime);
        //}

        //mark seat visually taken on icon
        MarkSeatTaken(interactingAnimal);

        TrashHeistCommandDispatcher.SendPlayerEscapedCommand(interactingAnimal.Player);

        Host_MissionResultsTracker.Instance?.Add(interactingAnimal.Player, ScoreType.Escaped, 1);

        yield return new WaitForSeconds(preShrinkPlayerDelay);

        //shrink player
        interactingAnimal.transform.DOScale(Vector3.zero, timeToScalePlayer).SetEase(scaleDownPlayerEase).OnComplete(() => DeletePlayerAndSendEscapeCommand(interactingAnimal));
    }

    private void MarkSeatTaken(Host_SpawnedAnimal escapingAnimal)
    {
        var player = escapingAnimal.Player;
        var playerClass = escapingAnimal.AnimalClass;

        if (seatByPlayer.TryGetValue(player, out var existing))
        {
            existing.SetSeatTaken(player, playerClass);
            return;
        }

        foreach (var seat in allSeats)
        {
            if (!seat.isSeatTaken)
            {
                seat.SetSeatTaken(player, playerClass);
                seatByPlayer[player] = seat;
                return;
            }
        }
    }

    public void InvokeVanEnterSequence(int currentRound)
    {
        //Host_RewardsController rewardController = FindFirstObjectByType<Host_RewardsController>();
        UpdateVanSeats();
        HideSeats();
        //if (rewardController != null)
        //    rewardController.StartEscapeSequence(1);
    }

    public void MoveVanIntoPosition(bool entering, float duration)
    {
        Ease easeToUse = Ease.Linear;
        List<Transform> pathToUse = new List<Transform>();
        if (entering)
        {
            pathToUse = vanEnterPath;
            easeToUse = Ease.InOutCubic;
        }
        else
        {
            pathToUse = vanExitPath;
            easeToUse = Ease.InOutQuint;

        }

        Vector3[] positionsInPath = new Vector3[pathToUse.Count];
        for (int i = 0; i < pathToUse.Count; i++)
            positionsInPath[i] = pathToUse[i].position;

        vanModelToMoveOnPath.DOPath(positionsInPath, duration, PathType.CatmullRom, PathMode.Full3D).SetLookAt(0.25f, Vector3.right).SetEase(easeToUse);
    }

    public void DeletePlayerAndSendEscapeCommand(Host_SpawnedAnimal interactingAnimal)
    {
        PlayerRef player = interactingAnimal.Player;

        // Advance the round ONLY if this animal is the active-turn actor.
        if (interactingAnimal.IsActiveTurnActor)
            interactingAnimal.TrySignalTurnComplete();

        //delete that player
        if (!Host_AnimalSpawner.Instance.TryDestroyAnimalForPlayer(player))
        {
            LogError($"Could not destroy animal for player {player}");
            return;
        }
        
        Host_CameraController.Instance.GoToDefaultCamera();

        //if (interactingAnimal.realtimePlayback)
        //    TrashHeistCommandDispatcher.SendTurnPlaybackCompleteCommand();
    }

    private bool TryGetNextAvailableStar(out Host_WorldStar star)
    {
        star = null;

        if (usedStars.Count >= allStars.Count)
            return false;
        
        List<Host_WorldStar> unusedStars = allStars.Except(usedStars).ToList();

        if (unusedStars.Count <= 0)
            return false;
        
        int rand = Random.Range(0, unusedStars.Count);
        star = unusedStars[rand];
        
        usedStars.Add(star);
        
        return true;
    }
}
