using System;
using System.Collections;
using UnityEngine;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using System.Net.Security;

public class MQTTManager : MonoBehaviour
{
    [Header("MQTT Configuration")]
    public string brokerHostname = "986b1e7d86954464806f5b36c8cabfd2.s1.eu.hivemq.cloud";
    public int brokerPort = 8883;
    public string username = "hivemq.webclient.1748502533070";
    public string password = "8Mb!DzI%g1Qy,02WBpa:";
    public string clientId = "UnityClient";
    
    [Header("MQTT Topics")]
    public string publishTopic = "inTopic";
    public string subscribeTopic = "outTopic";
    
    [Header("Control Keys")]
    public KeyCode lightOnKey = KeyCode.L;     // Press 'L' to turn light ON
    public KeyCode lightOffKey = KeyCode.K;    // Press 'K' to turn light OFF
    
    [Header("Status")]
    public bool isConnected = false;
    public string lastMessage = "";
    
    private MqttClient client;
    private bool isLightOn = false;
    
    void Start()
    {
        ConnectToMQTT();
    }
    
    void Update()
    {
        // Check for key presses
        if (Input.GetKeyDown(lightOnKey))
        {
            TurnLightOn();
        }
        
        if (Input.GetKeyDown(lightOffKey))
        {
            TurnLightOff();
        }
        
        // Optional: Toggle with spacebar
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleLight();
        }
    }
    
    void ConnectToMQTT()
    {
        try
        {
            // Create client instance
            client = new MqttClient(brokerHostname, brokerPort, true, null, null, MqttSslProtocols.TLSv1_2);
            
            // Set callback for received messages
            client.MqttMsgPublishReceived += OnMessageReceived;
            client.ConnectionClosed += OnConnectionClosed;
            
            // Generate unique client ID
            string uniqueClientId = clientId + "_" + Guid.NewGuid().ToString("N")[..8];
            
            // Connect to broker
            client.Connect(uniqueClientId, username, password);
            
            if (client.IsConnected)
            {
                isConnected = true;
                Debug.Log("Connected to MQTT Broker successfully!");
                
                // Subscribe to feedback topic
                client.Subscribe(new string[] { subscribeTopic }, new byte[] { MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE });
                Debug.Log($"Subscribed to topic: {subscribeTopic}");
                
                // Send initial connection message
                PublishMessage("Unity Client Connected");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to connect to MQTT: {e.Message}");
            isConnected = false;
        }
    }
    
    public void TurnLightOn()
    {
        if (isConnected && client.IsConnected)
        {
            PublishMessage("kholde");
            isLightOn = true;
            Debug.Log("Sent command: Light ON (kholde)");
        }
        else
        {
            Debug.LogWarning("MQTT not connected. Cannot send light ON command.");
        }
    }
    
    public void TurnLightOff()
    {
        if (isConnected && client.IsConnected)
        {
            PublishMessage("offkarde");
            isLightOn = false;
            Debug.Log("Sent command: Light OFF (offkarde)");
        }
        else
        {
            Debug.LogWarning("MQTT not connected. Cannot send light OFF command.");
        }
    }
    
    public void ToggleLight()
    {
        if (isLightOn)
        {
            TurnLightOff();
        }
        else
        {
            TurnLightOn();
        }
    }
    
    private void PublishMessage(string message)
    {
        if (client != null && client.IsConnected)
        {
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);
            client.Publish(publishTopic, messageBytes, MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE, false);
            Debug.Log($"Published: {message} to topic: {publishTopic}");
        }
    }
    
    private void OnMessageReceived(object sender, MqttMsgPublishEventArgs e)
    {
        string receivedMessage = Encoding.UTF8.GetString(e.Message);
        lastMessage = receivedMessage;
        
        Debug.Log($"Received message from topic {e.Topic}: {receivedMessage}");
        
        // Handle feedback messages
        if (receivedMessage.Contains("Light ON"))
        {
            Debug.Log("ESP8266 confirmed: Light is ON");
        }
        else if (receivedMessage.Contains("Light OFF"))
        {
            Debug.Log("ESP8266 confirmed: Light is OFF");
        }
    }
    
    private void OnConnectionClosed(object sender, EventArgs e)
    {
        isConnected = false;
        Debug.LogWarning("MQTT connection closed");
    }
    
    void OnGUI()
    {
        // Simple GUI for testing
        GUI.Box(new Rect(10, 10, 300, 150), "MQTT Light Controller");
        
        GUI.Label(new Rect(20, 35, 280, 20), $"Status: {(isConnected ? "Connected" : "Disconnected")}");
        GUI.Label(new Rect(20, 55, 280, 20), $"Light State: {(isLightOn ? "ON" : "OFF")}");
        GUI.Label(new Rect(20, 75, 280, 20), $"Last Message: {lastMessage}");
        
        GUI.Label(new Rect(20, 100, 280, 20), $"Press '{lightOnKey}' to turn light ON");
        GUI.Label(new Rect(20, 120, 280, 20), $"Press '{lightOffKey}' to turn light OFF");
        GUI.Label(new Rect(20, 140, 280, 20), "Press 'Space' to toggle");
        
        // Manual control buttons
        if (GUI.Button(new Rect(320, 35, 80, 25), "Turn ON"))
        {
            TurnLightOn();
        }
        
        if (GUI.Button(new Rect(320, 65, 80, 25), "Turn OFF"))
        {
            TurnLightOff();
        }
        
        if (GUI.Button(new Rect(320, 95, 80, 25), "Reconnect"))
        {
            if (!isConnected)
            {
                ConnectToMQTT();
            }
        }
    }
    
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && client != null && client.IsConnected)
        {
            client.Disconnect();
        }
    }
    
    void OnDestroy()
    {
        if (client != null && client.IsConnected)
        {
            PublishMessage("Unity Client Disconnecting");
            client.Disconnect();
        }
    }
}