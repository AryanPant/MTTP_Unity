using System;
using UnityEngine;
using UnityEngine.UI;
using NativeWebSocket;

public class ESP32CameraReceiver : MonoBehaviour
{
    [Header("Configuration")]
    public string serverUrl = "wss://esp32-cam1-relay.onrender.com/";
    public RawImage cameraDisplay;
    public Text statusText;
    public bool autoConnect = true;
    
    private WebSocket websocket;
    private Texture2D cameraTexture;
    
    void Start()
    {
        if (statusText != null)
            statusText.text = "Disconnected";
            
        cameraTexture = new Texture2D(2, 2);
        
        if (autoConnect)
        {
            Connect();
        }
    }
    
    public async void Connect()
    {
        if (websocket != null) return;
        
        UpdateStatus("Connecting...");
        
        websocket = new WebSocket(serverUrl);
        
        websocket.OnOpen += () => {
            Debug.Log("Connected");
            UpdateStatus("Connected");
        };
        
        websocket.OnMessage += (data) => {
            // Load image immediately without checks
            cameraTexture.LoadImage(data);
            if (cameraDisplay != null)
                cameraDisplay.texture = cameraTexture;
        };
        
        websocket.OnClose += (code) => {
            Debug.Log("Disconnected");
            UpdateStatus("Disconnected");
            websocket = null;
            
            // Immediate reconnect
            Invoke("Connect", 1f);
        };
        
        websocket.OnError += (error) => {
            Debug.LogError("WebSocket Error: " + error);
            UpdateStatus("Error");
            websocket = null;
            
            // Immediate reconnect
            Invoke("Connect", 1f);
        };
        
        await websocket.Connect();
    }
    
    void UpdateStatus(string status)
    {
        if (statusText != null)
            statusText.text = status;
    }
    
    void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        websocket?.DispatchMessageQueue();
#endif
    }
    
    async void OnDestroy()
    {
        if (websocket != null)
        {
            await websocket.Close();
        }
        
        if (cameraTexture != null)
        {
            Destroy(cameraTexture);
        }
    }
}