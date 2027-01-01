using System;
using UnityEngine;
using UnityModManagerNet;

namespace PerformanceOptimizer
{
    public sealed class OptimizerSettings : UnityModManager.ModSettings
    {
        public enum UiLanguage { System, Chinese, English }
        public UiLanguage Language = UiLanguage.System;
        public bool BloodParticles = true;
        public bool BloodSplashes = true;
        public bool FragmentCollisions = true;
        public bool ExplosionImpulse = true;
        public bool InputStatePacking = true;

        private static readonly string[] ChineseLabels = { "跟随系统", "简体中文", "English" };
        private static readonly string[] EnglishLabels = { "System", "简体中文", "English" };

        internal bool Draw()
        {
            bool zh = Language == UiLanguage.Chinese || (Language == UiLanguage.System &&
                Application.systemLanguage.ToString().StartsWith("Chinese", StringComparison.OrdinalIgnoreCase));
            GUILayout.Label(zh ? "界面语言" : "Language");
            var selected = (UiLanguage)GUILayout.Toolbar((int)Language, zh ? ChineseLabels : EnglishLabels);
            bool changed = selected != Language;
            Language = selected;
            GUILayout.Space(6f);
            bool all = BloodParticles && BloodSplashes && FragmentCollisions && ExplosionImpulse && InputStatePacking;
            if (Toggle(ref all, zh ? "启用全部优化" : "Enable all optimizations"))
            {
                BloodParticles = BloodSplashes = FragmentCollisions = ExplosionImpulse = InputStatePacking = all;
                changed = true;
            }
            GUILayout.Space(6f);
            GUILayout.Label(zh ? "独立优化与修复" : "Individual optimizations and fixes");
            changed |= Toggle(ref BloodParticles, zh ? "优化红绿血滴和拖尾" : "Optimize red and green blood particles and trails");
            changed |= Toggle(ref BloodSplashes, zh ? "合并绘制密集的落地血花" : "Batch dense blood splashes on impact");
            changed |= Toggle(ref FragmentCollisions, zh ? "优化残肢和碎片碰撞检测" : "Optimize gib and debris collision checks");
            changed |= Toggle(ref ExplosionImpulse, zh ? "修复爆炸时残肢向上飞得过快的问题" : "Fix excessive upward gib speed in explosions");
            changed |= Toggle(ref InputStatePacking, zh ? "减少单位输入状态的临时内存分配" : "Reduce temporary allocations in unit input state");
            return changed;
        }

        private static bool Toggle(ref bool value, string label)
        {
            bool previous = value;
            value = GUILayout.Toggle(previous, label);
            return value != previous;
        }
    }
}
