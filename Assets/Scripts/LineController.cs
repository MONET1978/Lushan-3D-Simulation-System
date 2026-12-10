using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CesiumForUnity;
using Unity.Mathematics;
using System.IO;

public class lineController : MonoBehaviour
{
    //声明
    public LineRenderer lineRenderer;
    public string csvFilePath = "Assets/GISData/routePoints/L1CSV.csv"; // CSV文件路径
    public GameObject nodePrefab; // 用于表示节点的预制体

    [Header("Height Offset")]
    [Tooltip("Height offset in meters to raise nodes above terrain")]
    public float heightOffset = 10f;//防止地形模型遮挡

    [Tooltip("Connect start point to end point")]
    public bool connectStartToEnd = false;
    [Header("Line Colors")]
    public Color line1Color = Color.red;
    public Color line2Color = Color.blue;
    public Color line3Color = Color.green;
    public Color line4Color = Color.yellow;

    [Header("Slope Visualization")]
    public SlopeVisualizer slopeVisualizer;
    public LineRenderer slopeChartLineRenderer;

    //使用List来存储生成的节点，以便后续管理
    private List<GameObject> spawnedNodes = new List<GameObject>();
    public CesiumGeoreference m_CesiumGeoreference;

    //声明latlngPoint类，存放经纬度属性。
    public class LatLngPoint
    {
        public double3 Position { get; set; }
        public LatLngPoint(double3 position)
        {
            Position = position;
        }
        public static implicit operator double3(LatLngPoint v)
        {
            return new double3(v.Position.x, v.Position.y, v.Position.z);
        }//静态变量转换为double3类型，方便后续使用Cesium的API进行坐标转换。
    }

    //初始化线条参数
    void InitLineParameters()
    {
        m_CesiumGeoreference = GetComponent<CesiumGeoreference>() ?? FindObjectOfType<CesiumGeoreference>();
        if (m_CesiumGeoreference == null)
        {
            Debug.LogError("CesiumGeoreference component not found in the scene!");
            return;
        }

        if (lineRenderer == null)
        {
            Debug.LogError("LineRenderer component not attached!");
            return;
        }

        PathVisiable();
    }

    IEnumerator LineUpdateRoutine()
    {
        while (true)
        {
            UpdateLineRendererPositions();
            yield return null;
        }
    }//每帧更新线条位置，确保线条始终跟随节点移动

    public void PathVisiable()
    {
        var latLngPoints = ReadCSV(csvFilePath);
        if (latLngPoints.Count == 0)
        {
            Debug.LogWarning("No points were read from the CSV file.");
            return;
        }

        for(int i = 0; i < latLngPoints.Count; i++)
        {
            LatLngPoint point = latLngPoints[i];

            if(nodePrefab == null)
            {
                Debug.LogError("Node prefab is not assigned!");
                return;
            }

            GameObject node = Instantiate(nodePrefab);
            node.transform.SetParent(m_CesiumGeoreference.transform);
            node.name = "Node " + i.ToString();

            if( node != null)
            {
                //为每个生成节点添加CesiumGlobeAnchor组件，并设置其经纬度高度属性，使节点能够正确地定位在地球表面上。同时，移除节点上的Rigidbody组件，以避免物理引擎对其产生影响。
                CesiumGlobeAnchor globeAnchor = node.AddComponent<CesiumGlobeAnchor>();
                globeAnchor.longitudeLatitudeHeight = new double3(point.Position.x, point.Position.y, point.Position.z + heightOffset);
                Destroy(node.GetComponent<Rigidbody>());
            }
            else
            {
                Debug.LogError("Failed to instantiate node prefab!");
            }

            spawnedNodes.Add(node);//将生成的节点添加到列表中，以便后续管理
        }
        UpdateLineRendererPositions();
    }

    List<LatLngPoint> ReadCSV(string filePath)
    {
        var points = new List<LatLngPoint>();
        var allLines = File.ReadAllLines(Application.dataPath + "/" + filePath);

        for( int i = 1; i < allLines.Length; i++)
        {
            if(i % 10 != 1)
            {
                continue; // 每隔10行读取一次数据
            }

            var columns = allLines[i].Split(',');
            if(columns.Length >= 3)
            {
                if(double.TryParse(columns[0], out double longitude) &&
                    double.TryParse(columns[1], out double latitude) &&
                    double.TryParse(columns[2], out double height))
                {
                    LatLngPoint latLngPoint = new LatLngPoint(new double3(longitude, latitude, height));
                    points.Add(latLngPoint);
                }
                else
                {
                    Debug.LogWarning("Invalid CSV line: " + allLines[i]);
                }
            }
        }
        return points;
    }

    public void ClearNodes()
    {
        foreach (var node in spawnedNodes)
        {
            if (node != null) Destroy(node);
        }
        spawnedNodes.Clear();

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.SetPositions(new Vector3[0]);
        }
    }

    public void UpdateLineRendererPositions()
    {
        if (lineRenderer == null || spawnedNodes.Count == 0)
            return;

        int lineCount = connectStartToEnd ? spawnedNodes.Count : spawnedNodes.Count - 1;
        if (lineCount <= 0)
            return;

        Vector3[] positions = new Vector3[lineCount];
        for (int i = 0; i < lineCount; i++)
        {
            if (spawnedNodes[i] != null)
            {
                positions[i] = spawnedNodes[i].transform.position;
            }
        }

        lineRenderer.positionCount = positions.Length;
        lineRenderer.SetPositions(positions);
    }

    public void Line1_Click()
    {
        csvFilePath = "GISData/routePoints/L1CSV.csv";
        InitLineParameters();
        lineRenderer.startColor = line1Color;
        lineRenderer.endColor = line1Color;
        StartCoroutine(LineUpdateRoutine());
    }

    public void Line2_Click()
    {
        csvFilePath = "GISData/routePoints/L2CSV.csv";
        InitLineParameters();
        lineRenderer.startColor = line2Color;
        lineRenderer.endColor = line2Color;
        StartCoroutine(LineUpdateRoutine());
    }

    public void Line3_Click()
    {
        csvFilePath = "GISData/routePoints/L3CSV.csv";
        InitLineParameters();
        lineRenderer.startColor = line3Color;
        lineRenderer.endColor = line3Color;
        StartCoroutine(LineUpdateRoutine());
    }

    public void Line4_Click()
    {
        csvFilePath = "GISData/routePoints/L4CSV.csv";
        InitLineParameters();
        lineRenderer.startColor = line4Color;
        lineRenderer.endColor = line4Color;
        StartCoroutine(LineUpdateRoutine());
    }
    // Start is called before the first frame update
    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void CalculateAndDisplayLine1Slope()
    {
        if (slopeVisualizer == null)
        {
            Debug.LogError("SlopeVisualizer is not assigned!");
            return;
        }

        if (spawnedNodes.Count < 2)
        {
            Debug.LogWarning("Need at least 2 nodes to calculate slope!");
            return;
        }

        StartCoroutine(CalculateRouteSlope());
    }

    private IEnumerator CalculateRouteSlope()
    {
        Debug.Log("=== Calculating Route Slope ===");
        List<double3> positions = new List<double3>();

        for (int i = 0; i < spawnedNodes.Count; i++)
        {
            if (spawnedNodes[i] != null)
            {
                CesiumGlobeAnchor anchor = spawnedNodes[i].GetComponent<CesiumGlobeAnchor>();
                if (anchor != null)
                {
                    double3 llh = anchor.longitudeLatitudeHeight;
                    positions.Add(new double3(llh.x, llh.y, llh.z));
                    Debug.Log("Node " + i + " - Lon: " + llh.x + ", Lat: " + llh.y + ", Height: " + llh.z);
                }
            }
        }

        if (positions.Count < 2)
        {
            Debug.LogWarning("Not enough valid positions!");
            yield break;
        }

        yield return StartCoroutine(slopeVisualizer.GetTerrainHeightsAtPositions(positions, (heights, successes) =>
        {
            if (heights == null || successes == null)
            {
                Debug.LogError("Failed to get terrain heights!");
                return;
            }

            double[] slopes = new double[positions.Count - 1];

            for (int i = 0; i < positions.Count - 1; i++)
            {
                double3 point1 = new double3(positions[i].x, heights[i], positions[i].z);
                double3 point2 = new double3(positions[i + 1].x, heights[i + 1], positions[i + 1].z);
                slopes[i] = slopeVisualizer.CalculateSlopeBetweenPoints(point1, point2);

                Debug.Log("Segment " + i + " -> " + (i + 1) + ": Slope = " + slopes[i].ToString("F2") + " degrees");
            }

            DisplaySlopeChart(slopes);
        }));

        Debug.Log("=== Route Slope Calculation Complete ===");
    }

    private void DisplaySlopeChart(double[] slopes)
    {
        if (slopeChartLineRenderer == null)
        {
            Debug.LogWarning("SlopeChart LineRenderer is not assigned!");
            return;
        }

        RectTransform parentRect = slopeChartLineRenderer.GetComponentInParent<RectTransform>();
        if (parentRect == null)
        {
            Debug.LogWarning("SlopeChartLine needs a RectTransform parent!");
            return;
        }

        Vector3[] chartPositions = new Vector3[slopes.Length];

        float maxSlope = 45f;
        float padding = 40f;
        float chartWidth = parentRect.rect.width - padding * 2;
        float chartHeight = parentRect.rect.height - padding * 2;

        float offsetX = -chartWidth / 2f;
        float offsetY = -chartHeight / 2f;

        for (int i = 0; i < slopes.Length; i++)
        {
            float x = offsetX + (float)i / (slopes.Length - 1) * chartWidth;
            float y = offsetY + (float)(slopes[i] / maxSlope) * chartHeight;
            chartPositions[i] = new Vector3(x, y, 0);

            Debug.Log("Chart Point " + i + ": X=" + x + ", Y=" + y + " (Slope=" + slopes[i].ToString("F2") + ")");
        }

        slopeChartLineRenderer.positionCount = chartPositions.Length;
        slopeChartLineRenderer.SetPositions(chartPositions);

        Debug.Log("Slope chart displayed with " + slopes.Length + " points");
    }

    public void ClearSlopeChart()
    {
        if (slopeChartLineRenderer != null)
        {
            slopeChartLineRenderer.positionCount = 0;
            slopeChartLineRenderer.SetPositions(new Vector3[0]);
        }
    }
}
