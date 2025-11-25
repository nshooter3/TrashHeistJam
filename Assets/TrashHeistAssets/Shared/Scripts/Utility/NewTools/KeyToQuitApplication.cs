using System;
using NUnit.Framework.Constraints;
using UnityEngine;

public class KeyToQuitApplication : MonoBehaviour
{
    #region Variables

    public KeyCode accessorKey = KeyCode.LeftControl;
    public KeyCode keyToQuit = KeyCode.Escape;

    public bool dontDestroyOnLoad = true;

    #endregion
    #region Unity Methods

    private void Awake()
    {
        if(dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (Input.GetKey(accessorKey))
        {
            if (Input.GetKeyDown(keyToQuit))
            {
                QuitApplication();
            }
        }
    }

    #endregion
    #region Core Methods

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion
    #region Helpers

    

    #endregion
}
