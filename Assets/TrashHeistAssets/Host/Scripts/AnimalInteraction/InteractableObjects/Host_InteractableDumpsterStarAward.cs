using System;
using Devhouse.Tools.Extensions;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Logging;
using System.Collections;
using UnityEngine.Rendering.Universal;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine.UIElements;
using SomethingSpecial.TrashHeist;
using TMPro;
using DG.Tweening;

public class Host_InteractableDumpsterStarAward : MonoBehaviour
{
    #region Variables
    
    [Title("Objective Specific")]

    [SerializeField]
    private int starValue = 10;

    [SerializeField]
    private GameObject starPrefab;

    [SerializeField, FoldoutGroup("Time Scale")]
    [Range(0.01f, 1f)] private float minTimeScale = 0.1f; 

    [SerializeField, FoldoutGroup("Time Scale")]
    private float slowDuration = 3f;

    [SerializeField, FoldoutGroup("Time Scale")]
    private float transitionTime = 0.05f; 

    [SerializeField, FoldoutGroup("Animation")]
    private GameObject animatorToUse;

    [SerializeField, FoldoutGroup("Animation")]
    private string animationClipToPlay;

    [SerializeField, FoldoutGroup("Material Change")]
    private Material goldMaterial;

    [SerializeField, FoldoutGroup("Material Change")]
    private Material regularMaterial;

    [SerializeField, FoldoutGroup("Material Change")]
    private GameObject dumpsterModel;

    [SerializeField]
    private GameObject heistItemText;

    [SerializeField]
    private GameObject[] awardZoneRadiusVFX;

    [Title("Award Filter")]

    [SerializeField]
    private UnityEngine.LayerMask playerMask;

    [SerializeField]
    private float awardRadius = 4f;

    [SerializeField] 
    private float hideAfterLastStarDelay = 0.25f;

    [Header("Debug")]

    [SerializeField]
    private bool debugShowRadius = true;

    [SerializeField]
    private bool debugAlways = false;

    [SerializeField]
    private float debugYOffset = 0.15f;

    [SerializeField]
    private Color debugColor = Color.yellow;

    [SerializeField]
    private bool debugFilled = false;

    private Tweener heistFadeTween;

    private Tweener heistScaleTween;

    #endregion
    #region Unity Methods

    #endregion
    #region Quantum Callbacks


    #endregion
    #region Core Methods

    public void AwardStars()
    {
        AnimateStars(FindAllAnimalsInRange());
    }

    private GameObject[] FindAllAnimalsInRange()
    {
        List<GameObject> animalsInAwardZone = new List<GameObject>();

        var hits = Physics.OverlapSphere(transform.position, awardRadius, playerMask, QueryTriggerInteraction.Collide);
        foreach (var hit in hits)
        {
            var animal = hit.GetComponentInParent<Host_SpawnedAnimal>();
            if (!animal) continue;

            animalsInAwardZone.Add(animal.gameObject);
        }

        return animalsInAwardZone.ToArray();
    }

    private void AnimateStars(GameObject[] animalsInZone)
    {
        if (animalsInZone.Count() > 0)
        {
            Host_AnimalSpawner.Instance?.FadePlayerNames(false);

            ShowHeistUnlocked();

            //plays sparkly vfx
            TryInstantiateVFX(starPrefab.GetComponent<Host_InteractableTestObjective>().starsVFX);

            //plays star sfx and a musical fanfare
            StartCoroutine(PlaySFXThenFanfare());

            SlowTime(() =>
            {
                foreach (GameObject animal in animalsInZone)
                {
                    Host_SpawnedAnimal animalLogic = animal.GetComponent<Host_SpawnedAnimal>();
                    var newStarToAward = Instantiate(starPrefab, transform.position, Quaternion.identity);
                    Host_WorldStar newStarLogic = newStarToAward.GetComponentInChildren<Host_WorldStar>();

                    animalLogic.SetInStarAnimation(true);
                    StartCoroutine(StarObjectiveAnimation(animalLogic, newStarLogic, newStarToAward));

                    //network events to track stars earned
                    if (QuantumHelper.CurrentGame != null)
                    {
                        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(animalLogic.Player, starValue, false, true, true);
                        Host_MissionResultsTracker.Instance?.MarkHeistFirstCollector(animalLogic.Player);
                    }
                }
            });
        }
        else
        {
            HideHeistUnlocked();
        }

        if (animatorToUse)
        {
            //plays animation of dumpster shaking while it spills out trash
            animatorToUse.GetComponent<Animator>().Play(animationClipToPlay);
        }

        //disable glowy ring TODO: make particles stop emitting and make non particles fade out
        foreach (var item in awardZoneRadiusVFX)
            item.SetActive(false);

        // change material from golden to regular
        Renderer[] renderers = dumpsterModel.GetComponentsInChildren<Renderer>();
        foreach (var renderer in renderers)
        {
            var materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = regularMaterial;
            }
            renderer.materials = materials;
        }
    }

    private IEnumerator PlaySFXThenFanfare()
    {
        TrashHeistAudioController.Instance.PlayAudio("COLLECTSTAR", 0, 1f);
        yield return new WaitForSecondsRealtime(1f);
        yield return TrashHeistBackgroundAudio.Instance.PauseBackgroundAndPlayOneShot("COLLECTSTAR2", 6f);
    }

    private IEnumerator StarObjectiveAnimation(Host_SpawnedAnimal animalToAward, Host_WorldStar star, GameObject newStarToAward)
    {
        if (animalToAward == null)
        {
            Debug.LogWarning("StarObjectiveAnimation aborted. animalToAward was null.");
            yield break;
        }
        if (star == null)
        {
            Debug.LogWarning("StarObjectiveAnimation aborted. star was null.");
            yield break;
        }

        print("Starting position: " + star.starVisual.transform.position + " ending position: " + animalToAward.gameObject.transform.position);
        star.MoveToObject(animalToAward.gameObject);
        yield return new WaitForSeconds(star.ParabolaTime);

        animalToAward.SetInStarAnimation(false);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(animalToAward.Player, EmotionType.Happy);

        Destroy(newStarToAward);

        TaskRoutine.Delay(hideAfterLastStarDelay, () => HideHeistUnlocked(), realtime: true);
    }

    private void SlowTime(Action onSlowComplete = null)
    {
        float ogTimeScale = Time.timeScale;

        Host_GameSceneController.Instance.TrySlowTime(
            minTimeScale,
            ogTimeScale,
            transitionTime,
            slowDuration,
            () =>
            {
                onSlowComplete?.Invoke(); // callback when slow motion ends
            }
        );
    }

    void TryInstantiateVFX(GameObject vfx)
    {
        if (vfx != null)
            Instantiate(vfx, transform.position, Quaternion.identity);
    }

    private void ShowHeistUnlocked()
    {
        if (!heistItemText) return;

        heistItemText.gameObject.SetActive(true);
    }

    private void HideHeistUnlocked()
    {
        if (!heistItemText) return;

        if (heistItemText) 
            heistItemText.gameObject.SetActive(false);

        Host_AnimalSpawner.Instance?.FadePlayerNames(true);
    }

    #endregion
    #region Helpers
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (debugShowRadius && debugAlways) DrawRadiusGizmo();
    }
    private void OnDrawGizmosSelected()
    {
        if (debugShowRadius && !debugAlways) DrawRadiusGizmo();
    }

    private void DrawRadiusGizmo()
    {
        var pos = transform.position + Vector3.up * debugYOffset;

        // Handles gives you a proper 2D disc in 3D space.
        UnityEditor.Handles.color = debugColor;
        UnityEditor.Handles.DrawWireDisc(pos, Vector3.up, awardRadius);

        if (debugFilled)
        {
            var fill = debugColor; fill.a = Mathf.Clamp01(debugColor.a * 0.2f);
            UnityEditor.Handles.color = fill;
            UnityEditor.Handles.DrawSolidDisc(pos, Vector3.up, awardRadius);
        }

        // Optional: a label with the radius
        var labelCol = Color.white; labelCol.a = 0.9f;
        var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel) { normal = { textColor = labelCol } };
        UnityEditor.Handles.Label(pos + Vector3.up * 0.25f, $"R = {awardRadius:0.##}", style);
    }
#endif
    #endregion
}