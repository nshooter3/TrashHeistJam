using System.Collections.Generic;
using Devhouse.Tools.Extensions;
using NUnit.Framework;
using Quantum.Physics2D;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;

public class DrawCircleWithLineRenderer : MonoBehaviour
{
    [SerializeField, ReadOnly]
    private bool showCircle;
    public bool followParent;
    public LineRenderer lineRenderer;
    public float circleRadius;
    public int circleSegments;
    private bool isFading;
    private Vector3 positionOfCircle;
    private Quaternion rotationOfCircle;
    public bool fillCircle;
    public float fillCircleYOffset;
    public GameObject circleFillObject;
    public Transform objectToFollow;
    public float fillCircleScaleFactorOffset;
    public Vector3 rotationOffset;

    [SerializeField]
    private Material originalRingMaterial;
    [SerializeField]
    private Material originalFillMaterial;
    private Material alteredRingMaterial;
    private Material alteredFillMaterial;
    private Material currentRingMaterial;
    private Material currentFillMaterial;

    [Header("Debug")]

    [SerializeField]
    private bool debugShowRadius = true;

    [SerializeField] 
    private bool debugAlways = true;

    [SerializeField]
    private Color debugColor = Color.white;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        positionOfCircle = lineRenderer.transform.position;
        rotationOfCircle = lineRenderer.transform.rotation;

        if(fillCircle)
            circleFillObject.transform.localScale = Vector3.one * circleRadius * fillCircleScaleFactorOffset;
    }

    // Update is called once per frame
    void Update()
    {
        DrawCircle();

        if (showCircle)
        {
            if(followParent)
                UpdateCircleTransform(transform.position, transform.rotation);
            else if(objectToFollow != null)
                UpdateCircleTransform(objectToFollow.position, objectToFollow.rotation);
        }
    }

    public void UpdateCircleTransform(Vector3 position, Quaternion rotation)
    {
        positionOfCircle = position;    
        rotationOfCircle = rotation;
    }

    public void ToggleCircleVisiblity(bool setActive)
    {
        showCircle = setActive;
        circleFillObject.SetActive(setActive);
    }

    private void DrawCircle()
    {
        if (!showCircle || isFading)
        {
            if (lineRenderer) lineRenderer.enabled = false;
            if (!fillCircle && circleFillObject && circleFillObject != null)
                circleFillObject.SetActive(false);
            return;
        }

        if (fillCircle && circleFillObject && circleFillObject != null)
            circleFillObject.SetActive(true);

        lineRenderer.enabled = true;

        int seg = Mathf.Max(12, circleSegments);
        lineRenderer.positionCount = seg;

        // build an orthonormal basis for the circle plane
        Vector3 n = Vector3.up;
        Vector3 t = Vector3.Cross(n, Vector3.up);
        if (t.sqrMagnitude < 1e-4f) t = Vector3.Cross(n, Vector3.right);
        t.Normalize();
        Vector3 b = Vector3.Cross(n, t);

        float r = Mathf.Max(0.001f, circleRadius);
        Vector3 center = positionOfCircle;

        float twoPi = Mathf.PI * 2f;
        for (int i = 0; i < seg; i++)
        {
            float a = twoPi * i / seg;
            Vector3 p = center + (Mathf.Cos(a) * t + Mathf.Sin(a) * b) * r;
            lineRenderer.SetPosition(i, p);
            lineRenderer.transform.rotation = rotationOfCircle;
        }

        if (fillCircle)
        {
            circleFillObject.transform.position = new Vector3(positionOfCircle.x, positionOfCircle.y + fillCircleYOffset, positionOfCircle.z);
            circleFillObject.transform.rotation = rotationOfCircle * Quaternion.Euler(rotationOffset);
        }
    }

    public void SetLineMaterialColor(Color color)
    {
        alteredRingMaterial = new Material(originalRingMaterial);
        alteredRingMaterial.SetColor("_Line_Color", color);

        lineRenderer.material = alteredRingMaterial;
        currentRingMaterial = lineRenderer.material;

        TryEnableVertexColorsOn(currentRingMaterial);
    }

    public void SetFillMaterialColor(Color color)
    {
        alteredFillMaterial = new Material(originalFillMaterial);
        alteredFillMaterial.SetColor("_BaseColor_Mult_Color_Alpha_is_Intensity", color);

        Renderer circleRender = circleFillObject.GetComponent<Renderer>();

        if(circleRender != null)
            circleRender.material = alteredFillMaterial;

        currentFillMaterial = circleRender.material;

        TryEnableVertexColorsOn(currentFillMaterial);
    }

    private void TryEnableVertexColorsOn(Material m)
    {
        if (!m) return;

        if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 1f);
        if (m.HasProperty("_EnableVertexColor")) m.SetFloat("_EnableVertexColor", 1f);
        if (m.HasProperty("_VertexColorMultiply")) m.SetFloat("_VertexColorMultiply", 1f);

        m.EnableKeyword("VERTEX_COLOR_ON");
        m.EnableKeyword("USE_VERTEX_COLOR");
    }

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
        var pos = positionOfCircle;

        // Handles gives you a proper 2D disc in 3D space.
        UnityEditor.Handles.color = debugColor;
        UnityEditor.Handles.DrawWireDisc(pos, Vector3.up, circleRadius);

        // Optional: a label with the radius
        var labelCol = Color.white; labelCol.a = 0.9f;
        var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel) { normal = { textColor = labelCol } };
        UnityEditor.Handles.Label(pos + Vector3.up * 0.25f, $"R = {circleRadius:0.##}", style);
    }
#endif
}
