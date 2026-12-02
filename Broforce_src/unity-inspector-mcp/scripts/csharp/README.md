# C# Script Library

Runtime C# scripts that compile and execute inside the Unity game process via the MCP tool.

Configure the target host and port through that MCP service's `configure_connection`, then verify it with `ping`. Port `9999` is the default; match the game's actual listening port. The current game server does not require a token. See the [MCP connection guide](../../README.en.md#runtime-connection-settings). `run_test_script` handles JSON game commands, while `execute_script` reads and sends C# source from this library.

## Script Format

Scripts are `.cs` files with optional comment-header metadata:

```csharp
// #name Human-Readable Name
// #description What this script does and when to use it
// #tags comma, separated, tags
// #args paramName: Description of the parameter

public static class MyScript
{
    public static void Main()
    {
        var arg = ScriptContext.GetArg("paramName", "default");
        ScriptContext.Logger("Hello from script!");
    }

    public static void Unload()
    {
        // Cleanup: called when the script is unloaded
    }
}
```

## Lifecycle

- **`Main()`** — Called when the script is executed. Optional — scripts without Main() just register their types.
- **`Unload()`** — Called when the script is unloaded via `unload_script` or when the Mod is disabled/unloaded. Use it to clean up timers, event subscriptions and other script-owned resources. Registered Harmony patches and tracked GameObjects are also cleaned up. Compiled assemblies remain loaded until the game process exits.

Code/script compilation and execution have a 35-second MCP timeout; unload has 17 seconds. A timeout may occur after execution starts. Inspect game state before retrying a script that changes it. Scripts that create asynchronous runners can return before their scenario finishes.

## ScriptContext API

Available as static fields/methods during `Main()` and `Unload()`:

- `ScriptContext.Harmony` — Isolated Harmony instance for this script. Patches are auto-unpatched on unload.
- `ScriptContext.Logger(string msg)` — Log to the mod logger. Output prefixed with `[Script:name]`.
- `ScriptContext.GameObjects` — `List<GameObject>`. Add GameObjects here for auto-cleanup on unload.
- `ScriptContext.Args` — `Dictionary<string, string>` of arguments passed from the MCP tool.
- `ScriptContext.GetArg(string key, string defaultValue)` — Safe argument getter (.NET 3.5 compatible).

## .NET 3.5 Constraints

The game runs on .NET 3.5. Key limitations:
- No `Dictionary.GetValueOrDefault()` — use `ScriptContext.GetArg()` or `TryGetValue`
- No `string.IsNullOrWhiteSpace()` — use `string.IsNullOrEmpty(s) || s.Trim().Length == 0`
- No `async/await`
- No `nameof()`
- LINQ is available (`System.Linq`)

## Auto-Imported Namespaces

The following are automatically imported — no `using` statements needed:
`System`, `System.Collections.Generic`, `System.Linq`, `System.Reflection`, `UnityEngine`, `HarmonyLib`, `Unity_Inspector_Mod`

Add additional `using` statements as needed for other namespaces.

## Private Member Access

Scripts can directly access private fields and methods on game types — no reflection needed.

## Temporary Scripts

Scripts outside this directory can be executed via absolute path. They won't appear in `list_scripts` or the catalog resource.

## Workshop Online Flows

- `quick-online-workshop.cs`: host an Online room and enter the configured Workshop map. For the default test, execute it once with `workshopId=3715087178` and `playerLimit=3`.
- `quick-join-workshop-lobby.cs`: join an existing host's Steam Lobby and wait for its Workshop map. Read the host's current `SteamLayer.Instance.LobbySteamId` first, then execute the script once on the joining client with only `lobbyId`; it defaults to Workshop `3715087178` and scene `Test Evan2`.

Both scripts create asynchronous runners. A successful `execute_script` response means the runner was submitted, not that map loading is complete. Wait about 8–12 seconds, then make one final `game_state` check.

### Workshop 地图自动适配（2026-11-01 实测纠正）

加入方会依据真实大厅广播的Workshop地图检查已有订阅并自动适配；不要求双方本地配置ID相同。上面的 `3715087178` 是既有默认值，不是加入前的ID一致性门槛，也不能用helper默认值与房主当前配置不同判失败。客户端使用本轮真实 `lobbyId` / `hostName`，以ready大厅metadata和实际同图进入结果确认；不改配置、不自动订阅、不因ID差异重试helper。该规则只修正文档，不改变脚本本身。
