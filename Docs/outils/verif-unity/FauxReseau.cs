// De faux types pour Netcode, Unity Services et Relay (paquets qu'on ne peut pas télécharger hors du PC) : juste ce que Scripts/Net utilise,
// pour que verif.sh compile aussi ce dossier. Signatures de Netcode for GameObjects 2 et de Multiplayer Services 2 ; rien ne marche ici.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Netcode
{
    public enum SendTo { Owner, NotOwner, Server, NotServer, Me, NotMe, Everyone, ClientsAndHost, Authority, NotAuthority, SpecifiedInParams }
    public enum RpcTargetUse { Temp, Persistent }
    [AttributeUsage(AttributeTargets.Method)] public class RpcAttribute : Attribute { public RpcAttribute(SendTo target) { } }
    public class BaseRpcTarget { }
    public struct RpcReceiveParams { public ulong SenderClientId; }
    public struct RpcSendParams { public BaseRpcTarget Target; }
    public struct RpcParams
    {
        public RpcSendParams Send; public RpcReceiveParams Receive;
        public static implicit operator RpcParams(BaseRpcTarget t) => default;
    }
    public class RpcTarget { public BaseRpcTarget Single(ulong id, RpcTargetUse use) => null; }
    public class NetworkObject : MonoBehaviour { public void Spawn(bool destroyWithScene = false) { } public bool IsSpawned => false; }
    public class NetworkBehaviour : MonoBehaviour
    {
        public bool IsServer => false; public bool IsHost => false; public bool IsClient => false; public bool IsSpawned => false;
        public NetworkManager NetworkManager => null; public NetworkObject NetworkObject => null; public RpcTarget RpcTarget => null;
        public virtual void OnNetworkSpawn() { } public virtual void OnNetworkDespawn() { } public virtual void OnDestroy() { }
    }
    public class NetworkManager : MonoBehaviour
    {
        public const ulong ServerClientId = 0;
        public static NetworkManager Singleton => null;
        public ulong LocalClientId => 0; public string DisconnectReason => "";
        public bool IsServer => false; public bool IsHost => false; public bool IsClient => false; public bool IsListening => false;
        public bool IsConnectedClient => false; public bool ShutdownInProgress => false;
        public IReadOnlyList<ulong> ConnectedClientsIds => null;
        public event Action OnServerStarted; public event Action<bool> OnClientStopped;
        public event Action<ulong> OnClientConnectedCallback, OnClientDisconnectCallback;
        public void Shutdown(bool discardMessageQueue = false) { }
        public void DisconnectClient(ulong id) { } public void DisconnectClient(ulong id, string reason) { }
    }
}
namespace Unity.Services.Core
{
    public enum ServicesInitializationState { Uninitialized, Initializing, Initialized }
    public class InitializationOptions { }
    public static class UnityServices
    {
        public static ServicesInitializationState State => default;
        public static Task InitializeAsync() => null; public static Task InitializeAsync(InitializationOptions o) => null;
    }
}
namespace Unity.Services.Authentication
{
    public interface IAuthenticationService { bool IsSignedIn { get; } string PlayerId { get; } Task SignInAnonymouslyAsync(); void SwitchProfile(string p); }
    public static class AuthenticationService { public static IAuthenticationService Instance => null; }
    public static class ProfileOptions { public static Core.InitializationOptions SetProfile(this Core.InitializationOptions o, string p) => o; }
}
namespace Unity.Services.Multiplayer
{
    public interface ISession { string Code { get; } string Id { get; } Task LeaveAsync(); }
    public interface IHostSession : ISession { }
    public class SessionOptions { public int MaxPlayers { get; set; } public bool IsPrivate { get; set; } public string Name { get; set; } }
    public static class SessionNetwork { public static T WithRelayNetwork<T>(this T o, string region = null) where T : SessionOptions => o; }
    public interface IMultiplayerService { Task<IHostSession> CreateSessionAsync(SessionOptions o); Task<ISession> JoinSessionByCodeAsync(string code); }
    public static class MultiplayerService { public static IMultiplayerService Instance => null; }
}
