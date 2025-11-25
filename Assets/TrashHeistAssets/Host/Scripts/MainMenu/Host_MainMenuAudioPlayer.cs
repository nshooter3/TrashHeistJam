using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class Host_MainMenuAudioPlayer : MonoBehaviour
{
    public static Host_MainMenuAudioPlayer Instance;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioListener listener;
    private int initialSceneBuildIndex;
    private int sceneTransitionCount = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource.loop = true;
        if (!audioSource.isPlaying)
            audioSource.Play();

        initialSceneBuildIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Ignore if it's the same scene
        if (scene.buildIndex == initialSceneBuildIndex)
            return;

        sceneTransitionCount++;

        if (sceneTransitionCount >= 2)
        {
            audioSource.Stop();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            listener.enabled = false;
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }
}