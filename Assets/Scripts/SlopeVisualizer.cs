using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CesiumForUnity;
using Unity.Mathematics;

public class SlopeVisualizer : MonoBehaviour
{
    [Header("Analysis Settings")]
    public CesiumGeoreference cesiumGeoreference;
    public Cesium3DTileset tileset;

    [Header("Sampling Settings")]
    public float analysisRadius = 10000f;
    public float sampleInterval = 500f;

    [Header("Shader Parameters")]
    public float minSlope = 0f;
    public float maxSlope = 45f;
    public float opacity = 0.7f;

    private GameObject slopeMeshObject;
    private Material slopeMaterial;
    private bool isVisualizationActive = false;
    private bool isLoading = false;

    void Start()
    {
        if (cesiumGeoreference == null)
            cesiumGeoreference = GetComponent<CesiumGeoreference>() ?? FindObjectOfType<CesiumGeoreference>();
        SetupMaterial();
    }

    void SetupMaterial()
    {
        Shader shader = Shader.Find("Custom/SlopeHeatmap");
        slopeMaterial = shader != null ? new Material(shader) : new Material(Shader.Find("Sprites/Default"));
        UpdateShaderParameters();
    }

    public void ToggleVisualization()
    {
        if (isVisualizationActive)
            DisableVisualization();
        else if (!isLoading)
            StartCoroutine(EnableVisualizationAsync());
    }

    public void DisableVisualization()
    {
        if (slopeMeshObject != null)
        {
            Destroy(slopeMeshObject);
            slopeMeshObject = null;
        }
        isVisualizationActive = false;
    }

    public IEnumerator EnableVisualizationAsync()
    {
        Debug.Log("=== Slope Visualization START ===");
        Debug.Log("Radius: " + analysisRadius + "m, Interval: " + sampleInterval + "m");

        if (cesiumGeoreference == null)
        {
            Debug.LogError("CesiumGeoreference is null!");
            yield break;
        }

        if (tileset == null)
        {
            Debug.LogError("Cesium3DTileset is null! Please assign a tileset.");
            yield break;
        }

        isLoading = true;

        int gridCount = Mathf.CeilToInt(2f * analysisRadius / sampleInterval) + 1;
        Debug.Log("Grid size: " + gridCount + "x" + gridCount + " = " + (gridCount * gridCount) + " points");

        int vertCount = gridCount * gridCount;
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        double[] lngs = new double[vertCount];
        double[] lats = new double[vertCount];

        double lngCenter = cesiumGeoreference.longitude;
        double latCenter = cesiumGeoreference.latitude;

        float metersPerDegreeLat = 111000f;
        float totalWidthLat = analysisRadius / metersPerDegreeLat * 2f;
        float totalWidthLon = totalWidthLat / Mathf.Cos((float)latCenter * Mathf.Deg2Rad);

        for (int z = 0; z < gridCount; z++)
        {
            for (int x = 0; x < gridCount; x++)
            {
                int index = z * gridCount + x;
                float percentX = (float)x / (gridCount - 1);
                float percentZ = (float)z / (gridCount - 1);

                double lng = lngCenter + (percentX - 0.5f) * totalWidthLon;
                double lat = latCenter + (percentZ - 0.5f) * totalWidthLat;

                lngs[index] = lng;
                lats[index] = lat;

                float localX = (percentX - 0.5f) * analysisRadius * 2f;
                float localZ = (percentZ - 0.5f) * analysisRadius * 2f;

                vertices[index] = new Vector3(localX, 0, localZ);
                uvs[index] = new Vector2(percentX, percentZ);
            }
        }

        double[] heights = new double[vertCount];
        int successCount = 0;

        Debug.Log("Sampling terrain heights in batches...");

        for (int i = 0; i < vertCount; i += 50)
        {
            int batchEnd = Mathf.Min(i + 50, vertCount);
            List<double3> positions = new List<double3>();

            for (int j = i; j < batchEnd; j++)
            {
                positions.Add(new double3(lngs[j], lats[j], 0));
            }

            var task = tileset.SampleHeightMostDetailed(positions.ToArray());
            yield return new WaitForTask(task);

            if (task.IsCompleted && task.Result != null)
            {
                for (int j = i; j < batchEnd; j++)
                {
                    int resultIndex = j - i;
                    if (resultIndex < task.Result.sampleSuccess.Length && task.Result.sampleSuccess[resultIndex])
                    {
                        heights[j] = task.Result.longitudeLatitudeHeightPositions[resultIndex].z;
                        successCount++;
                    }
                    else
                    {
                        heights[j] = latCenter * 111000f + UnityEngine.Random.Range(-50f, 50f);
                    }
                }
            }
            else
            {
                for (int j = i; j < batchEnd; j++)
                {
                    heights[j] = latCenter * 111000f + UnityEngine.Random.Range(-50f, 50f);
                }
            }

            if (i % 500 == 0)
                Debug.Log("Sampled " + i + "/" + vertCount);
        }

        Debug.Log("Height sampling complete: " + successCount + "/" + vertCount + " successful");

        if (successCount > 0)
        {
            double h0 = heights[0];
            double hMid = heights[vertCount / 2];
            double hLast = heights[vertCount - 1];
            Debug.Log("Sample heights: first=" + h0 + ", middle=" + hMid + ", last=" + hLast);
        }

        double[] slopes = CalculateSlopes(heights, gridCount, sampleInterval);

        CreateSlopeMesh(vertices, heights, slopes, gridCount);

        isVisualizationActive = true;
        isLoading = false;
        Debug.Log("=== Slope Visualization END ===");
    }

    double[] CalculateSlopes(double[] heights, int gridCount, float interval)
    {
        double[] slopes = new double[heights.Length];

        for (int z = 0; z < gridCount; z++)
        {
            for (int x = 0; x < gridCount; x++)
            {
                int index = z * gridCount + x;

                double h = heights[index];
                double hRight = (x < gridCount - 1) ? heights[index + 1] : h;
                double hUp = (z < gridCount - 1) ? heights[index + gridCount] : h;

                double dx = hRight - h;
                double dz = hUp - h;

                double slopeRad = System.Math.Atan(System.Math.Sqrt(dx * dx + dz * dz) / interval);
                double slopeDeg = slopeRad * 180.0 / System.Math.PI;

                slopes[index] = slopeDeg;
            }
        }

        return slopes;
    }

    void CreateSlopeMesh(Vector3[] vertices, double[] heights, double[] slopes, int gridCount)
    {
        if (slopeMeshObject != null) Destroy(slopeMeshObject);

        slopeMeshObject = new GameObject("SlopeVisualizationMesh");
        slopeMeshObject.transform.SetParent(cesiumGeoreference.transform);
        slopeMeshObject.transform.localPosition = Vector3.zero;
        slopeMeshObject.transform.localRotation = Quaternion.identity;

        CesiumGlobeAnchor globeAnchor = slopeMeshObject.AddComponent<CesiumGlobeAnchor>();
        globeAnchor.longitudeLatitudeHeight = new double3(
            cesiumGeoreference.longitude,
            cesiumGeoreference.latitude,
            cesiumGeoreference.height);

        Mesh mesh = new Mesh();
        mesh.name = "SlopeMesh";

        int vertCount = vertices.Length;
        Vector3[] meshVerts = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        double minSlope = double.MaxValue;
        double maxSlope = double.MinValue;

        double heightOffset = cesiumGeoreference.height;

        for (int i = 0; i < vertCount; i++)
        {
            meshVerts[i] = vertices[i];
            meshVerts[i].y = (float)(heights[i] - heightOffset);

            uvs[i] = new Vector2((float)slopes[i] / 45f, 0);

            if (slopes[i] < minSlope) minSlope = slopes[i];
            if (slopes[i] > maxSlope) maxSlope = slopes[i];

            normals[i] = Vector3.up;
        }

        int[] triangles = new int[(gridCount - 1) * (gridCount - 1) * 6];
        int ti = 0;

        for (int z = 0; z < gridCount - 1; z++)
        {
            for (int x = 0; x < gridCount - 1; x++)
            {
                int i = z * gridCount + x;
                triangles[ti++] = i;
                triangles[ti++] = i + gridCount;
                triangles[ti++] = i + 1;
                triangles[ti++] = i + 1;
                triangles[ti++] = i + gridCount;
                triangles[ti++] = i + gridCount + 1;
            }
        }

        mesh.vertices = meshVerts;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        MeshRenderer renderer = slopeMeshObject.AddComponent<MeshRenderer>();
        renderer.material = slopeMaterial;
        slopeMeshObject.AddComponent<MeshFilter>().sharedMesh = mesh;

        Debug.Log("Slope mesh created! Slope range: " + minSlope + " to " + maxSlope + " degrees");
        Debug.Log("Height range: " + (meshVerts[0].y) + " to " + (meshVerts[meshVerts.Length-1].y));
        Debug.Log("Mesh bounds: " + mesh.bounds);
    }

    public void UpdateShaderParameters()
    {
        if (slopeMaterial != null)
        {
            slopeMaterial.SetFloat("_MinSlope", minSlope);
            slopeMaterial.SetFloat("_MaxSlope", maxSlope);
            slopeMaterial.SetFloat("_Opacity", opacity);
        }
    }

    public void SetMinSlope(float value) { minSlope = value; UpdateShaderParameters(); }
    public void SetMaxSlope(float value) { maxSlope = value; UpdateShaderParameters(); }
    public void SetOpacity(float value) { opacity = value; UpdateShaderParameters(); }

    public IEnumerator GetTerrainHeightsAtPositions(List<double3> positions, System.Action<double[], bool[]> callback)
    {
        if (tileset == null)
        {
            Debug.LogError("Cesium3DTileset is null!");
            callback?.Invoke(null, null);
            yield break;
        }

        double[] heights = new double[positions.Count];
        bool[] successes = new bool[positions.Count];

        int batchSize = 50;
        for (int i = 0; i < positions.Count; i += batchSize)
        {
            int batchEnd = Mathf.Min(i + batchSize, positions.Count);
            List<double3> batch = new List<double3>();

            for (int j = i; j < batchEnd; j++)
            {
                batch.Add(positions[j]);
            }

            var task = tileset.SampleHeightMostDetailed(batch.ToArray());
            yield return new WaitForTask(task);

            if (task.IsCompleted && task.Result != null)
            {
                for (int j = i; j < batchEnd; j++)
                {
                    int resultIndex = j - i;
                    if (resultIndex < task.Result.sampleSuccess.Length && task.Result.sampleSuccess[resultIndex])
                    {
                        heights[j] = task.Result.longitudeLatitudeHeightPositions[resultIndex].z;
                        successes[j] = true;
                    }
                    else
                    {
                        heights[j] = 0;
                        successes[j] = false;
                    }
                }
            }
            else
            {
                for (int j = i; j < batchEnd; j++)
                {
                    heights[j] = 0;
                    successes[j] = false;
                }
            }
        }

        callback?.Invoke(heights, successes);
    }

    public double CalculateSlopeBetweenPoints(double3 point1, double3 point2)
    {
        double heightDiff = point2.z - point1.z;
        double horizontalDist = System.Math.Sqrt(
            System.Math.Pow(point2.x - point1.x, 2) +
            System.Math.Pow(point2.y - point1.y, 2)
        );

        if (horizontalDist < 0.0001)
            return 0;

        double slopeRad = System.Math.Atan(System.Math.Abs(heightDiff) / horizontalDist);
        double slopeDeg = slopeRad * 180.0 / System.Math.PI;

        return slopeDeg;
    }

    void OnDestroy()
    {
        if (slopeMeshObject != null) Destroy(slopeMeshObject);
    }
}