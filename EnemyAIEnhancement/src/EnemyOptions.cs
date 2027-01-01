using System;
using System.Collections.Generic;

namespace EnemyAIEnhancement
{
    [Flags]
    public enum Enhancement
    {
        None = 0, Memory = 1, Pursuit = 2, GrenadeAvoidance = 4,
        Intel = 8, Coordination = 16, Reaction = 32, Attack = 64,
        AttackPrediction = 128, PursuitPrediction = 256, Detonation = 512,
        Hover = 1024, EscapeRoute = 2048, EscapeReplan = 4096,
        Targeting = 8192, AimPrediction = 16384, Deployment = 32768, ThrowDirection = 65536, Guard = 131072,
        Evasion = 262144, MovementSpeed = 524288, ResponseTime = 1048576
    }

    // Stable serialized keys follow the actual Utility enemy menu, including variants.
    public enum EnemyId
    {
        Unsupported, Mook, SuicideMook, Bruiser, SuicideBruiser, StrongBruiser, EliteBruiser,
        ScoutMook, RiotShieldMook, Mech, BrownMech, JetpackMook, GrenadierMook, BazookaMook,
        JetpackBazookaMook, NinjaMook, TreasureMook, AttackDog, SkinnedMook, MookGeneral,
        Alarmist, StrongMook, ScientistMook, Snake, Facehugger, Xenomorph, Brute, Screecher,
        Baneling, XenomorphBrainbox, Hellhound, UndeadMook, Warlock, Boomer,
        UndeadSuicideMook, Executioner, LostSoul, Boneworm, BonewormBehind, AlienWorm,
        AlienFacehuggerWorm, AlienFacehuggerWormBehind, LargeAlienWorm, SatanMiniboss,
        // Keep CR666 as the serialized identifier for existing GR666 settings.
        CR666, StealthTank, Terrorkopter, Terrorbot, Megacockter, MookLauncherTank,
        CannonTank, RocketTank, ArtilleryTruck, Blimp, DrillCarrier, MookTruck, Turret,
        Motorbike, MotorbikeNuclear, DumpTruck, Satan, SoulCatcher, SandWorm
    }

    public sealed class EnemyOptions
    {
        public EnemyId Enemy;
        public Enhancement Disabled;
        public float HealthMultiplier = 1f;
        public List<EnhancementValue> Values = new List<EnhancementValue>();
    }

    public sealed class EnhancementValue
    {
        public Enhancement Feature;
        public float Value;
    }

    internal static class EnemyTuning
    {
        internal static bool Supports(EnemyId id, Enhancement feature)
        {
            EnemyDefinition enemy;
            if (!EnemyCatalogue.ById.TryGetValue(id, out enemy)) return false;
            if (feature == Enhancement.ResponseTime)
                return id != EnemyId.DrillCarrier && (enemy.Features & (Enhancement.Memory | Enhancement.Attack | Enhancement.Pursuit | Enhancement.GrenadeAvoidance |
                    Enhancement.Evasion | Enhancement.AttackPrediction | Enhancement.PursuitPrediction | Enhancement.AimPrediction)) != 0;
            if ((enemy.Features & feature) == 0) return false;
            switch (feature)
            {
                case Enhancement.Reaction: return enemy.Group != 4;
                case Enhancement.Pursuit: return enemy.Group < 3 || id == EnemyId.CR666;
                case Enhancement.Memory: case Enhancement.GrenadeAvoidance: case Enhancement.Intel:
                case Enhancement.AttackPrediction: case Enhancement.PursuitPrediction: case Enhancement.AimPrediction:
                case Enhancement.Hover: case Enhancement.Targeting: case Enhancement.MovementSpeed: return true;
                default: return false;
            }
        }

        internal static float Default(Enhancement feature)
        {
            switch (feature)
            {
                case Enhancement.Memory: return 12f;
                case Enhancement.Pursuit: return 16f;
                case Enhancement.GrenadeAvoidance: return 1.5f;
                case Enhancement.Intel: return 8f;
                case Enhancement.AttackPrediction: case Enhancement.PursuitPrediction: case Enhancement.AimPrediction: return 24f;
                case Enhancement.Hover: return 48f;
                case Enhancement.Targeting: return 0.15f;
                case Enhancement.MovementSpeed: return 1f;
                case Enhancement.ResponseTime: return 0f;
                default: return 1f;
            }
        }
        internal static float Default(EnemyId id, Enhancement feature)
        {
            if (id == EnemyId.CR666)
            {
                switch (feature)
                {
                    case Enhancement.Memory: return 20f;
                    case Enhancement.Pursuit: return 39f;
                    case Enhancement.AimPrediction: return 12f;
                    case Enhancement.MovementSpeed: return 2.2f;
                }
            }
            if (id == EnemyId.Terrorkopter)
            {
                switch (feature)
                {
                    case Enhancement.Memory: return 19f;
                    case Enhancement.MovementSpeed: return 1.5f;
                    case Enhancement.ResponseTime: return 0.15f;
                    case Enhancement.AimPrediction: return 28f;
                }
            }
            return feature == Enhancement.AimPrediction && (id == EnemyId.AlienFacehuggerWorm || id == EnemyId.AlienFacehuggerWormBehind) ? 16f : Default(feature);
        }
        internal static float Maximum(EnemyId id, Enhancement feature)
        { return feature == Enhancement.AimPrediction && (id == EnemyId.AlienFacehuggerWorm || id == EnemyId.AlienFacehuggerWormBehind) ? 64f : Maximum(feature); }

        internal static float Minimum(EnemyId id, Enhancement feature)
        { return Minimum(feature); }

        internal static float Minimum(Enhancement feature)
        { return feature == Enhancement.MovementSpeed ? 0.5f : 0f; }

        internal static float Maximum(Enhancement feature)
        {
            switch (feature)
            {
                case Enhancement.Memory: return 60f;
                case Enhancement.Pursuit: return 128f;
                case Enhancement.GrenadeAvoidance: return 10f;
                case Enhancement.Intel: return 64f;
                case Enhancement.AttackPrediction: case Enhancement.PursuitPrediction: case Enhancement.AimPrediction: return 128f;
                case Enhancement.Hover: return 256f;
                case Enhancement.Targeting: return 1f;
                case Enhancement.MovementSpeed: return 5f;
                case Enhancement.ResponseTime: return 3f;
                default: return Default(feature);
            }
        }

        internal static float Step(Enhancement feature)
        {
            switch (feature)
            {
                case Enhancement.Reaction: case Enhancement.Targeting: return 0.05f;
                case Enhancement.Memory: case Enhancement.Intel: return 0.5f;
                case Enhancement.GrenadeAvoidance: return 0.1f;
                case Enhancement.MovementSpeed: return 0.1f;
                case Enhancement.ResponseTime: return 0.05f;
                default: return 1f;
            }
        }
    }

    internal sealed class EnemyDefinition
    {
        internal EnemyId Id;
        internal string Chinese, English;
        internal int Group;
        internal EnemyKind LegacyKind;
        internal Enhancement Features;
        internal string Name(bool chinese) { return chinese ? Chinese : English; }
    }

    internal static class EnemyCatalogue
    {
        internal static readonly List<EnemyDefinition> All = new List<EnemyDefinition>();
        internal static readonly Dictionary<EnemyId, EnemyDefinition> ById = new Dictionary<EnemyId, EnemyDefinition>(EnemyIdComparer.Instance);
        private static readonly Dictionary<Unit, string> variantNames = new Dictionary<Unit, string>();
        private const Enhancement Ground = Enhancement.Memory | Enhancement.Pursuit | Enhancement.Reaction | Enhancement.Attack;
        private const Enhancement Ranged = Ground | Enhancement.GrenadeAvoidance;
        private const Enhancement Team = Enhancement.Intel | Enhancement.Coordination;
        private const Enhancement Melee = Ground | Enhancement.AttackPrediction | Enhancement.PursuitPrediction;
        private const Enhancement Heavy = Enhancement.Targeting | Enhancement.Memory | Enhancement.AimPrediction;

        static EnemyCatalogue()
        {
            Add(EnemyId.Mook, "普通枪兵", "Mook", 0, EnemyKind.Trooper, Ranged | Team);
            Add(EnemyId.SuicideMook, "自爆兵", "Suicide Mook", 0, EnemyKind.Suicide, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Reaction | Enhancement.Detonation);
            Add(EnemyId.Bruiser, "机枪壮汉", "Bruiser", 0, EnemyKind.Bruiser, Ranged);
            Add(EnemyId.SuicideBruiser, "自爆壮汉", "Suicide Bruiser", 0, EnemyKind.Suicide, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Reaction | Enhancement.Detonation);
            Add(EnemyId.StrongBruiser, "强化机枪壮汉", "Strong Bruiser", 0, EnemyKind.Bruiser, Ranged);
            Add(EnemyId.EliteBruiser, "精英壮汉", "Elite Bruiser", 0, EnemyKind.Elite, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Attack);
            Add(EnemyId.ScoutMook, "侦察兵", "Scout Mook", 0, EnemyKind.Scout, Enhancement.EscapeRoute | Enhancement.EscapeReplan);
            Add(EnemyId.RiotShieldMook, "盾牌兵", "Riot Shield Mook", 0, EnemyKind.Shield, Enhancement.Memory | Enhancement.Pursuit | Enhancement.GrenadeAvoidance | Enhancement.Guard);
            Add(EnemyId.Mech, "机甲", "Mech", 0, EnemyKind.Bruiser, Ranged);
            Add(EnemyId.BrownMech, "棕色机甲", "Brown Mech", 0, EnemyKind.Bruiser, Ranged);
            Add(EnemyId.JetpackMook, "喷气枪兵", "Jetpack Mook", 0, EnemyKind.Jetpack, Ground | Enhancement.Hover);
            Add(EnemyId.GrenadierMook, "榴弹兵", "Grenadier Mook", 0, EnemyKind.Grenadier, Ranged);
            Add(EnemyId.BazookaMook, "火箭兵", "Bazooka Mook", 0, EnemyKind.Bazooka, Ranged | Team);
            Add(EnemyId.JetpackBazookaMook, "喷气火箭兵", "Jetpack Bazooka Mook", 0, EnemyKind.JetpackRocket, Ground);
            Add(EnemyId.NinjaMook, "忍者兵", "Ninja Mook", 0, EnemyKind.Trooper, Ranged);
            Add(EnemyId.TreasureMook, "宝藏侦察兵", "Treasure Mook", 0, EnemyKind.Scout, Enhancement.EscapeRoute | Enhancement.EscapeReplan);
            Add(EnemyId.AttackDog, "攻击犬", "Attack Dog", 0, EnemyKind.Dog, Melee | Enhancement.GrenadeAvoidance);
            Add(EnemyId.SkinnedMook, "剥皮兵", "Skinned Mook", 0, EnemyKind.Skinless, Enhancement.Memory | Enhancement.Pursuit | Enhancement.PursuitPrediction | Enhancement.Reaction | Enhancement.Attack);
            Add(EnemyId.MookGeneral, "将军", "Mook General", 0, EnemyKind.General, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Attack | Team);
            Add(EnemyId.Alarmist, "报警兵", "Alarmist", 0, EnemyKind.Alarmist, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Guard | Team);
            Add(EnemyId.StrongMook, "强化枪兵", "Strong Mook", 0, EnemyKind.Trooper, Ranged | Team);
            Add(EnemyId.ScientistMook, "科学家兵", "Scientist Mook", 0, EnemyKind.Trooper, Ranged | Team);
            Add(EnemyId.Snake, "蛇", "Snake", 0, EnemyKind.Facehugger, Enhancement.Memory | Enhancement.Pursuit | Enhancement.GrenadeAvoidance | Enhancement.Attack);
            Add(EnemyId.Facehugger, "抱脸虫", "Facehugger", 1, EnemyKind.Facehugger, Enhancement.Memory | Enhancement.Pursuit | Enhancement.GrenadeAvoidance | Enhancement.Attack);
            Add(EnemyId.Xenomorph, "异形", "Xenomorph", 1, EnemyKind.Xenomorph, Melee | Enhancement.GrenadeAvoidance);
            Add(EnemyId.Brute, "异形蛮兽", "Brute", 1, EnemyKind.Brute, Melee);
            Add(EnemyId.Screecher, "酸爆虫", "Screecher", 1, EnemyKind.Melter, Enhancement.Memory | Enhancement.Pursuit | Enhancement.PursuitPrediction | Enhancement.Reaction | Enhancement.Attack | Enhancement.Detonation);
            Add(EnemyId.Baneling, "飞行爆虫", "Baneling", 1, EnemyKind.Mosquito, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Attack | Enhancement.AttackPrediction);
            Add(EnemyId.XenomorphBrainbox, "脑盒异形", "Xenomorph Brainbox", 1, EnemyKind.Xenomorph, Melee | Enhancement.GrenadeAvoidance);
            Add(EnemyId.Hellhound, "地狱犬", "Hellhound", 2, EnemyKind.Dog, Melee | Enhancement.GrenadeAvoidance);
            Add(EnemyId.UndeadMook, "亡灵枪兵", "Undead Mook", 2, EnemyKind.UndeadTrooper, Ranged);
            Add(EnemyId.Warlock, "术士", "Warlock", 2, EnemyKind.Warlock, Ranged);
            Add(EnemyId.Boomer, "地狱喷吐兵", "Boomer", 2, EnemyKind.Boomer, Ranged);
            Add(EnemyId.UndeadSuicideMook, "亡灵自爆兵", "Undead Suicide Mook", 2, EnemyKind.UndeadSuicide, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Reaction | Enhancement.Detonation);
            Add(EnemyId.Executioner, "刽子手", "Executioner", 2, EnemyKind.Executioner, Ranged);
            Add(EnemyId.LostSoul, "失落灵魂", "Lost Soul", 2, EnemyKind.LostSoul, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Attack | Enhancement.AttackPrediction);
            Add(EnemyId.Boneworm, "骨虫", "Boneworm", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.BonewormBehind, "后方骨虫", "Boneworm Behind", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.AlienWorm, "异形沙虫", "Alien Worm", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.AlienFacehuggerWorm, "抱脸虫发射虫", "Alien Facehugger Worm", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.AlienFacehuggerWormBehind, "后方抱脸虫发射虫", "Alien Facehugger Worm Behind", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.LargeAlienWorm, "巨型异形沙虫", "Large Alien Worm", 3, EnemyKind.Unsupported, Heavy);
            Add(EnemyId.SatanMiniboss, "撒旦小首领", "Satan Miniboss", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.CR666, "GR666", "GR666", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction | Enhancement.Pursuit | Enhancement.Evasion);
            Add(EnemyId.StealthTank, "隐形坦克", "Stealth Tank", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack);
            Add(EnemyId.Terrorkopter, "恐怖直升机", "Terrorkopter", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction | Enhancement.Pursuit | Enhancement.Evasion);
            Add(EnemyId.Terrorbot, "恐怖机器人", "Terrorbot", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.Megacockter, "巨型武装直升机", "Megacockter", 4, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.MookLauncherTank, "投兵坦克", "Mook Launcher Tank", 5, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.CannonTank, "加农炮坦克", "Cannon Tank", 5, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.RocketTank, "火箭坦克", "Rocket Tank", 5, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.ArtilleryTruck, "火炮卡车", "Artillery Truck", 5, EnemyKind.Unsupported, Heavy | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.Blimp, "飞艇", "Blimp", 5, EnemyKind.Unsupported, Enhancement.Targeting | Enhancement.Memory | Enhancement.Deployment);
            Add(EnemyId.DrillCarrier, "钻机运兵车", "Drill Carrier", 5, EnemyKind.Unsupported, Enhancement.Memory | Enhancement.ThrowDirection);
            Add(EnemyId.MookTruck, "运兵卡车", "Mook Truck", 5, EnemyKind.Unsupported, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Deployment);
            Add(EnemyId.Turret, "固定机枪", "Turret", 5, EnemyKind.Unsupported, Enhancement.Targeting | Enhancement.Memory | Enhancement.Attack | Enhancement.Reaction);
            Add(EnemyId.Motorbike, "自爆摩托", "Motorbike", 5, EnemyKind.Unsupported, Enhancement.Memory | Enhancement.Pursuit | Enhancement.AttackPrediction | Enhancement.Attack);
            Add(EnemyId.MotorbikeNuclear, "核弹摩托", "Motorbike Nuclear", 5, EnemyKind.Unsupported, Enhancement.Memory | Enhancement.Pursuit | Enhancement.AttackPrediction | Enhancement.Attack);
            Add(EnemyId.DumpTruck, "翻斗运兵车", "Dump Truck", 5, EnemyKind.Unsupported, Enhancement.Memory | Enhancement.Pursuit | Enhancement.Deployment);
            Add(EnemyId.Satan, "剧情撒旦", "Satan", 0, EnemyKind.Unsupported, Enhancement.None);
            Add(EnemyId.SoulCatcher, "灵魂捕手", "Soul Catcher", 2, EnemyKind.Unsupported, Enhancement.None);
            Add(EnemyId.SandWorm, "沙虫", "Sand Worm", 3, EnemyKind.Unsupported, Enhancement.None);
        }

        private static void Add(EnemyId id, string zh, string en, int group, EnemyKind legacy, Enhancement features)
        {
            if (group != 3 && id != EnemyId.DrillCarrier && id != EnemyId.Turret && id != EnemyId.Satan &&
                id != EnemyId.SoulCatcher && id != EnemyId.SandWorm) features |= Enhancement.MovementSpeed;
            EnemyDefinition item = new EnemyDefinition { Id = id, Chinese = zh, English = en, Group = group, LegacyKind = legacy, Features = features };
            All.Add(item); ById.Add(id, item);
        }

        private static string VariantName(Unit unit)
        {
            // Prefab variant markers do not change during a unit's lifetime; ownership suffixes are irrelevant.
            string name;
            if (!variantNames.TryGetValue(unit, out name)) variantNames.Add(unit, name = unit.name);
            return name;
        }

        internal static void Forget(NetworkObject value)
        {
            Unit unit = value as Unit;
            if (!ReferenceEquals(unit, null)) variantNames.Remove(unit);
        }

        internal static void ClearVariantNames() { variantNames.Clear(); }

        internal static EnemyId Identify(Unit unit)
        {
            if (unit == null) return EnemyId.Unsupported;
            Type type = unit.GetType();
            if (type == typeof(Satan)) return EnemyId.Satan;
            if (type == typeof(MookHellSoulCatcher)) return EnemyId.SoulCatcher;
            if (type == typeof(AlienSandWorm) || type == typeof(AlienGiantSandWorm)) return EnemyId.SandWorm;
            Mook mook = unit as Mook;
            PolymorphicAI ai = mook == null ? null : mook.enemyAI != null ? mook.enemyAI : mook.GetComponent<PolymorphicAI>();
            if (mook != null && ai != null)
            {
                switch (Controller.Kind(ai, mook))
                {
                    case EnemyKind.Trooper:
                        if (mook is MookNinja) return EnemyId.NinjaMook;
                        string name = VariantName(mook);
                        if (name.IndexOf("Scientist", StringComparison.OrdinalIgnoreCase) >= 0) return EnemyId.ScientistMook;
                        return name.IndexOf("Strong", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.StrongMook : EnemyId.Mook;
                    case EnemyKind.Suicide: return VariantName(mook).IndexOf("BigGuy", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.SuicideBruiser : EnemyId.SuicideMook;
                    case EnemyKind.Bruiser:
                        if (mook is MookArmouredGuy) return VariantName(mook).IndexOf("Brown", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.BrownMech : EnemyId.Mech;
                        return VariantName(mook).IndexOf("Strong", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.StrongBruiser : EnemyId.Bruiser;
                    case EnemyKind.Scout: return VariantName(mook).IndexOf("Treasure", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.TreasureMook : EnemyId.ScoutMook;
                    case EnemyKind.Elite: return EnemyId.EliteBruiser;
                    case EnemyKind.Shield: return EnemyId.RiotShieldMook;
                    case EnemyKind.Jetpack: return EnemyId.JetpackMook;
                    case EnemyKind.Grenadier: return EnemyId.GrenadierMook;
                    case EnemyKind.Bazooka: return EnemyId.BazookaMook;
                    case EnemyKind.JetpackRocket: return EnemyId.JetpackBazookaMook;
                    case EnemyKind.Dog: return mook is HellDog ? EnemyId.Hellhound : EnemyId.AttackDog;
                    case EnemyKind.Skinless: return EnemyId.SkinnedMook;
                    case EnemyKind.General: return EnemyId.MookGeneral;
                    case EnemyKind.Alarmist: return EnemyId.Alarmist;
                    case EnemyKind.Facehugger: return ((AlienFaceHugger)mook).layEggsInsideBros ? EnemyId.Facehugger : EnemyId.Snake;
                    case EnemyKind.Xenomorph: return ((AlienXenomorph)mook).hasBrainBox ? EnemyId.XenomorphBrainbox : EnemyId.Xenomorph;
                    case EnemyKind.Brute: return EnemyId.Brute;
                    case EnemyKind.Melter: return EnemyId.Screecher;
                    case EnemyKind.Mosquito: return EnemyId.Baneling;
                    case EnemyKind.UndeadTrooper: return EnemyId.UndeadMook;
                    case EnemyKind.Warlock: return EnemyId.Warlock;
                    case EnemyKind.Boomer: return EnemyId.Boomer;
                    case EnemyKind.UndeadSuicide: return EnemyId.UndeadSuicideMook;
                    case EnemyKind.Executioner: return EnemyId.Executioner;
                    case EnemyKind.LostSoul: return EnemyId.LostSoul;
                }
            }
            if (type == typeof(HellBoneWormMiniboss)) return VariantName(unit).IndexOf("Behind", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.BonewormBehind : EnemyId.Boneworm;
            if (type == typeof(AlienWormFacehuggerLauncher)) return VariantName(unit).IndexOf("Behind", StringComparison.OrdinalIgnoreCase) >= 0 ? EnemyId.AlienFacehuggerWormBehind : EnemyId.AlienFacehuggerWorm;
            if (type == typeof(AlienMinibossSandWorm)) return EnemyId.AlienWorm;
            if (type == typeof(AlienGiantBossSandworm)) return EnemyId.LargeAlienWorm;
            if (type == typeof(SatanMiniboss)) return EnemyId.SatanMiniboss;
            if (type == typeof(DolphLundrenSoldier)) return EnemyId.CR666;
            if (type == typeof(TankBig)) return EnemyId.StealthTank;
            if (type == typeof(Mookopter)) return EnemyId.Terrorkopter;
            if (type == typeof(GoliathMech)) return EnemyId.Terrorbot;
            if (type == typeof(MammothKopter)) return EnemyId.Megacockter;
            if (type == typeof(MookArtilleryTruck)) return EnemyId.ArtilleryTruck;
            if (type == typeof(MookBlimp)) return EnemyId.Blimp;
            if (type == typeof(DrillCarrier)) return EnemyId.DrillCarrier;
            if (type == typeof(MookDumpTruck)) return EnemyId.DumpTruck;
            if (type == typeof(MookTruck)) return EnemyId.MookTruck;
            if (type == typeof(MookGunplacement)) return EnemyId.Turret;
            if (type == typeof(MookMotorBike)) return ((MookMotorBike)unit).nuclearBombSprite != null ? EnemyId.MotorbikeNuclear : EnemyId.Motorbike;
            Tank tank = unit as Tank;
            if (type == typeof(Tank) && tank.weapon != null)
            {
                Type weaponType = tank.weapon.GetType();
                if (weaponType == typeof(TankCannon)) return EnemyId.CannonTank;
                if (weaponType == typeof(TankrocketBattery)) return EnemyId.RocketTank;
                if (weaponType == typeof(TankMookLauncher)) return EnemyId.MookLauncherTank;
            }
            return EnemyId.Unsupported;
        }
    }
}
