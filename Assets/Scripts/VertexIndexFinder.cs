using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Place this script on paper object with the SkinnedMeshRenderer.
// It requires a MeshCollider to detect mouse clicks.
[RequireComponent(typeof(MeshCollider))]
public class VertexIndexFinder : MonoBehaviour
{
    [Header("Display Settings")]
    [SerializeField] private Color defaultColor = Color.gray;
    [SerializeField] private Color hoverColor = Color.yellow;
    [SerializeField] private Color selectedColor = Color.green;
    [SerializeField] private float vertexGizmoSize = 0.005f;

    [Header("Edge Calculation")]
    [Range(0, 1)]
    [SerializeField] private float fractionalDistance = 0.4f; // 0.4 is 2/5ths
    [SerializeField] private KeyCode calculateKey = KeyCode.C;

    [Header("Vertex Data")]
    public List<int> selectedIndices = new List<int>();

    private SkinnedMeshRenderer skinnedMeshRenderer;
    private Mesh bakedMesh; 
    private Vector3[] vertices;
    private int hoveredIndex = -1;

    void Start()
    {
        skinnedMeshRenderer = GetComponent<SkinnedMeshRenderer>();
        bakedMesh = new Mesh();
    }

    void Update()
    {
        if (skinnedMeshRenderer != null)
        {
            skinnedMeshRenderer.BakeMesh(bakedMesh);
            vertices = bakedMesh.vertices;
        }
        else
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null)
            {
                vertices = mf.sharedMesh.vertices;
            }
            else
            {
                return; 
            }
        }

        HandleMouseHover();

        if (Input.GetKeyDown(calculateKey))
        {
            CalculateAndSelectFractionalVertex();
        }
    }

    private void HandleMouseHover()
    {
        hoveredIndex = -1;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.transform == this.transform)
            {
                float minDistanceSqr = Mathf.Infinity;

                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 worldPos = transform.TransformPoint(vertices[i]);
                    float distSqr = (worldPos - hit.point).sqrMagnitude;

                    if (distSqr < minDistanceSqr)
                    {
                        minDistanceSqr = distSqr;
                        hoveredIndex = i;
                    }
                }

                if (Input.GetMouseButtonDown(0) && hoveredIndex != -1)
                {
                    if (!selectedIndices.Contains(hoveredIndex))
                    {
                        selectedIndices.Add(hoveredIndex);
                    }
                    else
                    {
                        selectedIndices.Remove(hoveredIndex);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Takes the last two vertices in the 'selectedIndices' list,
    /// calculates the point at the 'fractionalDistance' between them,
    /// and finds the actual mesh vertex closest to that point.
    /// </summary>
    private void CalculateAndSelectFractionalVertex()
    {
        if (selectedIndices.Count < 2)
        {
            Debug.LogWarning("Need to select at least two vertices to calculate a point between them.");
            return;
        }

        int indexA = selectedIndices[selectedIndices.Count - 2];
        int indexB = selectedIndices[selectedIndices.Count - 1];

        Vector3 posA = transform.TransformPoint(vertices[indexA]);
        Vector3 posB = transform.TransformPoint(vertices[indexB]);

        Vector3 targetPoint = Vector3.Lerp(posA, posB, fractionalDistance);

        int closestVertexIndex = -1;
        float minDistanceSqr = Mathf.Infinity;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = transform.TransformPoint(vertices[i]);
            float distSqr = (worldPos - targetPoint).sqrMagnitude;
            if (distSqr < minDistanceSqr)
            {
                minDistanceSqr = distSqr;
                closestVertexIndex = i;
            }
        }

        if (closestVertexIndex != -1 && !selectedIndices.Contains(closestVertexIndex))
        {
            selectedIndices.Add(closestVertexIndex);
            Debug.Log($"Calculated and selected vertex at index: {closestVertexIndex}");
        }
    }


    private void OnDrawGizmos()
    {
        if (vertices == null || !Application.isPlaying)
        {
            return; 
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = transform.TransformPoint(vertices[i]);

            if (selectedIndices.Contains(i))
            {
                Gizmos.color = selectedColor;
            }
            else if (i == hoveredIndex)
            {
                Gizmos.color = hoverColor;
            }
            else
            {
                Gizmos.color = defaultColor;
            }
            Gizmos.DrawSphere(worldPos, vertexGizmoSize);
        }
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        style.normal.textColor = Color.white;

        string hoverText = (hoveredIndex != -1) ? $"Hovering: {hoveredIndex}" : "Hover over the mesh...";
        GUI.Label(new Rect(10, 10, 500, 30), hoverText, style);

        string selectedText = "Selected: " + string.Join(", ", selectedIndices);
        GUI.Label(new Rect(10, 40, 1000, 30), selectedText, style);
    }
}