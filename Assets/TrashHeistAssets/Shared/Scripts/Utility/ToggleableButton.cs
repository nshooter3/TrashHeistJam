//Created by: Cayden Chancey

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using Sirenix.OdinInspector;

public class ToggleableButton : MonoBehaviour
{
    #region Data Structures
    #endregion
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private bool startToggledOn;
    
    [SerializeField] 
    private Button thisButton;
    
    [SerializeField] 
    private GameObject onIcon;
    
    [SerializeField] 
    private GameObject offIcon;
    
    //-----------------------------------------------

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool isOn;
    
    //-----------------------------------------------
    
    [Title("Events")]
    
    public UnityEvent OnToggleOn;
    public UnityEvent OnToggleOff;
    
    #endregion
    #region Unity Methods

    private void Awake()
    {
        isOn = startToggledOn;
    }

    private void OnEnable()
    {
        thisButton.onClick.AddListener(ToggleButton);
    }

    private void OnDisable()
    {
        thisButton.onClick.RemoveListener(ToggleButton);
    }

    #endregion
    #region Core Methods

    public void ToggleButton()
    {
        isOn = !isOn;

        if (isOn)
        {
            offIcon.SetActive(false);
            onIcon.SetActive(true);
            OnToggleOn?.Invoke();
        }
        else
        {
            onIcon.SetActive(false);
            offIcon.SetActive(true);
            OnToggleOff?.Invoke();
        }
    }

    public void Reset()
    {
        isOn = startToggledOn;
        
        if (isOn)
        {
            offIcon.SetActive(false);
            onIcon.SetActive(true);
        }
        else
        {
            onIcon.SetActive(false);
            offIcon.SetActive(true);
        }
    }

    #endregion
    #region Helpers
    #endregion
    #region Debug
    #endregion
}
