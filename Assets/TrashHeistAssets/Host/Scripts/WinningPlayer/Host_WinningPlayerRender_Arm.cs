using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Sirenix.OdinInspector;

using DG.Tweening;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Devhouse.Tools.Profiles.Color;
using Quantum;
using TMPro;

public class Host_WinningPlayerRender_Arm : DevhouseMonoBehaviour
{
    #region Variables

    [SerializeField, FoldoutGroup("Movement")]
    private bool doXZMovementSeparately;
    
    [SerializeField, FoldoutGroup("Movement")]
    private bool startsAtCenter;
    
    
    [SerializeField, FoldoutGroup("Movement/Center")]
    private Transform areaCenter; 
    
    [SerializeField, FoldoutGroup("Movement/Center")]
    private float centerMoveTime;
    
    [SerializeField, FoldoutGroup("Movement/Center")]
    private Ease centerMoveEase;
    
    
    [HideIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/XZ")]
    private float xzMoveTime;
    
    [HideIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/XZ")]
    private Ease xzMoveEase;
        

    [ShowIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/X")]
    private float xMoveTime;
    
    [ShowIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/X")]
    private Ease xMoveEase;
    
    
    [ShowIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/Z")]
    private float zMoveTime;
    
    [ShowIf("doXZMovementSeparately"), SerializeField, FoldoutGroup("Movement/Z")]
    private Ease zMoveEase;
    
    
    [SerializeField, FoldoutGroup("Movement/Y")]
    private float yMoveTime;
    
    [SerializeField, FoldoutGroup("Movement/Y")]
    private Ease yMoveEase;
    
    
    [SerializeField, FoldoutGroup("Movement/Flick")]
    private Vector3 flickForce;
    
    [SerializeField, FoldoutGroup("Movement/Flick")]
    private float destroyFlickedPlayerDelay;


    [SerializeField, FoldoutGroup("Animation")]
    private Animator armAnimator;
    
    [SerializeField, FoldoutGroup("Animation/Close")]
    private string closeTriggerName;

    [SerializeField, FoldoutGroup("Animation/Close")]
    private float postCloseDelay;

    [SerializeField, FoldoutGroup("Animation/Flick")]
    private string flickTriggerName;

    [SerializeField, FoldoutGroup("Animation/Flick")]
    private float preFlickDelay;
    
    [SerializeField, FoldoutGroup("Animation/Flick")]
    private float postFlickDelay;


    [SerializeField, FoldoutGroup("UI")] 
    private TextMeshPro playerPositionText;

    [SerializeField, FoldoutGroup("UI")] 
    private float positionColorDarkenAmount;
    
    [SerializeField, FoldoutGroup("UI")] 
    private TextMeshPro playerNameText;
    
    [SerializeField, FoldoutGroup("UI")] 
    private float timeToFadeText;
    
    
    [SerializeField, FoldoutGroup("Audio")]
    private List<THAudioSO> flickSounds;

    [SerializeField, FoldoutGroup("Audio")]
    private THAudioSO pickupSound;
    
    //--- PREVIEW ---

    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private bool moving;
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private Vector3 centerPos;
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private Host_WinningPlayerRender_PlayerHolder currentHeldPlayer;

    #endregion
    #region Unity Methods

    private void Start()
    {
        centerPos = startsAtCenter ? transform.position : areaCenter.position;
    }

    #endregion
    #region Core Methods
    
    public IEnumerator GrabObjectAndMoveToCenter(GameObject obj, float xzMoveTimeOverride, float yMoveTimeOverride, float centerMoveTimeOverride)
    {
        Log($"Trying to grab object \"{obj.name}\" and move to center");
        
        yield return TaskRoutine.Start(MoveArmToObject(obj, xzMoveTimeOverride, yMoveTimeOverride)).Await();
        TriggerClose();
        yield return TaskRoutine.Start(MoveArmToCenter(centerMoveTimeOverride)).Await();
    }
    
    public IEnumerator GrabPlayerAndMoveToCenter(Host_WinningPlayerRender_PlayerHolder player, float xzMoveTimeOverride, float yMoveTimeOverride, float centerMoveTimeOverride)
    {
        Log($"Trying to grab player {player.MyPlayer} ({QuantumHelper.GetPlayerNickname(player.MyPlayer)}) and move to center");
        
        player.StopPatrol();
        
        Log($"Stopped player patrol");
        
        //player is standing still idling
        
        yield return TaskRoutine.Start(MoveArmToObject(player.gameObject, xzMoveTimeOverride, yMoveTimeOverride)).Await();
        
        Log($"Moved arm to player");
        
        //fingers are around player animal
        TrashHeistAudioController.Instance.PlayAudio(pickupSound, 0f, 1f);
        
        yield return TaskRoutine.Start(AttachPlayerToHand(player)).Await();
        
        player.MyAnimal.PlayPickUpAnimation();
        
        //player is attached to hand
        
        yield return TaskRoutine.Start(MoveArmToCenter(centerMoveTimeOverride)).Await();
        
        Log($"Arm returned to center with animal");
        
        //player is lifted by hand and in center of area
    }

    public IEnumerator AttachPlayerToHand(Host_WinningPlayerRender_PlayerHolder player)
    {
        player.SetNewParent(transform);
        
        currentHeldPlayer = player;
        
        //turn off player name
        player.MyAnimal.FadeName(false);

        ColorTextsToPlayer(player.MyPlayer);
        
        //turn on hand version of player name and position
        playerNameText.text = QuantumHelper.GetPlayerNickname(player.MyPlayer);
        playerPositionText.text = player.MyScorePosition + GetPositionPostfix(player.MyScorePosition);
        
        SetPositionAndName(true);
        
        TriggerClose();
        
        yield return new WaitForSeconds(postCloseDelay);
        
        Log($"Player animal parented to arm");
    }

    public IEnumerator FlickAwayPlayerInHand()
    {
        if (currentHeldPlayer == null)
        {
            LogError($"Not currently holding a player, cannot flick");
        }
        
        //---------
        
        TrashHeistAudioController.Instance.PlayAudio(GetARandomFlickSound(), 0f, 1f);
        
        TriggerFlick();
        
        yield return new WaitForSeconds(preFlickDelay);

        currentHeldPlayer.MyRigidbody.isKinematic = false;
        currentHeldPlayer.MyRigidbody.AddForce(flickForce, ForceMode.Impulse);
        
        SetPositionAndName(false);
        
        yield return new WaitForSeconds(postFlickDelay);

        TaskRoutine.Start(DestroyThrownPlayer());
    }

    private IEnumerator DestroyThrownPlayer()
    {
        GameObject playerToDestroy = currentHeldPlayer.gameObject;
        currentHeldPlayer = null;
        
        yield return new WaitForSeconds(destroyFlickedPlayerDelay);
        
        Destroy(playerToDestroy);
    }

    private IEnumerator MoveArmToObject(GameObject obj, float xzMoveTimeOverride, float yMoveTimeOverride)
    {
        if (doXZMovementSeparately)
        {
            Log($"Moving arm on X axis");
            
            float targetX = obj.transform.position.x;

            moving = true;
            transform.DOMoveX(targetX, xMoveTime).SetEase(xMoveEase).OnComplete(() => moving = false);

            while (moving)
                yield return null;
            
            Log($"Moving arm on Z axis");

            float targetZ = obj.transform.position.z;

            moving = true;
            transform.DOMoveZ(targetZ, zMoveTime).SetEase(zMoveEase).OnComplete(() => moving = false);
        }
        else
        {
            Log($"Moving arm on XZ axis");
            
            Vector3 targetXZ = obj.transform.position;
            targetXZ.y = transform.position.y;

            moving = true;
            transform.DOMove(targetXZ, xzMoveTimeOverride).SetEase(xzMoveEase).OnComplete(() => moving = false);
        }

        while (moving)
            yield return null;
        
        Log($"Moving arm on Y axis");

        float targetY = obj.transform.position.y;
        
        moving = true;
        transform.DOMoveY(targetY, yMoveTimeOverride).SetEase(yMoveEase).OnComplete(() => moving = false);
        
        while(moving)
            yield return null;
        
        //done moving to object here
    }

    private IEnumerator MoveArmToCenter(float centerMoveTimeOverride)
    {
        Log($"Moving arm to center");
        
        moving = true;
        transform.DOMove(centerPos, centerMoveTimeOverride).SetEase(centerMoveEase).OnComplete(() => moving = false);
        
        while(moving)
            yield return null;
    }

    #endregion
    #region Helpers

    private void TriggerClose()
    {
        armAnimator.ResetTrigger(flickTriggerName);
        armAnimator.SetTrigger(closeTriggerName);
    }

    private void TriggerFlick()
    {
        armAnimator.ResetTrigger(closeTriggerName);
        armAnimator.SetTrigger(flickTriggerName);
    }

    private void ColorTextsToPlayer(PlayerRef player)
    {
        if (THColorPalette.TryGetDefaultTheme(out THColorPalette palette) && palette.TryGetPlayerColor(player, out SmartColor color))
        {
            Color originalColor = color.Color;
            Color adjustedColor = Color.Lerp(originalColor, Color.black, positionColorDarkenAmount);
            
            playerPositionText.color = adjustedColor;
            
            playerNameText.color = color.Color;
        }
    }

    private void SetPositionAndName(bool active)
    {
        playerPositionText.DOFade(active ? 1 : 0, timeToFadeText);
        playerNameText.DOFade(active ? 1 : 0, timeToFadeText);
    }

    private string GetPositionPostfix(int position)
    {
        switch (position)
        {
            case 1:
                return "st";
            case 2:
                return "nd";
            case 3:
                return "rd";
            default:
                return "th";
        }
    }

    private THAudioSO GetARandomFlickSound()
    {
        return flickSounds[UnityEngine.Random.Range(0, flickSounds.Count)];
    }

    #endregion
    #region Debug

    [Button("Grab Player")]
    private void GrabPlayer_Debug(Host_WinningPlayerRender_PlayerHolder player, float xzMoveTimeOverride, float yMoveTimeOverride, float centerMoveTimeOverride)
    {
        TaskRoutine.Start(GrabPlayerAndMoveToCenter(player, xzMoveTimeOverride, yMoveTimeOverride, centerMoveTimeOverride));
    }
    
    [Button("Flick Player")]
    private void FlickPlayer_Debug()
    {
        TaskRoutine.Start(FlickAwayPlayerInHand());
    }
    
    [Button("Grab Object")]
    private void GrabObject_Debug(GameObject obj, float xzMoveTimeOverride, float yMoveTimeOverride, float centerMoveTimeOverride)
    {
        TaskRoutine.Start(GrabObjectAndMoveToCenter(obj, xzMoveTimeOverride, yMoveTimeOverride, centerMoveTimeOverride));
    }

    [Button("Trigger Close")]
    private void TriggerClose_Debug()
    {
        TriggerClose();
    }
    
    [Button("Trigger Flick")]
    private void TriggerFlick_Debug()
    {
        TriggerFlick();
    }

    #endregion
}
