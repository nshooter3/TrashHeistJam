using System;
using System.Collections;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Profiles.Color;
using DG.Tweening;
using Quantum;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;
using UnityEngine.UI;

public class Host_VanSeat : MonoBehaviour
{
    #region Variables
    [SerializeField]
    public Transform seatVisual;

    [SerializeField]
    private GameObject seatRippedTicket;

    [SerializeField, FoldoutGroup("Seat UI")]
    public bool isSeatTaken;

    [SerializeField, FoldoutGroup("Seat UI")]
    public GameObject seatAvatarRoot;

    [SerializeField, FoldoutGroup("Seat UI")]
    public SpriteRenderer seatSprite;

    [SerializeField, FoldoutGroup("Seat UI")]
    public SpriteRenderer starSprite;

    [SerializeField, FoldoutGroup("Seat UI")]
    private PlayerAvatar seatAvatar;

    [SerializeField, FoldoutGroup("Seat UI")]
    public TextMeshPro costText;

    [SerializeField, FoldoutGroup("Seat UI")]
    private GameObject costTextGO;

    [ReadOnly] 
    private Vector3 startScale;

    public int costOfSeat;
    #endregion

    #region Unity Methods

    private void Start()
    {
        //startScale = transform.localScale;
        costText.text = costOfSeat.ToString();
    }

    #endregion

    #region Core Methods
    
    [Button("Reset"), FoldoutGroup("Debug Functions")]
    public void ResetVanSeat()
    {
        //transform.localScale = startScale;
        SetSeatEmpty();
    }

    public void SetSeatEmpty()
    {
        isSeatTaken = false;
        if (seatVisual) seatVisual.gameObject.SetActive(true);

        // Hide avatar UI
        if (seatAvatar) seatAvatar.gameObject.SetActive(false);
        if (seatAvatarRoot) seatAvatarRoot.SetActive(false);
    }

    public void SetSeatTaken(PlayerRef player, AnimalClasses playerClass)
    {
        isSeatTaken = true;

        // Hide empty circle, show avatar
        //if (starVisual) starVisual.gameObject.SetActive(false);
        if (seatSprite)
        {
            seatSprite.color.Alpha(0.7f);
        }
        if (costTextGO)
        {
            costTextGO.SetActive(false);
        }
        if (seatAvatarRoot)
        {
            seatAvatarRoot.SetActive(true);
        }
        if (seatRippedTicket)
        {
            seatRippedTicket.SetActive(true);
        }
        if (seatVisual)
        {
            seatVisual.gameObject.SetActive(false);
        }
        if (!seatAvatar) return;

        seatAvatar.gameObject.SetActive(true);

        // Fill name, face, color using existing PlayerAvatar API
        seatAvatar.AssignPlayer(player);                         // sets nickname text
        seatAvatar.MatchAvatarIconToClass(playerClass);          // sets class face sprite
        seatAvatar.SwitchToDefaultAvatar(true);                  // ensures face 
        seatAvatar.MatchAvatarColorToAssignedPlayer();           // tints to player color
    }

    #endregion

    #region Helpers

    #endregion
}
