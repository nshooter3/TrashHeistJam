using System.Collections;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Sirenix.OdinInspector;
using UnityEngine;
using DG.Tweening;
using Unity.AI.Navigation;

public class Host_SpawnedLevel : MonoBehaviour
{
    #region Variables
    
    [Title("Settings")]
        
    [SerializeField, FoldoutGroup("NavMesh")]
    private NavMeshSurface navMeshSurface;
    
    [SerializeField, FoldoutGroup("Story")]
    private Host_LevelStoryBeatTracker levelBeatTracker;
    
    [SerializeField]
    private List<Host_AnimalSpawnPoint> spawnPoints;
    
    [SerializeField, FoldoutGroup("Escape")]
    private Animator animator;
    
    [SerializeField, FoldoutGroup("Escape")]
    private string playEntranceState;
    
    [SerializeField, FoldoutGroup("Escape")]
    private string playExitState;

    [SerializeField, FoldoutGroup("Escape")]
    private GameObject breakawayRailing;

    [SerializeField, FoldoutGroup("Escape")]
    private GameObject barricadeBreak;

    [SerializeField, FoldoutGroup("Stars")]
    private Host_InteractableTestEscape escapeVan;

    [SerializeField, FoldoutGroup("Roof")]
    private List<MeshRenderer> fadeAwayRoofs;
    
    [SerializeField, FoldoutGroup("Roof")]
    private float timeToFadeRoof;

    // [SerializeField, ReadOnly, FoldoutGroup("Roof")]
    // private float startAlpha;

    [SerializeField, ReadOnly, FoldoutGroup("Roof")]
    private List<Material> tempRoofMaterials;

    [Title("Cinematics")]
    [SerializeField, FoldoutGroup("Cinematics"), Min(0f)]
    [LabelText("Mission Intro Lead-in (s)")]
    private float missionIntroLeadInSeconds = 2.25f;

    // Expose for read-only access
    public float MissionIntroLeadInSeconds => missionIntroLeadInSeconds;

    // Track the active level so other systems (like the cinematic) can query it
    [FoldoutGroup("Cinematics"), ReadOnly]
    public static Host_SpawnedLevel Active;

    private void OnEnable() { Active = this; }
    private void OnDisable() { if (Active == this) Active = null; }

    //QUERIES

    public List<Host_AnimalSpawnPoint> SpawnPoints => spawnPoints;

    #endregion

    #region Unity Methods
    private void Start()
    {
        escapeVan.UpdateVanSeats();
        escapeVan.HideStars();
        escapeVan.HideSeats();
        TaskRoutine.Start(TryBakeNavMesh);
    }

    #endregion

    #region Quantum Callbacks

    #endregion

    #region Core Methods

    [Button("Play Entrance"), FoldoutGroup("Debug Functions")]
    public virtual bool TryPlayEscapeSequenceEnter()
    {
        escapeVan.HideStars();
        TaskRoutine.Start(HandleEntrance);
        return true;
    }

    private IEnumerator HandleEntrance()
    {
        yield return new WaitForSecondsRealtime(1f);

        if (animator == null)
            escapeVan.MoveVanIntoPosition(true, escapeVan.EntranceTime);
        else
            animator.Play(playEntranceState);

        yield return new WaitForSeconds(escapeVan.EntranceTime/2);

        string[] vanEnters = { "VANENTER1", "VANENTER2", "VANENTER3" };
        string randomVanEnterSFX = vanEnters[Random.Range(0, vanEnters.Length)];
        TrashHeistAudioController.Instance.PlayAudio(randomVanEnterSFX, 0, 1f);

        //stars are depricated
        //yield return new WaitForSeconds(escapeVan.EntranceTime / 2);
        //escapeVan.ShowStars();
        yield return new WaitForSeconds(escapeVan.SeatDelay);
        escapeVan.ShowAvailableSeats();
    }

    [Button("Play Exit"), FoldoutGroup("Debug Functions")]
    public virtual bool TryPlayEscapeSequenceExit()
    {
        TaskRoutine.Start(HandleExit);
        
        return true;
    }
    
    private IEnumerator HandleExit()
    {
        yield return new WaitForSecondsRealtime(1f);

        escapeVan.HideStars();
        escapeVan.HideSeats();

        if (animator == null)
            escapeVan.MoveVanIntoPosition(false, escapeVan.EntranceTime);
        else
            animator.Play(playExitState);


        TrashHeistAudioController.Instance.PlayAudio("VANEXIT", 0, 1f);

        if (breakawayRailing != null)
        {
            if (breakawayRailing.TryGetComponent(out Animator animator))
            {
                animator.Play("BreakawayRailing");
            }
        }

        if (barricadeBreak != null)
        {
            if (barricadeBreak.TryGetComponent(out Animator animator))
            {
                animator.Play("BarricadeBreak");
            }
        }

        yield return null;
    }

    [Button("Reveal Interior"), FoldoutGroup("Debug Functions")]
    public virtual bool TryRevealInterior()
    {
        if (fadeAwayRoofs.Count <= 0)
            return false;
        
        SetUpRenderers();
        
        TaskRoutine.Start(FadeTo(1, 0));

        return true;
    }

    [Button("Hide Interior"), FoldoutGroup("Debug Functions")]
    public virtual bool TryHideInterior()
    {
        if (fadeAwayRoofs.Count <= 0)
            return false;
        
        SetUpRenderers();
        
        TaskRoutine.Start(FadeTo(0, 1));
        
        return true;
    }
    
    private IEnumerator TryBakeNavMesh()
    {
        yield return new WaitForEndOfFrame();
        
        if(navMeshSurface)
            navMeshSurface.BuildNavMesh();
    }

    public IEnumerator TryFinalBeat()
    {
        if(!levelBeatTracker)
            yield break;
        
        yield return TaskRoutine.Start(levelBeatTracker.TryCameraZoomOnFinalBeat).Await();
    }

    #endregion
    
    #region Helpers

    private void SetUpRenderers()
    {
        if (tempRoofMaterials.Count == fadeAwayRoofs.Count)
            return;
        
        tempRoofMaterials.Clear();
        
        foreach (MeshRenderer roof in fadeAwayRoofs)
        {
            Material instanceMaterial = new Material(roof.material);
            
            //startAlpha = instanceMaterial.color.a;
            
            roof.material = instanceMaterial;
            
            tempRoofMaterials.Add(instanceMaterial);
        }
    }

    private IEnumerator FadeTo(float startA, float endAlpha)
    {
        float timer = 0.0f;
        float alpha = startA;
            
        while (timer <= timeToFadeRoof)
        {
            foreach (Material mat in tempRoofMaterials)
            {
                alpha = Mathf.Lerp(startA, endAlpha, timer/timeToFadeRoof);
                
                //Color col = mat.color;
                //col.a = Mathf.Lerp(startAlpha, endAlpha, timer/timeToFadeRoof);
                //mat.color = col;
                
                if (mat.HasProperty("_Alpha_Transparency"))
                {
                    mat.SetFloat("_Alpha_Transparency", alpha);
                }
            }

            timer += Time.deltaTime;
            yield return null;
        }
        
        foreach (Material mat in tempRoofMaterials)
        {
            // Color col = mat.color;
            // col.a = endAlpha;
            // mat.color = col;
            
            if (mat.HasProperty("_Alpha_Transparency"))
            {
                mat.SetFloat("_Alpha_Transparency", endAlpha);
            }
        }
    }

    #endregion
}
