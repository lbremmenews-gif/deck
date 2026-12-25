// Le jeu en ligne sans Internet ni Unity : Netcode, les sessions et le relais, refaits juste assez pour que l'hôte et un invité jouent ensemble.
// Chacun est un programme à part, comme sur deux machines ; une prise locale les relie, et ils avancent image par image, au même pas.
// adapte.py ajoute au début de chaque [Rpc] de NetTable un appel à Fil.Ici, qui l'envoie à l'autre machine (Netcode le fait en compilant).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Netcode
{
    public enum SendTo { Owner, NotOwner, Server, NotServer, Me, NotMe, Everyone, ClientsAndHost, Authority, NotAuthority, SpecifiedInParams }
    public enum RpcTargetUse { Temp, Persistent }
    [AttributeUsage(AttributeTargets.Method)] public class RpcAttribute : Attribute { public RpcAttribute(SendTo target) { } }
    public class BaseRpcTarget { public ulong id; }
    public struct RpcReceiveParams { public ulong SenderClientId; }
    public struct RpcSendParams { public BaseRpcTarget Target; }
    public struct RpcParams
    {
        public RpcSendParams Send; public RpcReceiveParams Receive;
        public static implicit operator RpcParams(BaseRpcTarget t) => new RpcParams { Send = new RpcSendParams { Target = t } };
    }
    public class RpcTarget { public BaseRpcTarget Single(ulong id, RpcTargetUse use) => new BaseRpcTarget { id = id }; }

    public class NetworkObject : MonoBehaviour
    {
        public bool IsSpawned { get; private set; }
        /// <summary>L'hôte crée l'objet chez lui, puis chez chaque invité présent (un seul objet réseau dans ce jeu : la table).</summary>
        public void Spawn(bool destroyWithScene = false)
        {
            NetworkManager.Singleton.Spawned = this;
            foreach (ulong id in NetworkManager.Singleton.ConnectedClientsIds) if (id != 0) Prise.Dis(id, Prise.Mot.Objet);
            Wake();
        }
        internal void Wake()
        {
            IsSpawned = true;
            gameObject.SetActive(true);   // le préfabriqué attend, éteint, hors de la scène
            foreach (NetworkBehaviour b in GetComponents<NetworkBehaviour>()) b.OnNetworkSpawn();
        }
        internal void Sleep()
        {
            foreach (NetworkBehaviour b in GetComponents<NetworkBehaviour>()) b.OnNetworkDespawn();
            IsSpawned = false;
            Destroy(gameObject);
        }
    }

    public class NetworkBehaviour : MonoBehaviour
    {
        public NetworkManager NetworkManager => NetworkManager.Singleton;
        public bool IsServer => NetworkManager.Singleton.IsServer;
        public bool IsHost => IsServer;
        public bool IsClient => NetworkManager.Singleton.IsClient;
        public NetworkObject NetworkObject => GetComponent<NetworkObject>();
        public bool IsSpawned => NetworkObject.IsSpawned;
        public RpcTarget RpcTarget { get; } = new RpcTarget();
        public virtual void OnNetworkSpawn() { }
        public virtual void OnNetworkDespawn() { }
        public virtual void OnDestroy() { }
    }

    public class NetworkManager : MonoBehaviour
    {
        public const ulong ServerClientId = 0;
        public static NetworkManager Singleton { get; private set; }
        public GameObject Table;   // le préfabriqué de la table (dans Unity : la liste des objets réseau)
        public ulong LocalClientId { get; private set; }
        public string DisconnectReason { get; private set; } = "";
        public bool IsServer { get; private set; }
        public bool IsHost => IsServer;
        public bool IsClient { get; private set; }
        public bool IsListening { get; private set; }
        public bool IsConnectedClient { get; private set; }
        public bool ShutdownInProgress { get; private set; }
        public IReadOnlyList<ulong> ConnectedClientsIds => _ids;
        public event Action OnServerStarted;
        public event Action<bool> OnClientStopped;
        public event Action<ulong> OnClientConnectedCallback, OnClientDisconnectCallback;
        internal NetworkObject Spawned;

        private readonly List<ulong> _ids = new List<ulong>();
        private ulong _last;
        private string _code = "";
        private TaskCompletionSource<bool> _joining;

        private void Awake() => Singleton = this;
        private void Update() { if (ShutdownInProgress) Stop(); }   // Netcode aussi ne s'arrête qu'à l'image suivante

        internal void StartHost(string code)
        {
            if (IsListening) throw new InvalidOperationException("le réseau tourne déjà");
            _code = code; _last = 0; LocalClientId = 0; DisconnectReason = "";
            IsServer = IsClient = IsListening = IsConnectedClient = true;
            _ids.Clear(); _ids.Add(0);
            OnServerStarted?.Invoke();
            OnClientConnectedCallback?.Invoke(0);
        }

        internal Task StartClient(string code)
        {
            if (IsListening) throw new InvalidOperationException("le réseau tourne déjà");
            DisconnectReason = ""; IsClient = IsListening = true;
            _joining = new TaskCompletionSource<bool>();
            Prise.Dis(0, Prise.Mot.Bonjour, code);
            return _joining.Task;
        }

        public void Shutdown(bool discardMessageQueue = false) { if (IsListening) ShutdownInProgress = true; }

        public void DisconnectClient(ulong id) => DisconnectClient(id, "");
        public void DisconnectClient(ulong id, string reason)
        {
            if (!_ids.Remove(id)) return;
            Prise.Dis(id, Prise.Mot.Dehors, reason ?? "");
            OnClientDisconnectCallback?.Invoke(id);
        }

        private void Stop()
        {
            bool host = IsServer;
            if (host) foreach (ulong id in _ids.Where(i => i != 0)) Prise.Dis(id, Prise.Mot.Dehors, "");
            else if (IsConnectedClient) Prise.Dis(0, Prise.Mot.Adieu);
            ShutdownInProgress = IsServer = IsClient = IsListening = IsConnectedClient = false;
            _ids.Clear();
            if (Spawned != null) Spawned.Sleep();
            Spawned = null;
            OnClientStopped?.Invoke(host);
        }

        // ---------------------------------------------------------------- ce qui arrive de l'autre machine (Prise)

        internal bool Knock(string code, out ulong id)
        {
            id = 0;
            if (!IsServer || code != _code) return false;
            id = ++_last;
            return true;
        }
        internal void Welcome(ulong id)
        {
            _ids.Add(id);
            Prise.Dis(id, Prise.Mot.Bienvenue, id.ToString());
            if (Spawned != null) Prise.Dis(id, Prise.Mot.Objet);
            OnClientConnectedCallback?.Invoke(id);
        }
        internal void Gone(ulong id) { if (_ids.Remove(id)) OnClientDisconnectCallback?.Invoke(id); }
        internal void Welcomed(ulong id) { LocalClientId = id; IsConnectedClient = true; _joining?.TrySetResult(true); }
        internal void Refused(string why) { IsClient = IsListening = false; _joining?.TrySetException(new Exception(why)); }
        internal void SpawnHere()
        {
            Spawned = Instantiate(Table).GetComponent<NetworkObject>();
            Spawned.Wake();
            OnClientConnectedCallback?.Invoke(LocalClientId);
        }
        internal void ThrownOut(string why) { if (!IsListening || IsServer) return; DisconnectReason = why; IsConnectedClient = false; Stop(); }
    }

    /// <summary>Le passage des [Rpc] : d'ici vers l'autre machine, ou de l'autre machine vers ici.</summary>
    public static class Fil
    {
        private static bool _arrives;
        public static int Sent;
        /// <summary>Le poids des messages partis, par RPC : (combien, octets, le plus lourd).</summary>
        public static readonly SortedDictionary<string, (int n, long bytes, int most)> Weight = new SortedDictionary<string, (int, long, int)>();

        /// <summary>Vrai : la méthode s'exécute ici (le message vient d'arriver, ou il est pour cette machine). Faux : elle vient de partir.</summary>
        public static bool Ici(NetworkBehaviour b, string name, SendTo to, ref RpcParams rpc, params object[] args)
        {
            if (_arrives) { _arrives = false; return true; }
            NetworkManager nm = NetworkManager.Singleton;
            ulong target = to == SendTo.Server ? NetworkManager.ServerClientId : to == SendTo.SpecifiedInParams ? rpc.Send.Target.id : throw new NotSupportedException("[Rpc] vers " + to);
            if (target == nm.LocalClientId) { rpc.Receive.SenderClientId = target; return true; }
            int size = Prise.Appelle(target, name, args);
            Sent++;
            Weight.TryGetValue(name, out var w);
            Weight[name] = (w.n + 1, w.bytes + size, Math.Max(w.most, size));
            return false;
        }

        internal static void Arrive(ulong from, string name, object[] args)
        {
            NetworkObject table = NetworkManager.Singleton.Spawned;
            if (table == null) return;   // la table vient de se fermer
            foreach (NetworkBehaviour b in table.GetComponents<NetworkBehaviour>())
            {
                MethodInfo m = b.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) continue;
                _arrives = true;
                try { m.Invoke(b, args.Append(new RpcParams { Receive = new RpcReceiveParams { SenderClientId = from } }).ToArray()); }
                catch (TargetInvocationException x) { Moteur.Errors++; Debug.LogError(name + " : " + x.InnerException); }
                finally { _arrives = false; }
                return;
            }
        }
    }

    /// <summary>
    /// La prise entre l'hôte et ses invités. À chaque image, chacun dit ce qu'il avait à dire et attend ce que l'autre avait à dire : les deux
    /// programmes restent au même pas, et l'essai se rejoue pareil. Retard : les messages arrivent quelques images plus tard, comme par Internet ;
    /// Accroc : de temps en temps, plus rien n'arrive pendant une demi-seconde, puis tout arrive d'un coup (un paquet perdu, redemandé).
    /// </summary>
    public static class Prise
    {
        public enum Mot : byte { Bonjour, Bienvenue, Refus, Objet, Appel, Dehors, Adieu }

        private sealed class Lien
        {
            public Stream flux; public BinaryReader lit; public ulong id; public bool mort; public int etape;
            public MemoryStream dit = new MemoryStream(); public int mots;
            public readonly Queue<(int, byte[])> attend = new Queue<(int, byte[])>();
        }

        private static readonly List<Lien> _liens = new List<Lien>();
        private static bool _hote;
        private static int _image;
        /// <summary>Le retard des messages, en images, et l'accroc : une demi-seconde de silence toutes les N secondes (0 : jamais).</summary>
        public static int Retard, Accroc;
        /// <summary>Où en est l'essai sur cette machine, et sur la plus en retard des autres : elles s'attendent avant chaque mini-jeu (Plans.EnLigne.cs).</summary>
        public static int Etape;
        public static int EtapeDesAutres => _liens.Min(l => l.mort ? int.MaxValue : l.etape);

        public static void Ouvre(bool hote, int port, int invites)
        {
            _hote = hote;
            if (!hote)
            {
                var c = new TcpClient();
                for (int k = 0; ; k++) try { c.Connect(IPAddress.Loopback, port); break; } catch (SocketException) when (k < 600) { Thread.Sleep(100); }
                Lie(c);
                return;
            }
            var l = new TcpListener(IPAddress.Loopback, port);
            l.Start();
            for (int i = 0; i < invites; i++) Lie(l.AcceptTcpClient());
            l.Stop();
        }

        private static void Lie(TcpClient c) { c.NoDelay = true; Stream s = c.GetStream(); _liens.Add(new Lien { flux = s, lit = new BinaryReader(new BufferedStream(s, 1 << 16)) }); }

        private static Lien Vers(ulong id) => _hote ? _liens.FirstOrDefault(l => l.id == id && !l.mort) : _liens.FirstOrDefault(l => !l.mort);

        internal static void Dis(ulong id, Mot mot, string texte = "") { if (Vers(id) is Lien l) Pose(l, w => { w.Write((byte)mot); w.Write(texte); }); }

        internal static int Appelle(ulong id, string nom, object[] args)
        {
            if (!(Vers(id) is Lien l)) return 0;
            return Pose(l, w =>
            {
                w.Write((byte)Mot.Appel); w.Write(nom); w.Write((byte)args.Length);
                foreach (object a in args)
                    switch (a)
                    {
                        case null: w.Write('0'); break;
                        case string s: w.Write('s'); w.Write(s); break;
                        case int i: w.Write('i'); w.Write(i); break;
                        case bool b: w.Write('b'); w.Write(b); break;
                        case float f: w.Write('f'); w.Write(f); break;
                        case byte[] o: w.Write('o'); w.Write(o.Length); w.Write(o); break;
                        default: throw new NotSupportedException(nom + " : " + a.GetType().Name + " ne voyage pas dans un [Rpc] ici");
                    }
            });
        }

        private static int Pose(Lien l, Action<BinaryWriter> ecrit)
        {
            var m = new MemoryStream(); var w = new BinaryWriter(m); ecrit(w); w.Flush();
            var d = new BinaryWriter(l.dit); d.Write((int)m.Length); d.Write(m.ToArray()); d.Flush(); l.mots++;
            return (int)m.Length;
        }

        /// <summary>Une image : ce que j'ai dit part, ce qu'on m'a dit arrive.</summary>
        public static void Image()
        {
            _image++;
            var envois = new List<Task>();
            foreach (Lien l in _liens.Where(l => !l.mort))
            {
                byte[] corps = l.dit.ToArray(); var paquet = new byte[8 + corps.Length];
                BitConverter.TryWriteBytes(paquet, l.mots); BitConverter.TryWriteBytes(paquet.AsSpan(4), Etape); corps.CopyTo(paquet, 8);
                l.dit = new MemoryStream(); l.mots = 0;
                envois.Add(l.flux.WriteAsync(paquet, 0, paquet.Length));
            }
            bool silence = Accroc > 0 && _image % (Accroc * 60) > Accroc * 60 - 30;
            foreach (Lien l in _liens.Where(l => !l.mort).ToArray())
            {
                try
                {
                    int mots = l.lit.ReadInt32(); l.etape = l.lit.ReadInt32();
                    for (int i = 0; i < mots; i++) l.attend.Enqueue((_image + Retard, l.lit.ReadBytes(l.lit.ReadInt32())));
                }
                catch (Exception x) when (x is IOException || x is ObjectDisposedException) { l.mort = true; }
                while (l.attend.Count > 0 && (l.mort || !silence && l.attend.Peek().Item1 <= _image)) Entend(l, l.attend.Dequeue().Item2);
                if (l.mort) { if (_hote) NetworkManager.Singleton.Gone(l.id); else NetworkManager.Singleton.ThrownOut(""); }
            }
            try { Task.WaitAll(envois.ToArray()); } catch (AggregateException) { }   // l'autre vient de fermer
        }

        private static void Entend(Lien l, byte[] mot)
        {
            NetworkManager nm = NetworkManager.Singleton;
            var r = new BinaryReader(new MemoryStream(mot));
            var quoi = (Mot)r.ReadByte();
            if (quoi == Mot.Appel)
            {
                string nom = r.ReadString(); var args = new object[r.ReadByte()];
                for (int i = 0; i < args.Length; i++)
                {
                    char c = r.ReadChar();
                    args[i] = c == 's' ? r.ReadString() : c == 'i' ? r.ReadInt32() : c == 'b' ? r.ReadBoolean() : c == 'f' ? r.ReadSingle() : c == 'o' ? r.ReadBytes(r.ReadInt32()) : (object)null;
                }
                if (_hote ? nm.ConnectedClientsIds.Contains(l.id) : nm.IsConnectedClient) Fil.Arrive(l.id, nom, args);
                return;
            }
            string texte = r.ReadString();
            switch (quoi)
            {
                case Mot.Bonjour:
                    if (nm.Knock(texte, out ulong id)) { l.id = id; nm.Welcome(id); }
                    else Pose(l, w => { w.Write((byte)Mot.Refus); w.Write("aucune table ne porte ce code"); });
                    break;
                case Mot.Bienvenue: nm.Welcomed(ulong.Parse(texte)); break;
                case Mot.Refus: nm.Refused(texte); break;
                case Mot.Objet: nm.SpawnHere(); break;
                case Mot.Dehors: nm.ThrownOut(texte); break;
                case Mot.Adieu: nm.Gone(l.id); break;
            }
        }
    }

    /// <summary>Ce qui reprend après un « await » revient dans la boucle du jeu, à l'image suivante, comme dans Unity.</summary>
    public sealed class Pompe : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback, object)> _file = new ConcurrentQueue<(SendOrPostCallback, object)>();
        public override void Post(SendOrPostCallback d, object state) => _file.Enqueue((d, state));
        public override void Send(SendOrPostCallback d, object state) => d(state);
        public void Passe() { for (int n = _file.Count; n > 0 && _file.TryDequeue(out var x); n--) x.Item1(x.Item2); }
    }
}
namespace Unity.Services.Core
{
    public enum ServicesInitializationState { Uninitialized, Initializing, Initialized }
    public class InitializationOptions { }
    public static class UnityServices
    {
        public static ServicesInitializationState State { get; private set; }
        public static Task InitializeAsync() => InitializeAsync(null);
        public static Task InitializeAsync(InitializationOptions o) { State = ServicesInitializationState.Initialized; return Task.CompletedTask; }
    }
}
namespace Unity.Services.Authentication
{
    public interface IAuthenticationService { bool IsSignedIn { get; } string PlayerId { get; } Task SignInAnonymouslyAsync(); void SwitchProfile(string p); }
    public static class AuthenticationService
    {
        private sealed class Personne : IAuthenticationService
        {
            public bool IsSignedIn { get; private set; }
            public string PlayerId => "nuage";
            public Task SignInAnonymouslyAsync() { IsSignedIn = true; return Task.CompletedTask; }
            public void SwitchProfile(string p) { }
        }
        public static IAuthenticationService Instance { get; } = new Personne();
    }
    public static class ProfileOptions { public static Core.InitializationOptions SetProfile(this Core.InitializationOptions o, string p) => o; }
}
namespace Unity.Services.Multiplayer
{
    using Unity.Netcode;
    public interface ISession { string Code { get; } string Id { get; } Task LeaveAsync(); }
    public interface IHostSession : ISession { }
    public class SessionOptions { public int MaxPlayers { get; set; } public bool IsPrivate { get; set; } public string Name { get; set; } }
    public static class SessionNetwork { public static T WithRelayNetwork<T>(this T o, string region = null) where T : SessionOptions => o; }
    public interface IMultiplayerService { Task<IHostSession> CreateSessionAsync(SessionOptions o); Task<ISession> JoinSessionByCodeAsync(string code); }
    public static class MultiplayerService
    {
        private sealed class Seance : IHostSession
        {
            public string Code { get; set; }
            public string Id => "table " + Code;
            public Task LeaveAsync() { NetworkManager.Singleton.Shutdown(); return Task.CompletedTask; }
        }
        private sealed class Service : IMultiplayerService
        {
            private int _n;
            public Task<IHostSession> CreateSessionAsync(SessionOptions o)
            {
                string code = "NUAGE" + (char)('A' + _n++ % 26);
                NetworkManager.Singleton.StartHost(code);
                return Task.FromResult<IHostSession>(new Seance { Code = code });
            }
            public async Task<ISession> JoinSessionByCodeAsync(string code)
            {
                await NetworkManager.Singleton.StartClient(code);
                return new Seance { Code = code };
            }
        }
        public static IMultiplayerService Instance { get; } = new Service();
    }
}
