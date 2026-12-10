using System.Collections;
using System.Collections.Generic;
using CesiumForUnity;
using UnityEngine;
using Unity.Mathematics;

public class flyToController : MonoBehaviour
{
    public CesiumFlyToController cesiumFlyToController;

    [Header("Sub-Scenes")]
    public List<CesiumSubScene> subScenes = new List<CesiumSubScene>();

    [Header("Camera Settings")]
    public float heading = 0f;
    public float pitch = -45f;

    int fly = -1;

    void Update()
    {
        if (fly >= 0 && fly < subScenes.Count)
        {
            FlyToSubScene(fly);
        }
        fly = -1;
    }

    void FlyToSubScene(int index)
    {
        CesiumSubScene subScene = subScenes[index];

        if (cesiumFlyToController != null && subScene != null)
        {
            double3 ecefPosition = new double3(subScene.ecefX, subScene.ecefY, subScene.ecefZ);
            cesiumFlyToController.FlyToLocationEarthCenteredEarthFixed(ecefPosition, heading, pitch, true);
        }
    }

    public void FlyToSubSceneIndex(int index)
    {
        if (index >= 0 && index < subScenes.Count)
        {
            fly = index;
        }
    }

    public void flyToLuLinHu_Click()
    {
        FlyToSubSceneIndex(0);
    }

    public void flyToRuQinHu_Click()
    {
        FlyToSubSceneIndex(1);
    }

    public void flyToDaYueShan_Click()
    {
        FlyToSubSceneIndex(2);
    }
}