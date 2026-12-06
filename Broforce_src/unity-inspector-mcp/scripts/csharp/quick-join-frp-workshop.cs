// #name Quick Join FRP Workshop
// #description Query the configured FRP host and join its actual Workshop room through the native connection layer.
// #tags workshop, online, frp, join
// #args workshopId: Expected downloaded Workshop ID
// #args sceneName: Expected scene
// #args hostId: Expected FrpDirectLayer host identity
public static class QuickJoinFrpWorkshop
{
    static object ReadTransport(string name)
    {
        var transport = Connect.Layer.GetType().GetField("_transport",
            (System.Reflection.BindingFlags)36).GetValue(Connect.Layer);
        return transport.GetType().GetProperty(name,
            (System.Reflection.BindingFlags)36).GetValue(transport, null);
    }
    public static void Main()
    {
        // Offline host authority is independent of the configured FRP transport role.
        if (Connect.Layer.GetType().FullName != "CustomMapMultiplayer.FrpDirectLayer" ||
            !Connect.IsOffline || Connect.Layer.Room != null || (bool)ReadTransport("IsHost"))
            throw new System.InvalidOperationException("FRP Client must be outside a room before joining");
        var obj = new UnityEngine.GameObject("UnityInspector.QuickJoinFrpWorkshopRunner");
        UnityEngine.Object.DontDestroyOnLoad(obj);
        ScriptContext.GameObjects.Add(obj);
        var runner = obj.AddComponent<Runner>();
        runner.map = ScriptContext.GetArg("workshopId", "");
        runner.scene = ScriptContext.GetArg("sceneName", "");
        runner.host = ScriptContext.GetArg("hostId", "");
    }
    private sealed class Runner : UnityEngine.MonoBehaviour
    {
        internal string map, scene, host;
        float deadline, nextQuery;
        bool joined;
        void Start() { deadline = UnityEngine.Time.realtimeSinceStartup + 120f; }
        string Read(RoomInfo room, string name)
        {
            return System.Convert.ToString(room.GetType().GetProperty(name,
                (System.Reflection.BindingFlags)60).GetValue(room, null));
        }
        void Update()
        {
            try
            {
                var now = UnityEngine.Time.realtimeSinceStartup;
                if (now >= deadline) throw new System.TimeoutException("FRP query/join/Workshop load timed out");
                if (joined)
                {
                    if (!Connect.IsOffline && !Connect.IsHost && Connect.Layer.Room != null &&
                        Connect.Layer.IsOnlineRoomReady && Connect.Layer.Host == host &&
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene &&
                        GameState.Instance != null && GameState.Instance.customLevelID == map &&
                        HeroController.GetLocalPlayerCount() > 0)
                    {
                        ScriptContext.Logger("FRP Workshop client loaded; host=" + Connect.Layer.Host);
                        UnityEngine.Object.Destroy(gameObject);
                    }
                    return;
                }
                if (!Connect.Layer.ReadyToFindLobby) return;
                var remote = System.Convert.ToString(ReadTransport("RemoteMachineId"));
                if (string.IsNullOrEmpty(remote))
                {
                    if (now >= nextQuery) { Connect.Layer.FindLobby(); nextQuery = now + 2f; }
                    return;
                }
                if ("frp-direct:" + remote != host)
                    throw new System.InvalidOperationException("FRP host identity mismatch");
                foreach (var room in ConnectionLayer.LobbyList)
                {
                    if (room.GetType().Name != "FrpDirectRoomInfo") continue;
                    if (Read(room, "WorkshopId") != map || Read(room, "WorkshopScene") != scene)
                        throw new System.InvalidOperationException("FRP room Workshop metadata differs");
                    if (Read(room, "WorkshopReady") != "True") continue;
                    if (!room.HasSpace || !room.HasSameVersion())
                        throw new System.InvalidOperationException("FRP room full or network version mismatch");
                    Connect.CurrentMultiplayerMode = Utility.MultiplayerPlayMode.Online;
                    ConnectionLayer.queryCancelled = true;
                    Connect.Layer.JoinLobby(room, -1, null, null);
                    joined = true;
                    ScriptContext.Logger("Requested native FRP room join; host=" + host);
                    return;
                }
                if (now >= nextQuery) { Connect.Layer.FindLobby(); nextQuery = now + 2f; }
            }
            catch (System.Exception error)
            {
                ScriptContext.Logger("FRP Workshop join failed: " + error);
                UnityEngine.Object.Destroy(gameObject);
            }
        }
    }
}
