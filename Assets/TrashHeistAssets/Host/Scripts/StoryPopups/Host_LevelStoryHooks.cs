using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;

public class Host_LevelStoryHooks : MonoBehaviour
{
    [Title("Sequences")]

    [SerializeField]
    private Host_StorySequence onLevelIntroPreview;

    [SerializeField] 
    private Host_StorySequence onLevelStart;

    [SerializeField] 
    private Host_StorySequence onLevelComplete;

    [FoldoutGroup("Singleton")] 
    public static Host_LevelStoryHooks Instance;

    private bool introPlayed;
    private bool startPlayed;
    private bool completePlayed;

    private void Awake()
    {
        Instance = this;
    }

    [Button, FoldoutGroup("Debug")]
    public IEnumerator TryPlayOnLevelIntroPreview()
    {
        if (introPlayed || onLevelIntroPreview == null) yield break;

        introPlayed = true;
        onLevelIntroPreview.Play();

        while (!onLevelIntroPreview.IsRunning) yield return null;
        while (onLevelIntroPreview.IsRunning) yield return null;
    }

    [Button, FoldoutGroup("Debug")]
    public IEnumerator TryPlayOnLevelStart()
    {
        if (startPlayed || onLevelStart == null) 
            yield break;

        startPlayed = true;
        onLevelStart.Play();

        while (!onLevelStart.IsRunning) 
            yield return null;

        while (onLevelStart.IsRunning) 
            yield return null;
    }

    [Button, FoldoutGroup("Debug")]
    public IEnumerator TryPlayOnLevelComplete()
    {
        if (completePlayed || onLevelComplete == null) 
            yield break;

        completePlayed = true;
        onLevelComplete.Play();

        while (!onLevelComplete.IsRunning) 
            yield return null;

        while (onLevelComplete.IsRunning) 
            yield return null;
    }

    [FoldoutGroup("Debug")]
    public void ResetForNewMission()
    {
        introPlayed = false;
        startPlayed = false;
        completePlayed = false;
    }
}
