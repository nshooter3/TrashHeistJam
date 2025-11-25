using System;
using Devhouse.Tools.DataStructures;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class Host_TurnCounterPart : MonoBehaviour
{
    public enum TurnCounterPartType
    {
        One = 1,
        Two = 2,
        End = 10
    }

    #region Variables

    [SerializeField]
    private Image myImage;
    
    [SerializeField]
    private Image fillImage;

    [SerializeField] 
    private float timeToFill;
    
    [SerializeField]
    private Ease fillEase;
    
    [SerializeField]
    private SerializedDictionary<TurnCounterPartType, Sprite> typeToSprite;

    [SerializeField, ReadOnly] 
    private TurnCounterPartType myType;

    #endregion
    #region Unity Methods

    #endregion
    #region Core Methods

    [Button("Set Initial Visuals"), FoldoutGroup("Debug Functions")]
    public void SetInitialVisuals(bool even, bool isEnd = false)
    {
        if (isEnd)
        {
            myType = TurnCounterPartType.End;
            MatchImageToType();
            return;
        }
        
        myType = even ? TurnCounterPartType.Two : TurnCounterPartType.One;
        
        MatchImageToType();
    }

    [Button("Fill"), FoldoutGroup("Debug Functions")]
    public void Fill()
    {
        fillImage.DOFillAmount(1, timeToFill).SetEase(fillEase);
    }

    [Button("Unfill"), FoldoutGroup("Debug Functions")]
    public void Unfill()
    {
        fillImage.DOFillAmount(0, timeToFill).SetEase(fillEase);
    }

    #endregion
    #region Helpers

    private void MatchImageToType()
    {
        if (!typeToSprite.TryGetValue(myType, out Sprite sprite))
            return;
        
        myImage.sprite = sprite;
    }

    #endregion
}
