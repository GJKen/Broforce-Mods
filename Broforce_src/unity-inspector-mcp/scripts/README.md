# 双端三方图一键启动

在仓库根目录运行，或直接双击工具目录的 `start-dual-workshop.cmd`：

```powershell
& '.\Broforce_src\unity-inspector-mcp\start-dual-workshop.cmd'
```

入口启动或复用本机与已配置远端的游戏，由远端开房、本机加入。`--mode steam|frp` 默认 `steam`；Steam 动态读取字符串 Lobby ID，FRP 使用已配置的 UDP 传输和原生 FindLobby/JoinLobby。脚本独立等待并核对实际网络层、房主/房间身份、同图同场景、两端人数一致且至少两人、各有本地玩家，完成后输出 `dual_workshop_ready`。随后卸载临时 helper，保留两端游戏供游玩；失败返回非零退出码并指出阶段。活跃房间模式/地图/端点不符时，先正常离房回 MainMenu 再运行。

本机 Inspector 为 `127.0.0.1:9999`，远端 Inspector 使用 `UNITY_INSPECTOR_REMOTE_LAUNCH_HOST:9999`。两端须安装新版 Unity Inspector Mod；远端面板允许局域网连接，均无需游戏口令。启动器需要已安装且支持对应网络模式的 CustomMapMultiplayer。使用前配置：

| 环境变量 | 用途 |
| --- | --- |
| `UNITY_INSPECTOR_REMOTE_LAUNCH_HOST` | 必填，远端 Inspector 与计划任务所在主机 |
| `UNITY_INSPECTOR_REMOTE_LAUNCH_TASK` | 远端未运行时必填，既有的交互式游戏启动计划任务 |
| `UNITY_INSPECTOR_REMOTE_LAUNCH_USER` / `UNITY_INSPECTOR_REMOTE_LAUNCH_PASSWORD` | 可选的 Windows 远程任务账户；未提供账户时使用当前身份 |
| `UNITY_INSPECTOR_LOCAL_LAUNCH_URL` | 可选，本机快捷方式；默认当前用户桌面的 `Broforce.url` |

可在调用前设置环境变量，或在工具目录创建仅本地使用的 `start-dual-workshop.local.cmd`，由入口自动加载。该文件须通过本仓库 `.git/info/exclude` 的准确路径排除，不提交机器配置。任务配置方法见 [远程启动指南](../docs/三方图联机进入与内网游戏端启动方案-2026-10-06.md)。直接运行 JS 时须自行提供环境变量，不会加载此 CMD 配置。

`--workshop-id ID` 真正选择 Workshop 地图（十进制字符串，不经过 JS Number）；双方须安装可读或已订阅。旧式 RemoteStorage UGC 没有安装目录时，由原生加载器下载/读取，以双方实际进入目标地图为成功条件。`--scene-name NAME` 覆盖场景。不传时读取房主当前配置，不猜测其它地图场景。容量默认 3。覆盖只改当前进程内配置，启动器不保存设置文件，也不在退出时恢复旧模式；之后用户主动保存设置可能持久化这些当前值。

```powershell
& '.\Broforce_src\unity-inspector-mcp\start-dual-workshop.cmd' --mode steam
& '.\Broforce_src\unity-inspector-mcp\start-dual-workshop.cmd' --mode frp --frp-endpoint 'HOST:PORT'
& '.\Broforce_src\unity-inspector-mcp\start-dual-workshop.cmd' --mode frp --workshop-id '454967403' --scene-name 'Test Evan2'
```

`--frp-endpoint HOST:PORT` 仅适用于 FRP，覆盖本机 Client 地址；省略则沿其现有端点。远端使用现有 Host UDP 监听端口和房间密码，不自动配置 frpc。FRP 输出配置端点、解析地址及实际房主身份；是否公网转发还须结合当前隧道映射核实，LAN Direct 不能冒称公网 FRP。未知模式/无效参数在启动游戏前拒绝。Steam 云同步失败时按实际错误处理，不能把启动请求成功记作已进入房间。`npm test` 提供离线回归；移除口令和分离机器配置后的双端启动尚未重新实测。

# Test Scripts

This directory contains test scripts for automating Unity Inspector commands. Test scripts allow you to create repeatable test sequences for debugging and testing game behavior.

## Directory Structure

```
scripts/
├── README.md           # This file
├── examples/           # Example scripts (not listed in list_test_scripts)
│   ├── example-movement-test.json
│   ├── example-combat-test.json
│   └── example-level-sequence.json
└── your-scripts.json   # Your custom test scripts go here
```

## Script Format

Test scripts are JSON files with the following structure:

```json
{
  "name": "Human-Readable Test Name",
  "description": "Detailed description of what this script tests",
  "steps": [
    {
      "command": "tool_name",
      "params": {
        "param1": "value1",
        "param2": "value2"
      },
      "wait": 1000
    }
  ]
}
```

### Fields

- **name** (required): Display name for the script
- **description** (optional): What the script tests or demonstrates
- **steps** (required): Array of commands to execute

### Step Fields

- **command** (required): TCP command name supported by the game-side handler
- **params** (optional): Object containing parameters for the command
- **wait** (optional): Milliseconds to wait after this step completes

## Available Commands

Each step is sent directly to the game over TCP. Use game-side commands such as those below. Node.js tools (`configure_connection`, `connection_status`, `restart_server`, `read_log`, `watch_log`, `launch_game` and script-library file operations) must be called separately through MCP. Set the target host and port before running a JSON script; game connections do not need a token, and connection configuration cannot be a script step.

### Level Control
- `go_to_level` - Load a specific level
- `list_campaigns` - List available campaigns

### Input Simulation
- `simulate_input` - Simulate controller input
  - Actions: up, down, left, right, fire, jump, special, highFive, gesture, sprint, start, escape
  - Supports duration (hold time) and count (repeated presses)

### Inspection
- `inspect_player` - Get player information
- `game_state` - Read scene, level and player summary
- `list_enemies` - List enemies in scene
- `list_gameobjects` - List GameObjects
- `inspect_gameobject` - Inspect specific GameObject
- `inspect_component` - Inspect specific component
- `query_gameobjects` - Search for GameObjects

### State Modification
- `teleport_player` - Move player to coordinates
- `set_player_health` - Set player health
- `set_game_speed` - Change time scale
- `modify_component` - Modify component properties

### Utilities
- `take_screenshot` - Capture game screenshot
- `execute_code` - Execute C# code
- `ping` - Test connection

## Example Scripts

### Basic Movement Test

```json
{
  "name": "Movement Test",
  "description": "Test basic player movement and jumping",
  "steps": [
    {
      "command": "go_to_level",
      "params": { "campaignIndex": 0, "levelIndex": 0 },
      "wait": 3000
    },
    {
      "command": "simulate_input",
      "params": { "action": "right", "duration": 1000 }
    },
    {
      "command": "simulate_input",
      "params": { "action": "jump" },
      "wait": 1000
    },
    {
      "command": "take_screenshot"
    }
  ]
}
```

### Combat Test

```json
{
  "name": "Combat Test",
  "description": "Test firing and special abilities",
  "steps": [
    {
      "command": "go_to_level",
      "params": { "campaignIndex": 1, "levelIndex": 0 },
      "wait": 3000
    },
    {
      "command": "simulate_input",
      "params": { "action": "fire", "count": 5, "interval": 200 },
      "wait": 1000
    },
    {
      "command": "simulate_input",
      "params": { "action": "special" },
      "wait": 1000
    },
    {
      "command": "list_enemies"
    }
  ]
}
```

### State Modification Test

```json
{
  "name": "Teleport Test",
  "description": "Test teleportation and health modification",
  "steps": [
    {
      "command": "go_to_level",
      "params": { "campaignIndex": 0, "levelIndex": 0 },
      "wait": 3000
    },
    {
      "command": "teleport_player",
      "params": { "x": 100, "y": 50 },
      "wait": 500
    },
    {
      "command": "set_player_health",
      "params": { "health": 10 },
      "wait": 500
    },
    {
      "command": "inspect_player"
    }
  ]
}
```

## Tips

### Wait Times
- Add wait times after level loads (typically 2-3 seconds)
- Add short waits after input to let animations complete
- No wait needed if the next command doesn't depend on the previous one

### Script Organization
- Keep scripts focused on testing one feature or scenario
- Use descriptive names and descriptions
- Consider breaking complex tests into multiple smaller scripts

### Debugging Failed Scripts
- Script execution stops at the first failed step
- Check the returned results for error messages
- Add `inspect_player` or `list_gameobjects` steps to verify state
- A timeout may occur after an operation has started; check game state before repeating a state-changing step. The updated transport reports TCP errors and timeouts rather than inferring a crash from local processes.

### Common Patterns

**Load and inspect:**
```json
{
  "command": "go_to_level",
  "params": { "campaignIndex": 0, "levelIndex": 0 },
  "wait": 3000
},
{
  "command": "inspect_player"
}
```

**Repeated input:**
```json
{
  "command": "simulate_input",
  "params": { "action": "fire", "count": 10, "interval": 150 }
}
```

**Held input:**
```json
{
  "command": "simulate_input",
  "params": { "action": "right", "duration": 2000 }
}
```

## Running Scripts

### From Claude Code

Use the `run_test_script` tool with the script name:
```
run_test_script with script: "your-script.json"
```

Or with just the base name:
```
run_test_script with script: "your-script"
```

Or with an absolute path:
```
run_test_script with script: "/full/path/to/script.json"
```

### Listing Scripts

Use the `list_test_scripts` tool to see all available scripts in this directory.

## See Also

- Check `examples/` for complete working examples
- See main README.md for Unity Inspector setup
- Unity Inspector Mod documentation for available game commands
