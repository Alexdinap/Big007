using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using LobbyData = Unity.Services.Lobbies.Models.Lobby;

public sealed class RelayLobbyService : MonoBehaviour
{
    private const string RelayJoinCodeKey = "RelayJoinCode";
    private const float HeartbeatSeconds = 15f;

    public static RelayLobbyService Instance { get; private set; }

    public event Action<string> ErrorOccurred;

    public LobbyData CurrentLobby { get; private set; }
    public string LobbyCode => CurrentLobby != null ? CurrentLobby.LobbyCode : null;
    public bool IsHost { get; private set; }
    public bool IsBusy { get; private set; }

    private Coroutine heartbeatCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        StopHeartbeat();
        if (Instance == this)
            Instance = null;
    }

    private void OnApplicationQuit()
    {
        StopHeartbeat();
        if (NetworkSessionManager.Instance != null)
            _ = NetworkSessionManager.Instance.ShutdownAsync();

        if (CurrentLobby != null)
        {
            try
            {
                if (IsHost)
                    _ = Lobbies.Instance.DeleteLobbyAsync(CurrentLobby.Id);
                else
                    _ = Lobbies.Instance.RemovePlayerAsync(CurrentLobby.Id, AuthenticationService.Instance.PlayerId);
            }
            catch
            {
            }
        }
    }

    public async Task<bool> CreateRelayHostAsync(int maxPlayers, string lobbyName, string password = null)
    {
        if (IsBusy)
            return false;

        IsBusy = true;
        try
        {
            await EnsureServicesAsync();
            EnsureNetworkSessionManager();
            Allocation allocation = await Relay.Instance.CreateAllocationAsync(Mathf.Max(1, maxPlayers - 1));
            string joinCode = await Relay.Instance.GetJoinCodeAsync(allocation.AllocationId);

            var lobbyOptions = new CreateLobbyOptions
            {
                IsPrivate = false,
                Password = string.IsNullOrWhiteSpace(password) ? null : password,
                Data = new Dictionary<string, DataObject>
                {
                    {
                        RelayJoinCodeKey,
                        new DataObject(DataObject.VisibilityOptions.Member, joinCode)
                    }
                }
            };

            CurrentLobby = await Lobbies.Instance.CreateLobbyAsync(
                string.IsNullOrWhiteSpace(lobbyName) ? "Room" : lobbyName,
                Mathf.Clamp(maxPlayers, 2, 100),
                lobbyOptions);
            IsHost = true;

            RelayServerEndpoint endpoint = ChooseRelayEndpoint(allocation);
            if (NetworkSessionManager.Instance == null ||
                !NetworkSessionManager.Instance.StartRelayHost(
                    endpoint.Host,
                    (ushort)endpoint.Port,
                    allocation.AllocationIdBytes,
                    allocation.Key,
                    allocation.ConnectionData,
                    endpoint.Secure))
            {
                await CleanupFailedCreateAsync();
                return false;
            }

            StartHeartbeat();
            return true;
        }
        catch (Exception exception)
        {
            await CleanupFailedCreateAsync();
            ReportError(exception.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> JoinRelayLobbyAsync(string lobbyCode, string password = null)
    {
        if (IsBusy)
            return false;

        IsBusy = true;
        try
        {
            await EnsureServicesAsync();
            EnsureNetworkSessionManager();
            JoinLobbyByCodeOptions options = new JoinLobbyByCodeOptions
            {
                Password = string.IsNullOrWhiteSpace(password) ? null : password
            };

            CurrentLobby = await Lobbies.Instance.JoinLobbyByCodeAsync(lobbyCode.Trim(), options);
            IsHost = false;

            if (CurrentLobby.Data == null ||
                !CurrentLobby.Data.TryGetValue(RelayJoinCodeKey, out DataObject relayData) ||
                string.IsNullOrWhiteSpace(relayData.Value))
            {
                throw new InvalidOperationException("The lobby does not contain Relay connection data.");
            }

            JoinAllocation allocation = await Relay.Instance.JoinAllocationAsync(relayData.Value);
            RelayServerEndpoint endpoint = ChooseRelayEndpoint(allocation);
            if (NetworkSessionManager.Instance == null ||
                !NetworkSessionManager.Instance.StartRelayClient(
                    endpoint.Host,
                    (ushort)endpoint.Port,
                    allocation.AllocationIdBytes,
                    allocation.Key,
                    allocation.ConnectionData,
                    allocation.HostConnectionData,
                    endpoint.Secure,
                    password))
            {
                await LeaveSessionAsync();
                return false;
            }

            StartHeartbeat();
            return true;
        }
        catch (Exception exception)
        {
            await LeaveSessionAsync();
            ReportError(exception.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task LeaveSessionAsync()
    {
        StopHeartbeat();

        if (NetworkSessionManager.Instance != null)
            await NetworkSessionManager.Instance.ShutdownAsync();

        if (CurrentLobby != null)
        {
            try
            {
                if (IsHost)
                    await Lobbies.Instance.DeleteLobbyAsync(CurrentLobby.Id);
                else
                    await Lobbies.Instance.RemovePlayerAsync(CurrentLobby.Id, AuthenticationService.Instance.PlayerId);
            }
            catch (Exception exception)
            {
                ReportError(exception.Message);
            }
        }

        CurrentLobby = null;
        IsHost = false;
    }

    public async Task RefreshLobbyAsync()
    {
        if (CurrentLobby == null)
            return;

        try
        {
            CurrentLobby = await Lobbies.Instance.GetLobbyAsync(CurrentLobby.Id);
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    private async Task EnsureServicesAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private void EnsureNetworkSessionManager()
    {
        if (NetworkSessionManager.Instance == null)
            new GameObject("NetworkSessionManager").AddComponent<NetworkSessionManager>();
    }

    private RelayServerEndpoint ChooseRelayEndpoint(Allocation allocation)
    {
        return ChooseRelayEndpoint(allocation.ServerEndpoints);
    }

    private RelayServerEndpoint ChooseRelayEndpoint(JoinAllocation allocation)
    {
        return ChooseRelayEndpoint(allocation.ServerEndpoints);
    }

    private RelayServerEndpoint ChooseRelayEndpoint(List<RelayServerEndpoint> endpoints)
    {
        if (endpoints == null || endpoints.Count == 0)
            throw new InvalidOperationException("Relay did not return a server endpoint.");

        foreach (RelayServerEndpoint endpoint in endpoints)
        {
            if (endpoint.Network == RelayServerEndpoint.NetworkOptions.Udp &&
                endpoint.ConnectionType == RelayServerEndpoint.ConnectionTypeDtls)
                return endpoint;
        }

        foreach (RelayServerEndpoint endpoint in endpoints)
        {
            if (endpoint.Network == RelayServerEndpoint.NetworkOptions.Udp)
                return endpoint;
        }

        return endpoints[0];
    }

    private void StartHeartbeat()
    {
        StopHeartbeat();
        heartbeatCoroutine = StartCoroutine(Heartbeat());
    }

    private void StopHeartbeat()
    {
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = null;
        }
    }

    private System.Collections.IEnumerator Heartbeat()
    {
        while (CurrentLobby != null)
        {
            yield return new WaitForSecondsRealtime(HeartbeatSeconds);
            if (CurrentLobby == null)
                yield break;

            _ = SendHeartbeatAsync();
        }
    }

    private async Task SendHeartbeatAsync()
    {
        try
        {
            await Lobbies.Instance.SendHeartbeatPingAsync(CurrentLobby.Id);
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    private async Task CleanupFailedCreateAsync()
    {
        StopHeartbeat();
        if (NetworkSessionManager.Instance != null)
            await NetworkSessionManager.Instance.ShutdownAsync();

        if (CurrentLobby != null)
        {
            try
            {
                await Lobbies.Instance.DeleteLobbyAsync(CurrentLobby.Id);
            }
            catch (Exception exception)
            {
                ReportError(exception.Message);
            }
        }

        CurrentLobby = null;
        IsHost = false;
    }

    private void ReportError(string message)
    {
        Debug.LogError($"[RelayLobbyService] {message}");
        ErrorOccurred?.Invoke(message);
    }
}
