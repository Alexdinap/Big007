using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public sealed class NetworkSessionManager : MonoBehaviour
{
    public static NetworkSessionManager Instance { get; private set; }

    public event Action<string> ErrorOccurred;
    public event Action<bool> SessionStateChanged;

    public NetworkManager NetworkManager { get; private set; }
    public UnityTransport Transport { get; private set; }
    public bool IsRunning => NetworkManager != null && NetworkManager.IsListening;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureNetworkManager();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool StartLanHost(ushort port = 7777)
    {
        try
        {
            EnsureNetworkManager();
            ConfigureLan("0.0.0.0", port);
            bool started = NetworkManager.StartHost();
            SessionStateChanged?.Invoke(started);
            if (!started)
                ReportError("The LAN host could not be started.");
            return started;
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
            return false;
        }
    }

    public bool StartLanClient(string address, ushort port = 7777)
    {
        try
        {
            EnsureNetworkManager();
            ConfigureLan(address, port);
            bool started = NetworkManager.StartClient();
            SessionStateChanged?.Invoke(started);
            if (!started)
                ReportError("The LAN client could not be started.");
            return started;
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
            return false;
        }
    }

    public bool StartRelayHost(string ipv4Address, ushort port, byte[] allocationId,
        byte[] key, byte[] connectionData, bool isSecure = false)
    {
        try
        {
            EnsureNetworkManager();
            Transport.SetHostRelayData(ipv4Address, port, allocationId, key, connectionData, isSecure);
            bool started = NetworkManager.StartHost();
            SessionStateChanged?.Invoke(started);
            if (!started)
                ReportError("The Relay host could not be started.");
            return started;
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
            return false;
        }
    }

    public bool StartRelayClient(string ipv4Address, ushort port, byte[] allocationId,
        byte[] key, byte[] connectionData, byte[] hostConnectionData, bool isSecure = false)
    {
        try
        {
            EnsureNetworkManager();
            Transport.SetClientRelayData(ipv4Address, port, allocationId, key, connectionData,
                hostConnectionData, isSecure);
            bool started = NetworkManager.StartClient();
            SessionStateChanged?.Invoke(started);
            if (!started)
                ReportError("The Relay client could not be started.");
            return started;
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
            return false;
        }
    }

    public async Task ShutdownAsync()
    {
        try
        {
            if (NetworkManager != null && NetworkManager.IsListening)
                NetworkManager.Shutdown();

            await Task.Yield();
            SessionStateChanged?.Invoke(false);
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    private void ConfigureLan(string address, ushort port)
    {
        Transport.SetConnectionData(address, port);
    }

    private void EnsureNetworkManager()
    {
        if (NetworkManager == null)
            NetworkManager = FindAnyObjectByType<NetworkManager>();

        if (NetworkManager == null)
        {
            var networkObject = new GameObject("NetworkManager");
            NetworkManager = networkObject.AddComponent<NetworkManager>();
            networkObject.AddComponent<UnityTransport>();
        }

        if (NetworkManager.gameObject.scene.IsValid())
            DontDestroyOnLoad(NetworkManager.gameObject);

        Transport = NetworkManager.GetComponent<UnityTransport>();
        if (Transport == null)
            Transport = NetworkManager.gameObject.AddComponent<UnityTransport>();

        if (NetworkManager.NetworkConfig == null)
            NetworkManager.NetworkConfig = new NetworkConfig();

        NetworkManager.NetworkConfig.NetworkTransport = Transport;
    }

    private void ReportError(string message)
    {
        Debug.LogError($"[NetworkSessionManager] {message}");
        ErrorOccurred?.Invoke(message);
    }
}
