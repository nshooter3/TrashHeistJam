using Quantum.Menu;

using UnityEngine;

using Sirenix.OdinInspector;

using TMPro;

public class Host_ErrorCatchPopupController : DevhouseBasicModal
{
    #region Variables

    [Title("UI References")]
    
    [SerializeField] 
    private TextMeshProUGUI titleText;
    
    [SerializeField] 
    private TextMeshProUGUI subtextText;

    [SerializeField] 
    private TextMeshProUGUI buttonText;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool shouldRestart;
    
    [Title("Singleton")]
    
    [ReadOnly]
    public static Host_ErrorCatchPopupController Instance;

    [SerializeField] 
    private bool useDDOL;

    #endregion
    #region Unity Methods

    private void Awake()
    {
        Singleton();
    }
    
    private void Singleton()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (useDDOL)
            DontDestroyOnLoad(gameObject);
    }

    #endregion
    #region Core Methods

    [Button("Show Popup")]
    public void ShowPopup(string title, string subtext, string button, bool instant, bool restartAfterPopup)
    {
        SetInfo(title, subtext, button);
        OpenModal(instant);
        
        shouldRestart = restartAfterPopup;
    }

    public void HidePopup(bool instant)
    {
        CloseModal(instant);
    }

    public void PopupButtonClicked()
    {
        if (shouldRestart)
        {
            Restart();
        }
        else
        {
            HidePopup(false);
        }

        shouldRestart = false;
    }

    #endregion
    #region Helpers

    private void SetInfo(string title, string subtext, string button)
    {
        titleText.text = title;
        subtextText.text = subtext;
        buttonText.text = button;
    }

    private void Restart()
    {
        var connection = FindFirstObjectByType<QuantumMenuConnectionBehaviourSDK>();

        if (connection != null && connection.Client != null)
            connection.Client.Disconnect();
            
        //ApplicationRestarter.Instance.RestartApplication();
    }

    #endregion
}
