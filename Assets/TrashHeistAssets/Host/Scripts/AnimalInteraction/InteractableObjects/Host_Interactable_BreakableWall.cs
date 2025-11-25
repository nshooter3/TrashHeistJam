// Created by: Jacob Maxwell

using UnityEngine;
using Quantum;
using Sirenix.OdinInspector;
using Devhouse.Tools.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sirenix.Utilities;
using Unity.VisualScripting.Dependencies.NCalc;
using UnityEngine.Rendering.Universal;
using DG.Tweening;

public class Host_Interactable_BreakableWall : Host_BaseInteractableObject
{
    # region Variables

    [SerializeField, FoldoutGroup("Settings")] private float breakForce;
    [SerializeField, FoldoutGroup("Settings")] private float breakForceDelta;
    [SerializeField, FoldoutGroup("Settings")] private int numberOfHitsToBreak;
    [SerializeField, FoldoutGroup("Settings")] private int currentHits;
    [SerializeField, FoldoutGroup("Settings")] private float timeToDestroy;
    
    [SerializeField, FoldoutGroup("References")] private GameObject wallPiecesParent;
    [SerializeField, FoldoutGroup("References")] private List<GameObject> wallPieces;
    [SerializeField, FoldoutGroup("References")] private List<Transform> wallPiecesTransforms;
    [SerializeField, FoldoutGroup("References")] private List<Rigidbody> wallPieceRBs;
    [SerializeField, FoldoutGroup("References")] private GameObject explosionOriginFront;
    [SerializeField, FoldoutGroup("References")] private GameObject explosionOriginBack;
    [SerializeField, FoldoutGroup("References")] private DecalProjector decalProjector;
    [SerializeField, FoldoutGroup("References")] private Material crackMat;
    
    [SerializeField, FoldoutGroup("CloneSpecific")] private GameObject playerClonePrefab;
    [SerializeField, FoldoutGroup("CloneSpecific")] private int numberOfClones = 3;
    private List<GameObject> clonesGenerated;
    private bool isDestroyed;

    # endregion Variables

    void Awake()
    {
        if (!wallPiecesParent) wallPiecesParent = GameObject.Find("BreakablePieces");
        if (!explosionOriginFront) explosionOriginFront = GameObject.Find("ExplosionOriginFront");
        if (!explosionOriginBack) explosionOriginBack = GameObject.Find("ExplosionOriginBack");
        if (!decalProjector) decalProjector = GameObject.Find("DecalProjector").GetComponent<DecalProjector>();
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!crackMat) crackMat = decalProjector.material;
        crackMat.SetFloat("_CracksProgression", .75f);

        var transforms = wallPiecesParent.GetComponentsInChildren<Transform>();
        foreach (var pieceTransform in transforms)
        {
            wallPieces.Add(pieceTransform.gameObject);
            wallPiecesTransforms.Add(pieceTransform);
        }
        
        // remove parent empty container object
        wallPieces.RemoveAt(0);
        wallPiecesTransforms.RemoveAt(0);
        
        foreach (var pieceTransform in wallPiecesTransforms)
        {
            wallPieceRBs.Add(pieceTransform.gameObject.GetComponent<Rigidbody>());
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType)) return false;
        if (!interactingAnimal) return false;
        
        // TODO: maybe needs Quantum logic here? Also currently fires twice (+0.5f is a dirty workaround)
        currentHits++;

        if (currentHits >= numberOfHitsToBreak)
        {
            LaunchPieces(interactingAnimal.transform);
        }
        else
        {
            UpdateWallCrackDecal();
        }
        
        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }
        
        return true;
    }
    
    public void LaunchPieces(Transform objectThatBrokeWall)
    {
        if (isDestroyed)
            return;

        isDestroyed = true;
        float distA = Vector3.Distance(explosionOriginFront.transform.position, objectThatBrokeWall.transform.position);
        float distB = Vector3.Distance(explosionOriginBack.transform.position, objectThatBrokeWall.transform.position);
        Vector3 explosionPoint = (distA > distB ? explosionOriginBack.transform.position : explosionOriginFront.transform.position);
        
        // Do breaking here
        foreach (var pieceTransform in wallPiecesTransforms)
        {
            var breakDirection = (pieceTransform.position - explosionPoint).normalized;
            var index = wallPiecesTransforms.IndexOf(pieceTransform);
            var rb = wallPieceRBs[index];
            var finalBreakForce = breakForce + UnityEngine.Random.Range(-breakForceDelta, breakForceDelta);
            
            rb.isKinematic = false;
            rb.AddForce(breakDirection * finalBreakForce, ForceMode.Impulse);
        }

        var boxes = gameObject.GetComponentsInChildren<BoxCollider>();
        foreach (var box in boxes)
        {
            box.enabled = false;
        }

        foreach (GameObject piece in wallPieces)
        {
            piece.transform.DOScale(0, 1f).SetEase(Ease.InBack).SetDelay(timeToDestroy)
            .OnComplete(()=>piece.SetActive(false));
        }
    }

    private void UpdateWallCrackDecal()
    {
        var crackIntensity = Math.Clamp((currentHits+1) * 0.25f, 0.75f, 1f);
        crackMat.SetFloat("_CracksProgression", crackIntensity);
        
        Log($"Value: {crackMat.GetFloat("_CracksProgression")}");
    }
}