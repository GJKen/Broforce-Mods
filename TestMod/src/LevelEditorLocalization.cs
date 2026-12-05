using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using World.LevelEdit;

namespace TestMod
{
    internal static class LevelEditorLocalization
    {
        private static Font _font;
        private static GUISkin _sourceSkin;
        private static GUISkin _chineseSkin;

        internal static bool Enabled
        {
            get { return Plugin.Settings != null && Plugin.IsChinese(); }
        }
        internal static Font GetFont()
        {
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Noto Sans CJK SC", "WenQuanYi Micro Hei", "Arial" }, 14);
            return _font;
        }

        internal static GUISkin GetSkin(GUISkin source)
        {
            if (_chineseSkin != null && _sourceSkin == source) return _chineseSkin;
            if (_chineseSkin != null) UnityEngine.Object.Destroy(_chineseSkin);
            _sourceSkin = source;
            _chineseSkin = UnityEngine.Object.Instantiate(source);
            _chineseSkin.font = GetFont();
            foreach (GUIStyle style in _chineseSkin)
            {
                style.font = _font;
                if (style.fontSize == 0) style.fontSize = 13;
            }
            _chineseSkin.label.wordWrap = true;
            return _chineseSkin;
        }

        internal static void Release()
        {
            if (_chineseSkin != null) UnityEngine.Object.Destroy(_chineseSkin);
            if (_font != null) UnityEngine.Object.Destroy(_font);
            _chineseSkin = null;
            _sourceSkin = null;
            _font = null;
        }

        internal static string Text(string text)
        {
            return Enabled ? LevelEditorChinese.Text(text) : text;
        }

        internal static string DisplayName(object value)
        {
            if (Enabled)
            {
                var levelEvent = value as LevelEventActionInfo;
                if (levelEvent != null) return "关卡事件（" + Text(levelEvent.levelActionType.ToString()) + "）";
                var variable = value as VariableActionInfo;
                if (variable != null) return "变量（" + Text(variable.manipulation.ToString()) + "）";
                var command = value as CharacterCommand;
                if (command != null)
                    return Text(command.type.ToString()) +
                        (command.type == CharacterCommandType.AICommand ? "：" + Text(command.aiCommandType.ToString()) : "") +
                        (command.target == null ? "" : " → " + command.target);
            }
            var text = value.ToString();
            return Enabled && (value is Enum || value is TriggerActionInfo || value is CharacterCommand)
                ? LevelEditorChinese.Text(text) : text;
        }

        internal static string Help(TextAsset asset)
        {
            return Enabled ? LevelEditorChinese.Help(asset.name, asset.text) : asset.text;
        }

    }

    [HarmonyPatch(typeof(LevelEditorGUI), "OnGUI")]
    internal static class ChineseEditorSkinPatch
    {
        internal struct SkinState
        {
            internal GUISkin Original;
            internal GUISkin PreviousGui;
        }

        private static void Prefix(LevelEditorGUI __instance, out SkinState __state)
        {
            __state = new SkinState();
            if (!LevelEditorLocalization.Enabled) return;
            __state.Original = __instance.skin;
            __state.PreviousGui = GUI.skin;
            __instance.skin = LevelEditorLocalization.GetSkin(__instance.skin);
        }

        private static void Postfix()
        {
            LevelEditorPreview.Draw();
        }

        private static Exception Finalizer(LevelEditorGUI __instance, SkinState __state, Exception __exception)
        {
            if (__state.Original != null)
            {
                __instance.skin = __state.Original;
                GUI.skin = __state.PreviousGui;
            }
            return __exception;
        }
    }

    [HarmonyPatch]
    internal static class ChineseEditorTextPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in typeof(LevelEditorGUI).GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (method.Name == "OnGUI" || method.Name.StartsWith("Show", StringComparison.Ordinal) ||
                    method.Name.StartsWith("Draw", StringComparison.Ordinal) ||
                    method.Name.StartsWith("SelectList", StringComparison.Ordinal) ||
                    method.Name == "OnCheckboxItemGUI")
                    yield return method;
            // Include mod action GUIs and shared base GUIs, without patching other mod menus.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                foreach (var type in AccessTools.GetTypesFromAssembly(assembly))
                    if (typeof(TriggerActionInfo).IsAssignableFrom(type))
                        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                            if (!method.IsAbstract && (method.Name == "ShowGUI" ||
                                (type.FullName == "RocketLib.CustomTriggers.CustomTriggerActionInfo" &&
                                 method.Name == "ShowGridPointOption")))
                                yield return method;
            // RocketLib replaces the native trigger menu from a prefix and skips its body.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetName().Name == "RocketLib")
                {
                    var menu = assembly.GetType("RocketLib.CustomTriggers.CustomTriggerPatches+LevelEditorGUI_ShowTriggerMenu_Patch");
                    if (menu != null)
                    {
                        var method = menu.GetMethod("Prefix", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                        if (method != null) yield return method;
                    }
                    var manager = assembly.GetType("RocketLib.CustomTriggers.CustomTriggerManager");
                    if (manager != null)
                    {
                        var method = manager.GetMethod("DisplayAddCustomTriggers", BindingFlags.Public | BindingFlags.Static);
                        if (method != null) yield return method;
                    }
                }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var doodads = __originalMethod.DeclaringType == typeof(LevelEditorGUI) && __originalMethod.Name == "ShowDoodadMenu";
            var terrain = __originalMethod.DeclaringType == typeof(LevelEditorGUI) &&
                __originalMethod.Name == "SelectList" && __originalMethod.GetParameters().Length == 4;
            var text = AccessTools.Method(typeof(LevelEditorLocalization), "Text", null, null);
            var name = AccessTools.Method(doodads || terrain ? typeof(LevelEditorPreview) : typeof(LevelEditorLocalization),
                doodads ? "DoodadContent" : terrain ? "TerrainContent" : "DisplayName", null, null);
            var help = AccessTools.Method(typeof(LevelEditorLocalization), "Help", null, null);
            var button = AccessTools.Method(typeof(GUILayout), "Button",
                new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }, null);
            var contentButton = AccessTools.Method(typeof(GUILayout), "Button",
                new[] { typeof(GUIContent), typeof(GUIStyle), typeof(GUILayoutOption[]) }, null);
            var contentPending = false;
            var list = new List<CodeInstruction>(instructions);
            for (var i = 0; i < list.Count; i++)
            {
                var instruction = list[i];
                if (instruction.opcode == OpCodes.Ldstr)
                {
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, text);
                    continue;
                }
                var method = instruction.operand as MethodInfo;
                var field = instruction.operand as FieldInfo;
                if ((instruction.opcode == OpCodes.Ldfld && field != null &&
                     field.DeclaringType.FullName == "RocketLib.CustomTriggers.CustomTrigger" &&
                     (field.Name == "ActionName" || field.Name == "Tag")) ||
                    (method != null && method.DeclaringType.FullName == "RocketLib.CustomTriggers.CustomTriggerManager" &&
                     method.Name == "GetCustomActionType"))
                {
                    // Translate registered names only as they enter the editor's display path.
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, text);
                    continue;
                }
                if (contentPending && instruction.Calls(button))
                {
                    instruction.operand = contentButton;
                    contentPending = false;
                }
                else if (method != null && method.DeclaringType == typeof(TextAsset) && method.Name == "get_text")
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = help;
                }
                else if (method != null && method.Name == "ToString" && method.GetParameters().Length == 0 &&
                    (method.DeclaringType == typeof(object) || method.DeclaringType == typeof(Enum) ||
                     typeof(TriggerActionInfo).IsAssignableFrom(method.DeclaringType) ||
                     method.DeclaringType == typeof(CharacterCommand)))
                {
                    if (doodads)
                    {
                        instruction.opcode = OpCodes.Ldarg_0;
                        instruction.operand = null;
                        yield return instruction;
                        yield return new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(LevelEditorGUI), "curDoodadType"));
                        instruction = new CodeInstruction(OpCodes.Call, name);
                    }
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = name;
                    contentPending = doodads || terrain;
                }
                else if (method != null && method.DeclaringType == typeof(HeroController) &&
                    method.Name == "GetHeroName" && method.GetParameters().Length == 1)
                {
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, text);
                    continue;
                }
                var nextMethod = i + 1 < list.Count ? list[i + 1].operand as MethodInfo : null;
                if (instruction.opcode == OpCodes.Constrained &&
                    (((Type)instruction.operand).IsEnum || (doodads && (Type)instruction.operand == typeof(int))) &&
                    nextMethod != null && nextMethod.Name == "ToString")
                {
                    // Keep raw enum/variant values until the button's GUIContent is built.
                    var valueType = (Type)instruction.operand;
                    instruction.opcode = OpCodes.Ldobj;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Box, valueType);
                    continue;
                }
                yield return instruction;
            }
        }
    }

    [HarmonyPatch]
    internal static class ChineseEditorSearchPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(FuzzySearcher<TerrainType>), "FuzzySearch", null, null);
            yield return AccessTools.Method(typeof(FuzzySearcher<DoodadType>), "FuzzySearch", null, null);
        }

        private static void Postfix(System.Collections.IList list, string text, System.Collections.IList __result)
        {
            if (!LevelEditorLocalization.Enabled || string.IsNullOrEmpty(text)) return;
            foreach (var item in list)
                if (!__result.Contains(item) && LevelEditorChinese.Text(item.ToString()).IndexOf(
                    text, StringComparison.OrdinalIgnoreCase) >= 0)
                    __result.Add(item);
        }
    }
}
