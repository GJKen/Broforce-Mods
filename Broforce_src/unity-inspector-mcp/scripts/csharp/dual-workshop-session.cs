// #name Dual Workshop Session
// #description Read connection identity and apply in-memory Workshop/network configuration for the dual launcher.
// #tags workshop, online, frp
public static class DualWorkshopSession
{
    static readonly System.Reflection.BindingFlags Flags = (System.Reflection.BindingFlags)60;
    static System.Type Plugin;
    static System.Type Diagnostics;
    static object Settings;
    public static void Main()
    {
        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            if (assembly.GetName().Name == "CustomMapMultiplayer")
            {
                Plugin = assembly.GetType("CustomMapMultiplayer.Plugin");
                Diagnostics = assembly.GetType("CustomMapMultiplayer.HarmonyDiagnostics");
            }
        if (Plugin == null) throw new System.InvalidOperationException("CustomMapMultiplayer is not loaded");
        Settings = Plugin.GetProperty("Settings", Flags).GetValue(null, null);
        System.AppDomain.CurrentDomain.SetData("UnityInspector.DualWorkshop", typeof(DualWorkshopSession));
    }
    static object Get(object target, string name)
    {
        var type = target as System.Type ?? target.GetType();
        var instance = target is System.Type ? null : target;
        var field = type.GetField(name, Flags);
        return field != null ? field.GetValue(instance) : type.GetProperty(name, Flags).GetValue(instance, null);
    }
    static string Text(object target, string name) { return System.Convert.ToString(Get(target, name)); }
    static void Set(string name, object value) { Settings.GetType().GetField(name, Flags).SetValue(Settings, value); }
    public static string[] Read()
    {
        var layer = Connect.Layer;
        var manager = Plugin.Assembly.GetType("CustomMapMultiplayer.FrpDirectNetworkManager");
        var transport = Get(manager, "_transport");
        return new string[] {
            Connect.IsHost.ToString(), Connect.IsOffline.ToString(), layer.GetType().Name,
            layer is SteamLayer ? ((SteamLayer)layer).LobbySteamId.ToString() : "",
            layer.Room == null ? "" : layer.Host, Text(Diagnostics, "_worldEpoch"),
            GameState.Instance == null ? "" : GameState.Instance.customLevelID,
            HeroController.GetLocalPlayerCount().ToString(), layer.IsOnlineRoomReady.ToString(),
            Text(Settings, "WorkshopId"), Text(Settings, "WorkshopSceneName"),
            Text(Settings, "FrpDirectServerEndpoint"), Text(Settings, "FrpDirectRole"),
            transport == null ? "" : Text(transport, "_remoteEndpoint"),
            transport == null ? "" : Text(transport, "Status"), Text(Settings, "FrpDirectLocalPort")
        };
    }
    public static string ValidateMap(string id)
    {
        var idType = HarmonyLib.AccessTools.TypeByName("Steamworks.PublishedFileId_t");
        var publishedId = System.Activator.CreateInstance(idType, new object[] { ulong.Parse(id) });
        var state = Diagnostics.GetMethod("GetWorkshopMapLocalState", Flags).Invoke(null,
            new object[] { publishedId }).ToString();
        if (state == "InstalledReadable") return state;
        // Broforce also supports legacy RemoteStorage UGC, which has no installed
        // folder after restart. Require subscription, then let the native loader
        // download/read it; the launcher still waits for the actual map on both peers.
        if (state != "NotInstalled") throw new System.InvalidOperationException("Workshop " + id + ": " + state);
        object[] args = { null, null };
        if (!(bool)Diagnostics.GetMethod("TryGetSubscribedWorkshopItems", Flags).Invoke(null, args))
            throw new System.InvalidOperationException("Cannot read Workshop subscriptions: " + args[1]);
        foreach (var item in (System.Collections.IEnumerable)args[0])
        {
            object[] values = { item, 0UL };
            if ((bool)Diagnostics.GetMethod("TryGetPublishedFileId", Flags).Invoke(null, values)
                && (ulong)values[1] == ulong.Parse(id)) return "Subscribed; native legacy UGC load required";
        }
        throw new System.InvalidOperationException("Workshop " + id + " is not subscribed or installed readable");
    }
    public static bool SkipSave() { return false; }
    public static string Configure(string mode, string id, string scene, string role, string endpoint)
    {
        if (!Connect.IsOffline || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
            throw new System.InvalidOperationException("Leave normally to MainMenu before configuring");
        // Map loading records usage through SaveSettings. Suppress that automatic save only
        // during the launcher; unloading this helper removes its Harmony patch.
        ScriptContext.Harmony.Patch(Plugin.GetMethod("SaveSettings", Flags),
            prefix: new HarmonyLib.HarmonyMethod(typeof(DualWorkshopSession).GetMethod("SkipSave")));
        Set("WorkshopId", id); Set("WorkshopSceneName", scene); Set("EnableOnlineWorkshopInjection", true);
        Set("EnableFrpDirect", mode == "frp"); Set("EnableFrpDirectPrototype", mode == "frp");
        Set("EnableFrpDirectGameLayer", mode == "frp");
        if (mode == "frp")
        {
            Set("FrpDirectRole", role);
            if (role == "host") Set("FrpDirectPlayerLimit", 3);
            else Set("FrpDirectServerEndpoint", endpoint);
        }
        Plugin.GetMethod("ApplyFrpDirectSettings", Flags).Invoke(null, new object[] { false });
        return "Applied in memory; settings were not saved";
    }
    public static void Unload()
    {
        System.AppDomain.CurrentDomain.SetData("UnityInspector.DualWorkshop", null);
    }
}
