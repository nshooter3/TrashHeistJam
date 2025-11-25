using UnityEngine;
using UnityEngine.Events;

public class KeyAction : MonoBehaviour
{
    #region Variables
    
    public KeyCode key = KeyCode.Return;
    
    public UnityEvent OnKeyPressed;

    #endregion
    #region Unity Methods

    private void Update()
    {
        if (Input.GetKeyDown(key))
        {
            OnKeyPressed?.Invoke();
        }
    }

    #endregion
    #region Core Methods

    

    #endregion
    #region Helpers

    

    #endregion
}
