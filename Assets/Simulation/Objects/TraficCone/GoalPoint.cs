using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MathNet.Numerics.LinearAlgebra;

public class GoalPoint : MonoBehaviour
{
    [Header("GPS Display Settings")]
    [SerializeField] private bool showGPSDisplay = true;
    [SerializeField] private Vector2 displayPosition = new Vector2(50, 50); // 右上の位置
    [SerializeField] private Vector2 displaySize = new Vector2(300, 150);
    [SerializeField] private float updateInterval = 2.0f; // 2秒おきに更新
    
    [Header("GPS Reference")]
    [SerializeField] private GPSBaseStation baseStation; // 基準点となるGPSBaseStation
    
    private GameObject displayCanvas;
    private TextMeshProUGUI gpsText;
    private float lastUpdateTime;
    
    // GPS座標の構造体（GPS.csと同じ）
    public struct Coords
    {
        public double latitude;
        public double longitude;
        public float altitude;
    }
    
    private Coords currentCoords;
    private bool hasValidGPS = false;
    private Planet planet;

    void Start()
    {
        if (showGPSDisplay)
        {
            CreateGPSDisplay();
        }
        
        // GPSBaseStationが見つからない場合は、シーンから検索
        if (baseStation == null)
        {
            baseStation = FindObjectOfType<GPSBaseStation>();
        }
        
        // Planetを初期化（地球の半径を使用）
        planet = new Planet(6371000.0); // 地球の半径（メートル）
        
        lastUpdateTime = Time.time;
    }

    void Update()
    {
        if (showGPSDisplay && Time.time - lastUpdateTime >= updateInterval)
        {
            UpdateGPSDisplay();
            lastUpdateTime = Time.time;
        }
    }

    private void CreateGPSDisplay()
    {
        // Canvasを作成
        displayCanvas = new GameObject("GPS Display Canvas");
        Canvas canvas = displayCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // 最前面に表示
        
        // CanvasScalerを追加
        CanvasScaler scaler = displayCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        // GraphicRaycasterを追加
        displayCanvas.AddComponent<GraphicRaycaster>();
        
        // 背景パネルを作成
        GameObject backgroundPanel = new GameObject("Background Panel");
        backgroundPanel.transform.SetParent(displayCanvas.transform, false);
        
        Image backgroundImage = backgroundPanel.AddComponent<Image>();
        backgroundImage.color = new Color(0, 0, 0, 0.8f); // 半透明の黒
        
        RectTransform backgroundRect = backgroundPanel.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(1, 1); // 右上
        backgroundRect.anchorMax = new Vector2(1, 1);
        backgroundRect.pivot = new Vector2(1, 1);
        backgroundRect.anchoredPosition = -displayPosition;
        backgroundRect.sizeDelta = displaySize;
        
        // GPSテキストを作成
        GameObject textObject = new GameObject("GPS Text");
        textObject.transform.SetParent(backgroundPanel.transform, false);
        
        gpsText = textObject.AddComponent<TextMeshProUGUI>();
        gpsText.text = "GPS coordinates loading...";
        gpsText.fontSize = 16;
        gpsText.color = Color.white;
        gpsText.alignment = TextAlignmentOptions.Left;
        
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 10);
        textRect.offsetMax = new Vector2(-10, -10);
    }

    private void UpdateGPSDisplay()
    {
        if (baseStation != null)
        {
            // Planetクラスを使用した正確な座標変換
            try
            {
                currentCoords = CalculateGPSCoordinatesFromUnityPosition();
                hasValidGPS = true; // 基準点からの計算なので有効
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"GPS coordinate calculation failed: {e.Message}");
                // エラーが発生した場合は基準点の座標を使用
                currentCoords = new Coords
                {
                    latitude = baseStation.latitude,
                    longitude = baseStation.longitude,
                    altitude = baseStation.altitude
                };
                hasValidGPS = false;
            }
        }
        else
        {
            // GPSBaseStationが見つからない場合のダミー座標
            currentCoords = new Coords
            {
                latitude = 35.6762, // 東京の緯度
                longitude = 139.6503, // 東京の経度
                altitude = 0f
            };
            hasValidGPS = false;
        }
        
        UpdateDisplayText();
    }

    private void UpdateDisplayText()
    {
        if (gpsText != null)
        {
            string statusText = hasValidGPS ? "GPS: Calculated" : "GPS: Base Station";
            string gpsInfo = $"Goal: {name}\n" +
                            $"Lat: {currentCoords.latitude:F6}°\n" +
                            $"Lon: {currentCoords.longitude:F6}°\n" +
                            $"Alt: {currentCoords.altitude:F2}m\n" +
                            $"Update: {updateInterval}s\n" +
                            $"Status: {statusText}";
            
            // GPSBaseStationが設定されている場合は基準点情報も表示
            if (baseStation != null)
            {
                gpsInfo += $"\nBase: {baseStation.name}";
                
                // 基準点からの距離も表示
                float distance = Vector3.Distance(transform.position, baseStation.transform.position);
                gpsInfo += $"\nDist: {distance:F2}m";
            }
            
            gpsText.text = gpsInfo;
        }
    }

    // GPS座標を手動で設定するメソッド（デバッグ用）
    public void SetGPSCoordinates(double latitude, double longitude, float altitude = 0f)
    {
        currentCoords = new Coords
        {
            latitude = latitude,
            longitude = longitude,
            altitude = altitude
        };
        hasValidGPS = true;
        UpdateDisplayText();
    }

    // 現在のGPS座標を取得するメソッド
    public Coords GetCurrentCoordinates()
    {
        return currentCoords;
    }
    
    // Planetクラスを使用した正確な座標変換メソッド
    public Coords CalculateGPSCoordinatesFromUnityPosition()
    {
        if (baseStation == null || planet == null)
        {
            return currentCoords;
        }
        
                 try
         {
             // 基準点のGPS座標
             var baseCoords = Vector<double>.Build.DenseOfArray(new double[] { baseStation.latitude, baseStation.longitude });
             
             // Unity座標を基準点からの相対座標に変換
             Vector3 relativePosition = transform.position - baseStation.transform.position;
             
             // Unity座標を平面座標に変換（メートル単位）
             var planeCoords = Vector<double>.Build.DenseOfArray(new double[] { relativePosition.x, relativePosition.z });
             
             // Planetクラスを使用して平面座標をGPS座標に変換
             var targetCoords = planet.LatLonFromProj(baseCoords, planeCoords);
             
             return new Coords
             {
                 latitude = targetCoords[0],
                 longitude = targetCoords[1],
                 altitude = baseStation.altitude + relativePosition.y
             };
         }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Accurate GPS coordinate calculation failed: {e.Message}");
            return currentCoords;
        }
    }

    // 表示の有効/無効を切り替えるメソッド
    public void ToggleDisplay()
    {
        showGPSDisplay = !showGPSDisplay;
        if (displayCanvas != null)
        {
            displayCanvas.SetActive(showGPSDisplay);
        }
    }

    void OnDestroy()
    {
        // Canvasを破棄
        if (displayCanvas != null)
        {
            DestroyImmediate(displayCanvas);
        }
    }
}
