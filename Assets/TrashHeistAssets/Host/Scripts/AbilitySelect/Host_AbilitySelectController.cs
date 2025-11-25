using System.Collections.Generic;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine.UI;
using TMPro;
using System;

public class Host_AbilitySelectController : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")]

    //[SerializeField]
    //private Image abilityImage;

    //[SerializeField]
    //private TextMeshProUGUI abilityName;

    // dedicated triple-slot UI
    [SerializeField] private Image[] optionImages = new Image[3];
    [SerializeField] private TextMeshProUGUI[] optionNames = new TextMeshProUGUI[3];

    [Title("Preview")]

    #endregion
    #region Unity Methods

    protected void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
        QuantumEvent.Subscribe<EventOnShowAbilityOptions>(this, Quantum_OnShowAbilityOptions);
        //QuantumEvent.Subscribe<EventOnPlayerAbilityChanged>(this, Quantum_OnPlayerAbilityChanged);
    }


    protected void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        if (callback.newState == TrashHeistGameState.DecideAbility)
        {
            Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.AbilitySelect);
        }

    }

    private void Quantum_OnShowAbilityOptions(EventOnShowAbilityOptions callback)
    {
        var opts = new Ability[] { callback.option1, callback.option2, callback.option3 };

        // wired the 3-slot UI, fill it
        for (int i = 0; i < optionImages.Length && i < opts.Length; i++)
        {
            if (opts[i] == null) continue;
            //if (QuantumUnityDB.TryGetGlobalAsset(opts[i].abilityName))
            //    continue;

            if (optionImages[i]) optionImages[i].sprite = opts[i].abilityIcon;
            if (optionNames != null && i < optionNames.Length && optionNames[i]) optionNames[i].text = opts[i].abilityName;
        }
    }

    #endregion
    #region Core Methods



    #endregion
    #region Helpers


    #endregion
}
