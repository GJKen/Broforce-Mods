param([string]$RuntimeProbePath, [switch]$HighGroundProbe)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$tactics = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\CR666Tactics.cs')
$terrain = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\CR666Terrain.cs')
$threats = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\CombatThreats.cs')
$skillThreats = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\SkillThreats.cs')
$playerThreats = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\PlayerSkillThreats.cs')
$michael = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\MichaelBro\src\Character\MichaelBroCombat.cs')
$swing = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\MichaelBro\src\Animation\KnifeSwing.cs')
$knife = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\MichaelBro\src\Combat\KnifeCombat.cs')
$jotabro = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\Jotabro\src\Character\Jotabro.cs')
$star = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\Jotabro\src\Stand\StarPlatinum.cs')
$standState = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\Jotabro\src\Stand\StandAttackState.cs')
$aqua = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\CustomBro\Aquabro\src\AquabroSkills.cs')
$nativeBody = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\Broforce_src\Broforce-Source\DolphLundrenSoldier.cs')
$nativeAI = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\Broforce_src\Broforce-Source\PolymorphicAI.cs')
$nativeDolf = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\Broforce_src\Broforce-Source\DolfLundgrenAI.cs')
$nativeAnim = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\Broforce_src\Broforce-Source\TestVanDammeAnim.cs')
$nativeMap = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot '..\Broforce_src\Broforce-Source\Map.cs')
function Get-CR666RegressionMethod([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production method: $signature" }
    $open = $source.IndexOf('{', $start)
    $depth = 0
    for ($i = $open; $i -lt $source.Length; $i++) {
        if ($source[$i] -eq '{') { $depth++ }
        if ($source[$i] -eq '}') {
            $depth--
            if ($depth -eq 0) { return $source.Substring($start, $i - $start + 1) }
        }
    }
    throw "Unclosed production method: $signature"
}

# Extract production decisions. Physics, support rays and ownership are controlled fixtures.
# This test does not execute Unity physics or establish gameplay/online acceptance.
$code = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using HarmonyLib;
namespace HarmonyLib {
 public static class AccessTools {
  public static FieldInfo Field(Type t,string n){return t.GetField(n,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);}
  public static MethodInfo Method(Type t,string n,Type[] p=null,Type r=null){return t.GetMethod(n,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);}
  public static PropertyInfo Property(Type t,string n){return t.GetProperty(n,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);}
 }
}
namespace UnityEngine {
 public struct Vector3 {
  public float x,y,z;
  public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static Vector3 operator *(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}
  public static Vector3 down {get{return new Vector3(0,-1,0);}}
  public static Vector3 right {get{return new Vector3(1,0,0);}}
  public static Vector3 zero {get{return new Vector3();}}
  public static Vector3 up {get{return new Vector3(0,1,0);}}
  public float sqrMagnitude {get{return x*x+y*y+z*z;}}
  public float magnitude {get{return (float)Math.Sqrt(x*x+y*y+z*z);}}
  public static float Dot(Vector3 a,Vector3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
  public static float SqrMagnitude(Vector3 a){return a.sqrMagnitude;}
  public static float Distance(Vector3 a,Vector3 b){return (a-b).magnitude;}
  public Vector3 normalized {get{float n=(float)Math.Sqrt(x*x+y*y+z*z);return n>0?this*(1f/n):new Vector3();}}
  public static Vector3 Lerp(Vector3 a,Vector3 b,float t){return a+(b-a)*t;}
  public static bool operator ==(Vector3 a,Vector3 b){return a.x==b.x&&a.y==b.y&&a.z==b.z;}
  public static bool operator !=(Vector3 a,Vector3 b){return !(a==b);}
  public override bool Equals(object o){return o is Vector3&&this==(Vector3)o;}
  public override int GetHashCode(){return x.GetHashCode()^y.GetHashCode()^z.GetHashCode();}
 }
 public struct Vector2 {public float x,y;public Vector2(float a,float b){x=a;y=b;}public float magnitude {get{return (float)Math.Sqrt(x*x+y*y);}}
  public static Vector2 operator +(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);}
  public static Vector2 operator -(Vector2 a,Vector2 b){return new Vector2(a.x-b.x,a.y-b.y);}}
 public struct Ray {public Vector3 origin,direction;public Ray(Vector3 a,Vector3 b){origin=a;direction=b;}}
 public struct Bounds {
  public Vector3 center,size;
  public Bounds(Vector3 c,Vector3 s){center=c;size=s;}
  public Vector3 extents {get{return size*0.5f;}}
  public float SqrDistance(Vector3 p){float x=Math.Max(0,Math.Abs(p.x-center.x)-size.x/2),y=Math.Max(0,Math.Abs(p.y-center.y)-size.y/2),z=Math.Max(0,Math.Abs(p.z-center.z)-size.z/2);return x*x+y*y+z*z;}
  public void Expand(float n){size=size+new Vector3(n,n,n);}
  public bool Contains(Vector3 p){return SqrDistance(p)==0;}
  public bool Intersects(Bounds b){var d=center-b.center;var e=extents+b.extents;return Math.Abs(d.x)<=e.x&&Math.Abs(d.y)<=e.y&&Math.Abs(d.z)<=e.z;}
  public void Encapsulate(Bounds b){Vector3 lo=new Vector3(Math.Min(center.x-size.x/2,b.center.x-b.size.x/2),Math.Min(center.y-size.y/2,b.center.y-b.size.y/2),Math.Min(center.z-size.z/2,b.center.z-b.size.z/2));Vector3 hi=new Vector3(Math.Max(center.x+size.x/2,b.center.x+b.size.x/2),Math.Max(center.y+size.y/2,b.center.y+b.size.y/2),Math.Max(center.z+size.z/2,b.center.z+b.size.z/2));center=(lo+hi)*0.5f;size=hi-lo;}
  public bool IntersectRay(Ray r,out float distance){float lo=0,hi=float.MaxValue;float[] o={r.origin.x,r.origin.y,r.origin.z},d={r.direction.x,r.direction.y,r.direction.z},c={center.x,center.y,center.z},s={size.x,size.y,size.z};for(int i=0;i<3;i++){if(Math.Abs(d[i])<0.0001f){if(Math.Abs(o[i]-c[i])>s[i]/2){distance=0;return false;}}else{float a=(c[i]-s[i]/2-o[i])/d[i],b=(c[i]+s[i]/2-o[i])/d[i];lo=Math.Max(lo,Math.Min(a,b));hi=Math.Min(hi,Math.Max(a,b));if(lo>hi){distance=0;return false;}}}distance=lo;return true;}
 }
 public class Transform {public Vector3 localScale=new Vector3(1,1,1),position;public bool IsChildOf(Transform other){return this==other;}}
 public class Collider {public Transform transform=new Transform();}
 public struct RaycastHit {public Collider collider;public float distance;public Vector3 normal,point;}
 public static class Physics {
  public static Collider[] Overlaps=new Collider[0];public static RaycastHit[] Hits=new RaycastHit[0];
  public static Collider[] OverlapSphere(Vector3 p,float r,int layers){return Overlaps;}
  public static bool Linecast(Vector3 a,Vector3 b,out RaycastHit hit,int layers){hit=new RaycastHit();return false;}
  public static RaycastHit[] SphereCastAll(Vector3 p,float r,Vector3 d,float n,int layers){return Hits;}
  public static bool Raycast(Vector3 p,Vector3 d,out RaycastHit hit,float distance,int layers){hit=new RaycastHit();return false;}
 }
 public static class Mathf {
  public static float Abs(float x){return Math.Abs(x);}public static float Sign(float x){return x<0?-1:1;}public static float Min(float a,float b){return Math.Min(a,b);}public static float Max(float a,float b){return Math.Max(a,b);}public static int Max(int a,int b){return Math.Max(a,b);}public static int Clamp(int x,int a,int b){return Math.Max(a,Math.Min(b,x));}public static float Clamp(float x,float a,float b){return Math.Max(a,Math.Min(b,x));}public static float Clamp01(float x){return Clamp(x,0,1);}public static float Sqrt(float x){return (float)Math.Sqrt(x);}public static float Sin(float x){return (float)Math.Sin(x);}public static float Cos(float x){return (float)Math.Cos(x);}public static int CeilToInt(float x){return (int)Math.Ceiling(x);}public static int FloorToInt(float x){return (int)Math.Floor(x);}public static float MoveTowards(float a,float b,float d){return a+Math.Sign(b-a)*Math.Min(Math.Abs(b-a),d);}
 }
 public static class Debug {public static List<string> Messages=new List<string>();public static void Log(object message){Messages.Add(Convert.ToString(message));}public static void LogWarning(object message){Log(message);}}
 public static class Time {public static float time;}
 public static class Random {public static int Draws,Value;public static int Range(int low,int high){Draws++;return Value;}}
}
public class GameObject {public bool activeInHierarchy=true;}
public class Unit {public int Owner;public float X=500,Y=100,width=8,height=30,xI,yI;public int health=100,maxHealth=110,playerNum,collumn=31,row=6;public bool invulnerable,catchFriendly,grounded=true;public Transform transform=new Transform();public GameObject gameObject=new GameObject();public bool CatchFriendlyBullets(){return catchFriendly;}public bool IsOnGround(){return grounded;}public bool IsInQuicksand(){return false;}}
public class Block {public bool IsBouncy;}
public static class FluidController {public static bool IsSubmerged(Unit b){return false;}}
public enum HeroType {Other,BronanTheBrobarian,TheBrode,Blade,BroLee,BroveHeart,TheBrolander,CaseyBroback}
public class TestVanDammeAnim:Unit {public HeroType heroType;public Projectile projectile;public bool usingSpecial,usingSpecial2,usingSpecial3,fire,doingMelee,dashingMelee;public float JUMP_TIME=0.25f,jumpForce=200,xIBlast,xIAttackExtra;public Block blockCurrentlyStandingOn;public Vector3 parentedDiff;}
public class BroBase:TestVanDammeAnim {public enum MeleeType {Knife,Punch,ThrowingKnife}public MeleeType meleeType;}
namespace MichaelBroMod {
'@
$code += Get-CR666RegressionMethod $swing 'internal sealed class KnifeSwing'
$code += 'internal static class KnifeCombat {'
$code += Get-CR666RegressionMethod $knife 'internal static Bounds ContactBounds('
$code += @'
}
public class MichaelBro:BroBase {
 internal readonly KnifeSwing swing=new KnifeSwing();public bool throwingHeldObject;public float fireDelay;
 public int Direction{get{return transform.localScale.x<0?-1:1;}}public bool IsIncapacitated(){return false;}
 internal class Slaughter{internal float AttackMultiplier=1;}internal Slaughter slaughter=new Slaughter();
'@
$code += Get-CR666RegressionMethod $michael 'private bool CanSlash('
$code += Get-CR666RegressionMethod $michael 'public void CollectAttackThreats('
$code += @'
}}
namespace JotabroMod {
internal static class TimeStopController {internal static bool CanMove(Jotabro hero){return !hero.frozen;}}
internal class StarPlatinum {
 internal Jotabro owner;internal bool SuppressNativeAttack,dying=false;internal int fistFacing=1;
 internal StandAttackState state=new StandAttackState();internal class Pose{internal Vector2 Offset;}internal Pose visual=new Pose();
'@
$code += Get-CR666RegressionMethod $star 'private Vector2 Origin {'
$code += Get-CR666RegressionMethod $star 'private static Vector2 FistOffset('
$code += Get-CR666RegressionMethod $star 'private Vector2 FistPoint('
$code += Get-CR666RegressionMethod $star 'internal void CollectFist('
$code += '}'
$code += Get-CR666RegressionMethod $standState 'internal sealed class StandAttackState'
$code += @'
internal class Jotabro:BroBase {
 internal bool frozen,HasMookPickup=false;internal bool IsIncapacitated(){return false;}internal int Direction=1;
 internal StarPlatinum stand;internal float fireDelay,punchThreatUntil;internal Bounds lastPunch;
 internal class Grip{internal bool Active=false;}internal Grip ziplineAttack=new Grip();internal object attachedToZipline=null;
'@
$code += Get-CR666RegressionMethod $jotabro 'public void CollectAttackThreats('
$code += Get-CR666RegressionMethod $jotabro 'private static Bounds PunchBounds('
$code += @'
}}
namespace AquabroMod {
public class AquabroSkillVisual {public float Horizon;public Bounds Area;public void CollectThreat(float horizon,List<Bounds> skills){Horizon=horizon;skills.Add(Area);}}
public class Aquabro:BroBase {public List<AquabroSkillVisual> skillVisuals=new List<AquabroSkillVisual>();
'@
$code += Get-CR666RegressionMethod $aqua 'public void CollectAttackThreats('
$code += @'
}}
public class OtherProvider:BroBase {
 public bool fail;public int calls;
 public void CollectAttackThreats(float horizon,List<Bounds> melee,List<Bounds> skills){calls++;
  skills.Add(new Bounds(new Vector3(500,100,0),new Vector3(40,20,0)));
  if(fail)throw new InvalidOperationException();}
}
public class Player {public TestVanDammeAnim character;}
public static class HeroController {public static Player[] players=new Player[4];}
public class Projectile {public int playerNum;public float X,Y,projectileSize=1,life=1.7f;}
public class BulletGuidedRobrocop:Projectile {public List<Unit> targetUnits;}
public class Rocket:Projectile {public float range=28;}
public class DrunkRocket:Rocket {public float drunkSpeed=3,acceleration=100;}
public class DolphLundrenSoldier:TestVanDammeAnim {public float speed=100,HalfWidth=12,reviveTime;public bool searchingAnimation;public int healthReviveAmount=120;public DolphLundrenSoldier(){projectile=new Rocket();}public T GetComponent<T>()where T:class{return new DolfLundgrenAI{Body=this} as T;}
 public void ForceFaceDirection(int direction){transform.localScale=new Vector3(direction,1,1);}
 public float t=0.01f,holdStillTime,dashSpeedM=1;public bool dashing,ducking,IsParachuteActive;public float GetSpeed{get{return speed;}}
'@
foreach ($signature in @('protected virtual void AddSpeedLeft(', 'protected virtual void AddSpeedRight(')) {
    $code += (Get-CR666RegressionMethod $nativeAnim $signature).Replace('protected virtual', 'public')
}
$code += @'
}
public enum Enhancement {Evasion,Attack,Pursuit,ResponseTime}
public enum EnemyActionType {Move,Fire,Wait,Jump,UseSpecial2,UseSpecial3,FacePoint}
public enum MentalState {Alerted,Idle}
public class GridPoint {public int collumn,row;public GridPoint(int x,int y){collumn=x;row=y;}}
public class ActionObject {public EnemyActionType type;public GridPoint gridPoint;public float duration;}
public class DolfLundgrenAI {
 public bool enabled=true;public MentalState mentalState=MentalState.Alerted;public DolphLundrenSoldier Body;
 public float blockOffset=4,crouchTime,jumpHeldTime,jumpChargeCounter;public bool superJumping;public List<ActionObject> actionQueue=new List<ActionObject>();
 public bool hasReachApex,wantToJumpToSafety;public float superJumpCounter;
 public void NativeSuper(ref bool left,ref bool right,ref bool jump){
  if(jumpChargeCounter>0)return;
'@
# Run the native release/ascent and apex branches, including the left/right asymmetry.
$superStart = $nativeDolf.IndexOf('if (this.unit.row < base.CurrentAction.gridPoint.row', [StringComparison]::Ordinal)
$superEnd = $nativeDolf.IndexOf('}', $nativeDolf.IndexOf('this.wantToJumpToSafety = false;', $superStart))
$code += $nativeDolf.Substring($superStart, $superEnd - $superStart + 1).Replace('base.CurrentAction','CurrentAction').Replace('this.mook.','Body.')
$code += @'
 }
 public T GetComponent<T>()where T:class{return Body as T;}
 public void ClearActionQueue(bool sync){actionQueue.Clear();}
 public void AddAction(EnemyActionType t,GridPoint p,float d){actionQueue.Add(new ActionObject{type=t,gridPoint=p,duration=d});}
 public void AddAction(EnemyActionType t,float d){AddAction(t,null,d);}
 private Unit unit {get{return Body;}}private float UnitHalfWidth {get{return Body.HalfWidth;}}private ActionObject CurrentAction {get{return actionQueue[0];}}
 public float NativeTargetX(int column){return GetTargetX(new GridPoint(column,Body.row));}
 public void NativeJump(ref bool left,ref bool right,ref bool jump,ref bool fire){bool up=false,down=false,s1=false,s2=false,s3=false,s4=false;RunJumpingInput(ref left,ref right,ref up,ref down,ref jump,ref fire,ref s1,ref s2,ref s3,ref s4);}
'@
$code += (Get-CR666RegressionMethod $nativeAI 'protected virtual void RunJumpingInput(').Replace('base.transform','Body.transform')
$code += Get-CR666RegressionMethod $nativeAI 'protected float GetTargetX('
$code += (Get-CR666RegressionMethod $nativeAI 'protected virtual bool IsAtActionGridpoint(').Replace('protected virtual bool IsAtActionGridpoint(', 'public bool IsAtActionGridpoint(')
$code += @'
}
public struct CR666Input {public bool Left,Right,Fire;public float Velocity;}
'@
$code += (Get-CR666RegressionMethod $threats 'internal struct CombatThreat').Replace('internal struct CombatThreat','public struct CombatThreat')
$code += @'
public class CombatThreats {
 private readonly List<Bounds> meleeAreas=new List<Bounds>();
 public List<CombatThreat> Traces=new List<CombatThreat>();public List<Bounds> areas=new List<Bounds>();public List<Vector3> blasts=new List<Vector3>();public static Func<Vector3,float> RiskAt=p=>0;public static bool Immediate;
 private static readonly System.Reflection.FieldInfo melee=typeof(TestVanDammeAnim).GetField("doingMelee"),dash=typeof(TestVanDammeAnim).GetField("dashingMelee");
// No projectile sources in the player melee fixtures.
 private static IEnumerable<Projectile> Projectiles(){yield break;}
 private static bool Live(Projectile p){throw new NotSupportedException();}
 private static bool AlreadyHit(BulletGuidedRobrocop p,Unit b){throw new NotSupportedException();}
 private static Vector3 Predict(Unit u,Projectile p,float horizon){throw new NotSupportedException();}
 private static float Radius(Projectile p){throw new NotSupportedException();}
'@
$code += Get-CR666RegressionMethod $threats 'internal static bool MeleeAttack('
$code += Get-CR666RegressionMethod $threats 'internal void Clear('
$code += Get-CR666RegressionMethod $threats 'internal void Gather('
$code += Get-CR666RegressionMethod $threats 'internal bool InMelee('
$code += (Get-CR666RegressionMethod $threats 'internal bool Urgent(').Replace('return false;', 'return Immediate;')
$code += (Get-CR666RegressionMethod $threats 'internal float Risk(').Replace('return risk;', 'return Math.Max(risk, RiskAt(body.center));')
$code += Get-CR666RegressionMethod $threats 'internal static float Clearance('
$code += Get-CR666RegressionMethod $threats 'internal static float BlastClearance('
$code += '}'
$code += Get-CR666RegressionMethod $playerThreats 'internal static class AttackProviders'
$code += @'
public static class PlayerSkillThreats {
 public static List<Bounds> Areas=new List<Bounds>();
 private static void GatherGeometry(Unit observer,bool projectiles){Areas.Clear();SkillThreats.GatherGeometry(observer,Areas,projectiles);}
'@
$code += Get-CR666RegressionMethod $playerThreats 'internal static void GatherAreas('
$code += @'
}
public static class SkillThreats {
 public static List<Vector3> Blasts=new List<Vector3>();
 internal static List<Bounds> MeleeAreas=new List<Bounds>();
 private static Dictionary<Type,FieldInfo[]> rushTimers=new Dictionary<Type,FieldInfo[]>();
 private static void Discover(TestVanDammeAnim hero){}
 public static void GatherGeometry(Unit observer,List<Bounds> areas,bool projectiles){GatherMelee(observer,areas);areas.AddRange(MeleeAreas);}
'@
$code += Get-CR666RegressionMethod $skillThreats 'private static void GatherMelee('
$code += Get-CR666RegressionMethod $skillThreats 'internal static bool Hostile('
$code += Get-CR666RegressionMethod $skillThreats 'internal static bool Add('
$code += (Get-CR666RegressionMethod $skillThreats 'private static Bounds Sweep(').Replace('private static Bounds Sweep(', 'public static Bounds Sweep(')
$code += (Get-CR666RegressionMethod $skillThreats 'private static Bounds MeleeArea(').Replace('private static Bounds MeleeArea(', 'public static Bounds MeleeArea(')
$code += @'
}
'@
$code += (Get-CR666RegressionMethod $tactics 'internal sealed class CR666Plan').Replace('internal ', 'public ')
$code += @'
public class BossObservation {public int Owner;public CR666Plan CR666;public Unit Vehicle;public float NextEvasion;public bool Npc,Visible=true,HasCommit;public int Player;public Vector3 Position=new Vector3(550,100,0),Velocity,Aim=new Vector3(550,100,0),Committed=new Vector3(550,100,0);}
public static class Targets {public static bool Alive=true;public static bool Available(int faction,int player){return Alive&&player>=0&&HeroController.players[player].character!=null&&faction!=player;}}
public class Settings {public float CR666RocketWarmup=0.2f;public bool AttackEnabled=true;public bool Has(Unit b,Enhancement e){return e!=Enhancement.Attack||AttackEnabled;}public float Value(Unit b,Enhancement e){return 0;}}
public static class Plugin {public static Settings Settings=new Settings();public static bool Enabled=true;}
public static class MovementSpeedController {public static float Multiplier(Unit b){return 1;}}
public static class Map {public static int Width=256,Height=128,groundLayer=1,fragileLayer=2,groundAndDamageableObjects=3;public static List<Unit> units=new List<Unit>();
 public static void DisturbWildLife(float x,float y,float r,int player){}
'@
foreach ($signature in @('public static float GetBlocksX(', 'public static float GetBlocksY(', 'public static float GetBlockCenterX(', 'public static int GetCollumn(', 'public static int GetRow(', 'public static GridPoint GetGridPoint(Vector3 pos)')) {
    $code += Get-CR666RegressionMethod $nativeMap $signature
}
$code += @'
}
public static class GameModeController {public static bool IsLevelFinished(){return false;}public static bool DoesPlayerNumDamage(int a,int b){return a!=b;}}
public static class BossController {
 public static bool Clear=true,Owner=true,Lane=true,MissingObservation;public static BossObservation Memory=new BossObservation();
 public static Dictionary<Unit,BossObservation> Observations=new Dictionary<Unit,BossObservation>();
 public static Func<Vector3,Vector3,Bounds,bool> CollisionFree=(a,z,s)=>true;
 public static bool Segment(Unit b,Vector3 a,Vector3 z,Bounds s){return Clear&&CollisionFree(a,z,s);}
 public static bool Owns(Unit b){return Owner;}
 public static bool Applicable(Unit b){return true;}
 public static BossObservation Observe(Unit b){return MissingObservation?null:Memory;}
 public static bool Sight(Unit b,Vector3 p,Vector3 q){return Lane;}
 public static Bounds BodyBounds(Unit b){return new Bounds(new Vector3(b.X,b.Y+b.height/2,0),new Vector3(b.width*2,b.height,2));}
}
public static class CR666Tactics {
 public static Dictionary<DolphLundrenSoldier,bool> fireAttempts=new Dictionary<DolphLundrenSoldier,bool>();
 public static Func<Vector3,int> Supports=p=>3;
 public static Func<Vector3,float> Margins=p=>32;
 public static Func<Vector3,float> Rooms=p=>96;
 private static int SupportCount(DolphLundrenSoldier b,Vector3 p){return Supports(p);}
 internal static float Margin(DolphLundrenSoldier b,Vector3 p){return Margins(p);}
 private static float CorpseRoom(DolphLundrenSoldier b,Vector3 p){return Rooms(p);}
 private static bool Active(DolfLundgrenAI ai,DolphLundrenSoldier b,Enhancement e){return CR666Terrain.Enabled&&ai.enabled&&ai.mentalState==MentalState.Alerted;}
 private static Vector3 Muzzle(DolphLundrenSoldier b){return new Vector3(b.X+17,b.Y+18,0);}
 private static bool QueueGuidedJump(DolfLundgrenAI ai,DolphLundrenSoldier b,CR666Plan p){return false;}
'@
$code += Get-CR666RegressionMethod $tactics 'internal static void JumpInput('
$code += Get-CR666RegressionMethod $tactics 'private static bool HighEscape('
$code += Get-CR666RegressionMethod $tactics 'private static bool QueueLaunchMove('
$code += Get-CR666RegressionMethod $tactics 'private static void BlockMove('
$code += Get-CR666RegressionMethod $tactics 'private static bool BlockedMove('
$code += Get-CR666RegressionMethod $tactics 'private static void TrackJump('
$code += Get-CR666RegressionMethod $tactics 'private static bool FailedJump('
$code += Get-CR666RegressionMethod $tactics 'private static void BlockJump('
$code += Get-CR666RegressionMethod $tactics 'private static void QueueSuperJump('
$code += Get-CR666RegressionMethod $tactics 'internal static void FireOrigin('
$code += Get-CR666RegressionMethod $tactics 'internal static bool AttackTarget('
$code += Get-CR666RegressionMethod $tactics 'internal static void FaceTarget('
$code += Get-CR666RegressionMethod $tactics 'internal static bool HoldLauncher('
$code += Get-CR666RegressionMethod $tactics 'internal static float RocketWarmup('
$code += Get-CR666RegressionMethod $tactics 'private static Bounds Shape('
foreach ($signature in @('private static BossObservation EscapeMemory(', 'private static void SampleDamage(', 'private static bool EscapeLanding(', 'private static bool SuperRoute(', 'private static void StartForcedJump(', 'private static void ForcedFailure(', 'private static bool ForcedEscape(')) {
    $code += Get-CR666RegressionMethod $tactics $signature
}
foreach ($signature in @('private static CR666Plan Plan(', 'private static bool Eligible(', 'private static bool Special(', 'private static bool LowHealth(', 'private static float WantedMargin(', 'internal static float TargetX(', 'internal static float MoveStopX(', 'internal static bool BeginFireAttempt(', 'internal static void RecordFireAttempt(', 'internal static bool FireSoundAllowed(', 'internal static void EndFireAttempt(', 'internal static bool Supported(', 'internal static bool Walk(', 'internal static bool CanMoveToward(', 'private static void CombatMovementInput(', 'private static void Evade(', 'internal static void PrepareInput(', 'internal static void MobileInput(', 'internal static bool BeginInput(', 'internal static bool Retreat(', 'internal static void LandingInput(')) {
    $code += Get-CR666RegressionMethod $tactics $signature
}
$code += @'
}
public static class CR666Terrain {
 public static string JumpRejection;public static int FlightChecks;
 public static float Remaining=100;public static bool Enabled=true;
 internal static bool Active(Unit b){return Enabled;}
 public static Func<float,float> TerrainHeight;
 private static bool Floor(DolphLundrenSoldier b,Vector3 p,float d,ICollection<Collider> removed,out Vector3 floor){floor=new Vector3(p.x,removed!=null?Remaining:TerrainHeight==null?b.Y:TerrainHeight(p.x),0);return floor.y<=p.y+2&&floor.y>=p.y-d;}
'@
$code += Get-CR666RegressionMethod $terrain 'internal static bool HighGround('
$code += Get-CR666RegressionMethod $terrain 'internal static bool HighGroundFrom('
$code += Get-CR666RegressionMethod $terrain 'internal static bool HighSurfaceFrom('
$code += Get-CR666RegressionMethod $terrain 'internal static bool JumpRoute('
$code += Get-CR666RegressionMethod $terrain 'internal static bool JumpFrom('
$flightMethod = Get-CR666RegressionMethod $terrain 'private static bool FlightFrom('
$code += $flightMethod.Insert($flightMethod.IndexOf('{') + 1, 'FlightChecks++;')
foreach ($signature in @('internal static bool RemainingJump(', 'private static bool RejectJump(', 'internal static bool Landing(', 'internal static bool Jump(', 'internal static void Cancel(', 'internal static bool PreservesHeight(', 'internal static bool BlastSupport(', 'private static bool HitAt(', 'private static Unit ShotTarget(', 'private static bool ShotWindow(', 'private static bool ExplosionSupport(', 'internal static bool Weapon(')) {
    $code += Get-CR666RegressionMethod $terrain $signature
}
$code += @'
}
public enum ActionState {Idle}
public class LauncherBase {public ActionState actionState;public Transform transform=new Transform();}
public class LauncherSprite {public void SetLowerLeftPixel(float x,float y){}}
public class LauncherGlow {public bool enabled;}
public class LauncherSound {public int Beeps;public void PlaySoundEffectAt(params object[] a){Beeps++;}}
public class LauncherSoundHolder {public object missSounds;}
public class NativeLauncher:LauncherBase {
 public float t=0.005f,fireDelay,reviveTime,siegeModeCounter,rocketLauncherBeepCounter,fireCounter,fireRate=0.2f;
 public bool fire,hasAnnouncedSiege;public int rollingFrames,siegeModeFrame,rocketLauncherBeepCount,gunSpritePixelWidth=32,gunSpritePixelHeight=32,Shots;
 public LauncherSprite gunSprite=new LauncherSprite();public LauncherGlow rocketLauncherGlow=new LauncherGlow();
 public LauncherSound sound=new LauncherSound();public LauncherSoundHolder soundHolder=new LauncherSoundHolder();
 private void PlayAttack4Sound(float a,float b){}private void ChangeFrame(){}private void UseFire(){Shots++;}
'@
$code += (Get-CR666RegressionMethod $nativeBody 'protected override void RunFiring(').Replace('protected override void RunFiring(', 'public void RunFiring(')
$code += @'
}
// Execute the native call order with the actual patch predicates. Replace only Unity side effects.
public class FireProbe:DolphLundrenSoldier {
 public int Spawned,Sounds;public float SpawnX,SpawnY,SpawnVX,SpawnVY;
 public void Attempt(){bool tracked;Prefix(this,out tracked);try{UseFire();}finally{Postfix(this,tracked);}}
 private void FireWeapon(float x,float y,float xSpeed,float ySpeed){
  if(!Prefix(this,ref x,ref y,xSpeed,ySpeed))return;
  Spawned++;SpawnX=x;SpawnY=y;SpawnVX=xSpeed;SpawnVY=ySpeed;
 }
 private void PlayAttackSound(){if(Prefix(this))Sounds++;}
'@
$code += (Get-CR666RegressionMethod $nativeBody 'protected override void UseFire(').Replace('protected override void UseFire(', 'private void UseFire(')
foreach ($signature in @('private static void Prefix(DolphLundrenSoldier __instance, out bool __state)', 'private static void Postfix(DolphLundrenSoldier __instance, bool __state)', 'private static bool Prefix(TestVanDammeAnim __instance)', 'private static bool Prefix(DolphLundrenSoldier __instance, ref float x, ref float y, float xSpeed, float ySpeed)')) {
    $code += Get-CR666RegressionMethod $tactics $signature
}
$code += @'
}
public static class CR666OfflineRegression {
 private static int checks;
 private static void Check(bool result,string name){checks++;if(!result)throw new Exception(name);}
 private static DolphLundrenSoldier Reset(){Physics.Hits=new RaycastHit[0];Physics.Overlaps=new Collider[0];Map.units.Clear();PlayerSkillThreats.Areas.Clear();
  CR666Terrain.TerrainHeight=null;BossController.MissingObservation=false;
  for(int player=0;player<4;player++)HeroController.players[player]=new Player();
  HeroController.players[0].character=new BroBase{X=550,playerNum=0};
  UnityEngine.Debug.Messages.Clear();CombatThreats.RiskAt=p=>0;CombatThreats.Immediate=false;CR666Terrain.Remaining=100;CR666Terrain.Enabled=true;Time.time=0;Targets.Alive=true;BossController.Clear=true;BossController.CollisionFree=(a,z,s)=>true;BossController.Owner=true;BossController.Lane=true;BossController.Observations.Clear();BossController.Memory=new BossObservation();CR666Tactics.Rooms=p=>96;CR666Tactics.Supports=p=>3;CR666Tactics.Margins=p=>32;var body=new DolphLundrenSoldier{playerNum=-1};BossController.Observations[body]=BossController.Memory;return body;}
 private static bool Fire(DolphLundrenSoldier b){return CR666Terrain.Weapon(b,517,115,160,0);}
 private static DolfLundgrenAI AI(DolphLundrenSoldier b,EnemyActionType type){var ai=new DolfLundgrenAI{Body=b};ai.AddAction(type,new GridPoint(33,6),0.75f);BossController.Observations[b]=BossController.Memory;return ai;}
 private static void Input(DolfLundgrenAI ai,ref bool left,ref bool right,ref bool jump,ref bool fire){
  var received=new CR666Input{Left=left,Right=right,Fire=fire,Velocity=ai.Body.xI};
  if(CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire)){
   // Native Wait clears input, Fire sets its fire bit. Move should be handled before native auto-jumps.
   left=right=jump=fire=false;if(ai.actionQueue.Count>0&&ai.actionQueue[0].type==EnemyActionType.Fire)fire=true;
   if(ai.actionQueue.Count>0&&ai.actionQueue[0].type==EnemyActionType.Jump)ai.NativeJump(ref left,ref right,ref jump,ref fire);
   if(ai.actionQueue.Count>0&&ai.actionQueue[0].type==EnemyActionType.UseSpecial2)ai.NativeSuper(ref left,ref right,ref jump);
  }
  CR666Tactics.JumpInput(ai,ref left,ref right,jump);
  CR666Tactics.MobileInput(ai,ref left,ref right,ref fire,false,false,false,received);
  CR666Tactics.LandingInput(ai,ref left,ref right,received);
 }
 private static CR666Plan ArmStall(DolfLundgrenAI ai){
  bool l=false,r=false,j=false,f=true;float origin=ai.Body.X;
  Input(ai,ref l,ref r,ref j,ref f);
  for(int tick=1;tick<=7;tick++){
   Time.time=tick*0.1f;ai.Body.X=origin+(tick%2==0?1:-1);
   if(tick==1||tick==4||tick==7)ai.Body.health-=6;
   Input(ai,ref l,ref r,ref j,ref f);
  }
  CR666Plan plan=BossController.Observations[ai.Body].CR666;
  Check(plan.Forced,"repeated health loss and small actual range force escape without threat/visibility/cooldown");
  return plan;
 }
 private static void ForcedSuper(int side,float width,float offset,bool approach){
  var boss=Reset();float origin=500+offset;boss.X=origin;boss.width=width;
  boss.collumn=Map.GetCollumn(boss.X);boss.row=Map.GetRow(boss.Y);boss.jumpForce=260;
  var ai=AI(boss,EnemyActionType.Wait);ai.blockOffset=offset;
  BossController.Memory.Visible=false;BossController.Memory.Player=-1;BossController.Memory.NextEvasion=1000;
  BossController.MissingObservation=true;
  CR666Terrain.TerrainHeight=x=>100;
  float safeDistance=approach?60:48;
  CombatThreats.RiskAt=p=>p.y<130&&side*(p.x-origin)<safeDistance?2:0;
  float span=width==8?224:288;
  CR666Tactics.Supports=p=>Math.Abs(p.x-origin)<span/2?3:0;
  BossController.CollisionFree=(a,z,s)=>Math.Abs(z.x-origin)<span/2 &&
   (side*(z.x-origin)>=-3) && (!approach||z.y<=104||side*(z.x-origin)>=24);
  var plan=ArmStall(ai);bool l=false,r=false,j=false,f=true;
  for(int tick=0;tick<40&&plan.TrackedJump==null&&plan.LaunchMove==null;tick++){
   Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);
  }
  Check(approach?plan.LaunchMove!=null:plan.TrackedJump!=null,"forced super route found side="+side+" approach="+approach+" reason="+plan.LastEscapeRejection);
  Input(ai,ref l,ref r,ref j,ref f);
  if(approach){
   var move=plan.LaunchMove;
   Check(ai.actionQueue[0]==move&&(side>0?r:l)&&!j&&!f,"forced approach emits movement despite absent observation");
   Check(CombatThreats.RiskAt(new Vector3(plan.LaunchStop,100,0))==2,"launch gap can remain in attack range");
   bool stable=true;
   for(int tick=0;tick<200&&plan.TrackedJump==null;tick++){
    if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
    boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
    if(ai.actionQueue.Count>0&&ai.actionQueue[0]==move&&ai.IsAtActionGridpoint(move))ai.actionQueue.RemoveAt(0);
    Input(ai,ref l,ref r,ref j,ref f);
    if(plan.TrackedJump==null&&plan.LaunchMove!=move)stable=false;
   }
   Check(stable&&plan.TrackedJump!=null&&j,"native approach completion chains into actual jump without Fire/Wait");
  }else Input(ai,ref l,ref r,ref j,ref f);
  Check(j&&ai.actionQueue[0].type==EnemyActionType.UseSpecial2&&boss.yI==440&&!f,
   "forced choice reaches native jump bit and vertical impulse");
  float before=CombatThreats.RiskAt(new Vector3(origin,100,0));bool clear=true,restored=false;
  boss.grounded=false;
  for(int tick=0;tick<240;tick++){
   Vector3 previous=new Vector3(boss.X,boss.Y,0);
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;Time.time+=boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);
   if(boss.yI<0&&boss.Y<=100){boss.Y=100;boss.grounded=true;break;}
   if(!BossController.CollisionFree(previous,new Vector3(boss.X,boss.Y,0),new Bounds()))clear=false;
   if(tick==12){ai.actionQueue.Clear();restored=true;}
   Input(ai,ref l,ref r,ref j,ref f);
  }
  Input(ai,ref l,ref r,ref j,ref f);
  Check(clear&&restored&&boss.grounded&&side*(boss.X-origin)>=safeDistance&&CombatThreats.RiskAt(new Vector3(boss.X,boss.Y,0))<before,
   "forced native input simulation lands after real displacement with less risk side="+side+" x="+boss.X+" expected="+plan.Landing.x+" reason="+plan.LastEscapeRejection+" logs="+String.Join(" | ",UnityEngine.Debug.Messages.ToArray()));
  Check(!plan.Forced&&!plan.HasLanding,"safe measured landing completes the forced flow x="+boss.X+" expected="+plan.Landing.x+" has="+plan.HasLanding+" reason="+plan.LastEscapeRejection);
  Console.WriteLine("Forced side={0} width={1} offset={2} approach={3} travel={4:F1} risk={5}->0",side,width,offset,approach,boss.X-origin,before);
 }
 private static void ForcedApproachFailures(){
  for(int failure=0;failure<4;failure++){
   var boss=Reset();var ai=AI(boss,EnemyActionType.Wait);BossController.MissingObservation=true;
   CR666Terrain.TerrainHeight=x=>100;bool sealedRoof=false;
   BossController.CollisionFree=(a,z,s)=>z.x>=497&&(!sealedRoof&&(z.y<=104||z.x>=524));
   var plan=ArmStall(ai);bool l=false,r=false,j=false,f=true;
   for(int tick=0;tick<30&&plan.LaunchMove==null;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
   var move=plan.LaunchMove;Check(move!=null,"forced approach failure fixture establishes a real queued move");
   if(failure==0)Time.time+=0.4f;
   if(failure==1){ai.actionQueue.Clear();Time.time+=0.01f;}
   if(failure==2){sealedRoof=true;Time.time+=0.11f;}
   if(failure==3){CombatThreats.RiskAt=p=>p.x>520?3:0;Time.time+=0.11f;}
   Input(ai,ref l,ref r,ref j,ref f);
   Check(plan.Forced&&plan.LaunchMove==null&&plan.BlockedDirection==1&&!j&&!f,
    "blocked, removed, changed roof or changed landing danger interrupts approach case="+failure+" reason="+plan.LastEscapeRejection);
   Check(plan.LastEscapeRejection.Contains(failure==0?"progress":failure==1?"removed":"changed"),"approach reports actual failure category");
   for(int tick=0;tick<5;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
   Check(plan.LaunchMove!=move&&!r&&!j,"failed approach is not immediately repeated or oscillated");
  }
 }
 private static void ForcedAirDanger(){
  var boss=Reset();var ai=AI(boss,EnemyActionType.Fire);BossController.MissingObservation=true;
  CR666Terrain.TerrainHeight=x=>100;var plan=ArmStall(ai);
  bool l=false,r=false,j=false,f=true;Input(ai,ref l,ref r,ref j,ref f);boss.grounded=false;
  for(int tick=0;tick<20;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;Time.time+=boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);Input(ai,ref l,ref r,ref j,ref f);
  }
  int oldColumn=plan.TrackedJump.gridPoint.collumn;float oldLanding=plan.Landing.x;
  CombatThreats.RiskAt=p=>p.y<140&&Math.Abs(p.x-oldLanding)<12?3:0;
  Time.time+=0.11f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.Forced&&plan.HasLanding&&plan.TrackedJump.gridPoint.collumn!=oldColumn&&ai.hasReachApex,
   "new airborne landing threat selects a different checked descent without another upward boost");
  for(int tick=0;tick<150;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;Time.time+=boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);
   if(boss.yI<0&&boss.Y<=100){boss.Y=100;boss.grounded=true;break;}
   Input(ai,ref l,ref r,ref j,ref f);
  }
  Input(ai,ref l,ref r,ref j,ref f);
  Check(!plan.Forced&&CombatThreats.RiskAt(new Vector3(boss.X,100,0))==0,"changed flight actually lands beyond the newly dangerous footprint");
 }
 private static void ForcedFailures(){
  var boss=Reset();var ai=AI(boss,EnemyActionType.Fire);BossController.MissingObservation=true;
  var plan=ArmStall(ai);bool l=false,r=false,j=false,f=true;
  Check(plan.TrackedJump!=null,"missing threats still allow terrain checked native super jump");
  int failed=plan.TrackedJump.gridPoint.collumn<boss.collumn?-1:1;
  Time.time+=0.4f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.Forced&&plan.TrackedJump==null&&plan.FailedJumpDirection==failed&&!j&&!f,
   "no lift-off records failure and keeps mandatory flow");
  Time.time+=0.11f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.TrackedJump!=null&&(plan.TrackedJump.gridPoint.collumn<boss.collumn?-1:1)==-failed,
   "failed launch direction is not immediately repeated");
  ai.actionQueue.Clear();Time.time+=0.01f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.TrackedJump==null&&plan.LastEscapeRejection.Contains("removed"),"grounded native premature stop replans");
  boss=Reset();ai=AI(boss,EnemyActionType.Wait);BossController.MissingObservation=true;
  bool open=false;BossController.CollisionFree=(a,z,s)=>open||z.y<=104&&Math.Abs(z.x-500)<4;
  plan=ArmStall(ai);
  bool budget=true;
  for(int tick=0;tick<40;tick++){Time.time+=0.1f;int previous=CR666Terrain.FlightChecks;Input(ai,ref l,ref r,ref j,ref f);budget&=CR666Terrain.FlightChecks-previous<=12;}
  Check(budget,"forced route search stays within twelve full flight simulations per slice");
  Check(plan.Forced&&plan.ForcedCursor>28&&!j&&!l&&!r&&!f&&
   (plan.LastEscapeRejection.Contains("ceiling or wall")||plan.LastEscapeRejection.Contains("approach lacks")),
   "sealed exit has concrete reason and bounded continuing search without unsafe input");
  open=true;
  for(int tick=0;tick<20&&plan.TrackedJump==null;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.TrackedJump!=null&&j,"terrain change retries super jump without requiring another hit");
  boss.grounded=false;boss.Y+=25;boss.row=Map.GetRow(boss.Y);boss.yI=300;
  open=false;Time.time+=0.11f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.Forced&&!plan.HasLanding&&!l&&!r&&!j&&ai.hasReachApex,
   "new airborne obstruction stops forced ascent and does not steer through terrain");
  boss.grounded=true;boss.Y=100;boss.row=Map.GetRow(boss.Y);Time.time+=0.1f;
  Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.Forced&&plan.TrackedJump==null&&plan.LastEscapeRejection.Contains("landing"),"failed landing keeps escape active");
  // Large movement and a lone hit must not be interpreted as the recorded stall.
  boss=Reset();ai=AI(boss,EnemyActionType.Wait);Input(ai,ref l,ref r,ref j,ref f);
  for(int tick=1;tick<=10;tick++){Time.time=tick*0.1f;boss.X+=10;boss.health--;Input(ai,ref l,ref r,ref j,ref f);}
  Check(!BossController.Memory.CR666.Forced,"effective travel avoids false stalled-hit detection");
  boss=Reset();ai=AI(boss,EnemyActionType.Wait);Input(ai,ref l,ref r,ref j,ref f);
  boss.health-=6;Time.time=0.1f;Input(ai,ref l,ref r,ref j,ref f);Time.time=0.8f;Input(ai,ref l,ref r,ref j,ref f);
  Check(!BossController.Memory.CR666.Forced,"one health loss does not force a repeated-hit escape");
  boss=Reset();ai=AI(boss,EnemyActionType.Wait);BossController.MissingObservation=true;
  plan=ArmStall(ai);Time.time+=0.4f;Input(ai,ref l,ref r,ref j,ref f);
  Time.time+=0.11f;Input(ai,ref l,ref r,ref j,ref f);Time.time+=0.4f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.FailedLeftUntil>Time.time&&plan.FailedRightUntil>Time.time,"both failed takeoff directions retain independent retry delays");
  boss=Reset();ai=AI(boss,EnemyActionType.Wait);BossController.MissingObservation=true;
  bool roof=true;BossController.CollisionFree=(a,z,s)=>!roof||z.y<=104;
  plan=ArmStall(ai);
  for(int tick=0;tick<40&&plan.LaunchMove==null;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
  var alternative=plan.LaunchMove;float walkStart=boss.X;
  Check(alternative!=null&&plan.LaunchTarget==null,"no safe super route permits a checked supported alternative walk");
  for(int tick=0;tick<150&&plan.LaunchMove!=null;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(ai.actionQueue[0]==alternative&&ai.IsAtActionGridpoint(alternative))ai.actionQueue.RemoveAt(0);
   Input(ai,ref l,ref r,ref j,ref f);
  }
  Check(Math.Abs(boss.X-walkStart)>32&&plan.Forced&&plan.LaunchMove==null,"alternative walk completes with actual progress while retaining super escape priority");
  roof=false;
  for(int tick=0;tick<20&&plan.TrackedJump==null;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.TrackedJump!=null&&j,"opening after alternative walk resumes native super jump");
 }
 private static void NarrowPit(int side,bool forced=false){
  // Test Evan2 at 91.354 s. The right wall touches the hull. The first safe left
  // center is eight columns away. Block one bank at a time to exercise both routes.
  var boss=Reset();boss.X=1723.942f;boss.Y=248;boss.row=16;boss.collumn=108;boss.width=12;boss.health=64;
  boss.speed=95*2.2f;boss.jumpForce=260;boss.JUMP_TIME=0.123f;boss.xIBlast=-3.23556f;
  var hero=new MichaelBroMod.MichaelBro{X=1705.806f,Y=248,playerNum=0,fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  HeroController.players[0].character=hero;BossController.Memory.Aim=new Vector3(hero.X,hero.Y,0);
  var ai=AI(boss,EnemyActionType.Fire);ai.AddAction(EnemyActionType.Wait,0.2f);ai.blockOffset=-3.166667f;
  ai.jumpChargeCounter=0.4f;ai.hasReachApex=true;
  CR666Terrain.TerrainHeight=x=>x<=1640||x>=1736?344:248;
  CR666Tactics.Margins=p=>p.y<344?32:side>0?p.x-1736-12:1640-p.x-12;
  bool ceiling=true;
  BossController.CollisionFree=(a,z,s)=>(!ceiling||z.y+28<372)&&(z.y>=344||z.x>=1684&&z.x<=1724.1f)&&
   !(z.x+11>=1800&&z.y+27>=384&&z.y<456);
  bool l=false,r=false,j=false,f=true;
  Input(ai,ref l,ref r,ref j,ref f);var plan=BossController.Memory.CR666;
  Check(ai.actionQueue[0].type==EnemyActionType.Fire&&!j&&plan.LastEscapeRejection.Contains("no reachable safer high ground"),"low ceiling vetoes super jump even when a higher bank exists");
  if(forced)plan=ArmStall(ai);
  ceiling=false;Time.time=forced?Time.time+0.1f:0.2f;Input(ai,ref l,ref r,ref j,ref f);
  if(forced)for(int tick=0;tick<24&&plan.TrackedJump==null;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(ai.actionQueue.Count==1&&ai.actionQueue[0]==plan.HighJump&&plan.HighJump.type==EnemyActionType.UseSpecial2&&
   plan.HighJump.gridPoint.row==22&&j&&!l&&!r&&plan.Landing.y==344&&plan.LastEscapeRejection==null,"pit replaces Fire/Wait with vertical native launch, side="+side);
  Check(side>0?plan.HighJump.gridPoint.collumn>=111:plan.HighJump.gridPoint.collumn<=100,"target column reaches safe bank beyond wall");
  Targets.Alive=false;Input(ai,ref l,ref r,ref j,ref f);
  Check(forced?j&&!f&&plan.HasLanding:!j&&!l&&!r&&!f&&!plan.HasLanding,"target loss preserves forced escape and cancels optional pursuit");
  Targets.Alive=true;Input(ai,ref l,ref r,ref j,ref f);
  Check(j&&!l&&!r&&plan.HasLanding,"grounded recheck preserves vertical takeoff instead of testing a diagonal route");
  var start=new Vector3(boss.X,boss.Y,0);var shape=new Bounds(start+Vector3.up*13,new Vector3(24,26,2));
  bool steered=false,clear=true;boss.grounded=false;
  for(int tick=0;tick<150;tick++){
   if(l||r){steered=true;if(boss.Y<344||(l?-1:1)!=side)clear=false;}
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();
   boss.X+=(boss.xI+boss.xIBlast)*boss.t;boss.xIBlast*=1-4*boss.t;boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(boss.yI<0&&boss.Y<=344)break;
   if(!BossController.CollisionFree(start,new Vector3(boss.X,boss.Y,0),shape))clear=false;
   Input(ai,ref l,ref r,ref j,ref f);
  }
  var end=new Vector3(boss.X,344,0);float before=plan.Threats.Risk(shape,Vector3.zero),after=plan.Threats.Risk(shape,end-start);
  Check(steered&&clear&&boss.yI<0&&boss.Y<=344&&CR666Terrain.TerrainHeight(boss.X)==344&&CR666Tactics.Margin(boss,end)>=24&&Math.Abs(boss.X-plan.Landing.x)<5,
   "native super input clears wall and approaches bank, side="+side+" x="+boss.X+" expected="+plan.Landing.x);
  Check(!plan.Threats.InMelee(shape,end-start)&&after<before,"actual simulated stop leaves melee and reduces risk");
  if(forced){
   boss.Y=344;boss.grounded=true;boss.row=Map.GetRow(boss.Y);Input(ai,ref l,ref r,ref j,ref f);
   Check(!plan.Forced,"forced high bank escape actually lands safely");
  }
  Console.WriteLine("Pit side={0} input travel={1:F1}, rise=96, risk={2:F3}->{3:F3}",side,boss.X-start.x,before,after);
 }
 private static void ProactiveOverhangPit(int side){
  const float origin=1669.372f;
  var boss=Reset();boss.X=origin;boss.Y=264;boss.row=17;boss.collumn=104;boss.width=12;boss.speed=95*2.2f;
  boss.jumpForce=260;boss.JUMP_TIME=0.123f;
  var hero=new MichaelBroMod.MichaelBro{X=origin+side*26.7466f,Y=264,playerNum=0,fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  HeroController.players[0].character=hero;BossController.Memory.Aim=new Vector3(hero.X,hero.Y,0);
  var ai=AI(boss,EnemyActionType.Fire);ai.AddAction(EnemyActionType.Wait,0.2f);ai.blockOffset=-3.166667f;
  Func<float,float> local=x=>origin+side*(x-origin);
  CR666Terrain.TerrainHeight=x=>local(x)<=1640||local(x)>=1752?344:264;
  CR666Tactics.Supports=p=>p.y>=344?(local(p.x)<=1628||local(p.x)>=1764?3:0):(local(p.x)>=1668&&local(p.x)<=1732?3:0);
  CR666Tactics.Margins=p=>p.y<344?24:local(p.x)<=1640?1640-local(p.x)-12:local(p.x)-1752-12;
  bool sealedRoof=false;
  BossController.CollisionFree=(a,z,s)=>{
   float x=local(z.x);
   if(sealedRoof&&z.y+27>=296)return false;
   if(z.y<344&&(x<1668||x>1732))return false;
   return !(x-11<1672&&x+11>1656&&z.y+27>=296&&z.y<312);
  };
  int direct=0;GridPoint target;Vector3 landing;
  for(int d=-10;d<=10;d++)if(CR666Terrain.HighGround(ai,boss.collumn+d,out target,out landing))direct++;
  Check(direct==0,"overhang blocks every direct high jump, side="+side);
  bool l=false,r=false,j=false,f=true;Input(ai,ref l,ref r,ref j,ref f);
  var plan=BossController.Memory.CR666;
  for(int tick=0;tick<50&&plan.LaunchMove==null;tick++){Time.time+=0.16f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.LaunchMove!=null&&ai.actionQueue[0]==plan.LaunchMove&&!j&&(side>0?r:l),
   "pre-hit planner queues checked approach under an overhang, side="+side);
  var initialMove=plan.LaunchMove;
  var start=new Vector3(boss.X,boss.Y,0);var shape=new Bounds(start+Vector3.up*13,new Vector3(24,26,2));
  Check(plan.Threats.InMelee(shape,new Vector3(CR666Tactics.MoveStopX(boss,boss.X,ai.NativeTargetX(initialMove.gridPoint.collumn))-boss.X,0,0)),
   "pre-hit approach may remain threatened while a safe high-ground route is planned");
  sealedRoof=true;Time.time+=0.06f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.LaunchMove==null&&!j,"changed ceiling cancels the pre-hit route");
  sealedRoof=false;
  for(int tick=0;tick<50&&plan.LaunchMove==null;tick++){Time.time+=0.16f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.LaunchMove!=null,"pre-hit route is reconsidered after the ceiling changes");
  bool clear=true,stable=true;initialMove=plan.LaunchMove;
  for(int tick=0;tick<100&&!j;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(ai.actionQueue[0].type==EnemyActionType.Move&&ai.IsAtActionGridpoint(ai.actionQueue[0]))ai.actionQueue.RemoveAt(0);
   Input(ai,ref l,ref r,ref j,ref f);
   if(!j&&ai.actionQueue[0]!=initialMove&&ai.actionQueue[0].type!=EnemyActionType.Wait)stable=false;
  }
  Check(j&&clear&&stable&&plan.LaunchMove==null&&ai.actionQueue[0]==plan.HighJump,
   "proactive approach chains into the checked native high jump");
  Check(!l&&!r&&boss.xI==0,"proactive high-jump ascent clears residual approach input");
  float launchX=boss.X;boss.grounded=false;
  for(int tick=0;tick<180;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(boss.yI<0&&boss.Y<=344)break;
   if(!BossController.CollisionFree(start,new Vector3(boss.X,boss.Y,0),shape))clear=false;
   Input(ai,ref l,ref r,ref j,ref f);
  }
  var end=new Vector3(boss.X,344,0);
  Check(clear&&boss.yI<0&&boss.Y<=344&&CR666Terrain.TerrainHeight(boss.X)==344&&CR666Tactics.Margin(boss,end)>=24&&Math.Abs(boss.X-plan.Landing.x)<5,
   "proactive super jump safely lands on the far bank");
  Check(!plan.Threats.InMelee(shape,end-start)&&plan.Threats.Risk(shape,end-start)<plan.Threats.Risk(shape,Vector3.zero),
   "proactive overhang escape leaves the attack envelope");
  Console.WriteLine("Proactive overhang side={0} approach={1:F1}, jump={2:F1}",side,launchX-start.x,boss.X-launchX);
 }
 private static void OverhangPit(int side){
  const float origin=1669.372f;
  var boss=Reset();boss.X=origin;boss.Y=264;boss.row=17;boss.collumn=104;boss.width=12;boss.speed=95*2.2f;
  boss.jumpForce=260;boss.JUMP_TIME=0.123f;
  var hero=new MichaelBroMod.MichaelBro{X=origin+side*26.7466f,Y=264,playerNum=0,fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  HeroController.players[0].character=hero;BossController.Memory.Aim=new Vector3(hero.X,hero.Y,0);
  var ai=AI(boss,EnemyActionType.Fire);ai.AddAction(EnemyActionType.Wait,0.2f);ai.blockOffset=-3.166667f;
  Func<float,float> local=x=>origin+side*(x-origin);
  CR666Terrain.TerrainHeight=x=>local(x)<=1640||local(x)>=1752?344:264;
  CR666Tactics.Supports=p=>p.y>=344?(local(p.x)<=1628||local(p.x)>=1764?3:0):(local(p.x)>=1668&&local(p.x)<=1732?3:0);
  CR666Tactics.Margins=p=>p.y<344?24:local(p.x)<=1640?1640-local(p.x)-12:local(p.x)-1752-12;
  bool sealedRoof=false;
  BossController.CollisionFree=(a,z,s)=>{
   float x=local(z.x);
   if(sealedRoof&&z.y+27>=296)return false;
   if(z.y<344&&(x<1668||x>1732))return false;
   return !(x-11<1672&&x+11>1656&&z.y+27>=296&&z.y<312);
  };
  int direct=0;GridPoint target;Vector3 landing;
  for(int d=-10;d<=10;d++)if(CR666Terrain.HighGround(ai,boss.collumn+d,out target,out landing))direct++;
  Check(direct==0,"overhang blocks every direct high jump, side="+side);
   bool l=false,r=false,j=false,f=true;Input(ai,ref l,ref r,ref j,ref f);
  Check(BossController.Memory.CR666.LaunchMove==null&&!j,"overhang approach waits for stalled-hit trigger after removing duplicate super planner");
  var plan=ArmStall(ai);
   for(int tick=0;tick<50&&plan.LaunchMove==null;tick++){Time.time+=0.16f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.LaunchMove!=null&&ai.actionQueue[0]==plan.LaunchMove&&!j&&(side>0?r:l),"checked approach moves under overhang despite melee, side="+side);
  var initialMove=plan.LaunchMove;
  var start=new Vector3(boss.X,boss.Y,0);var shape=new Bounds(start+Vector3.up*13,new Vector3(24,26,2));
  Check(plan.Threats.InMelee(shape,new Vector3(CR666Tactics.MoveStopX(boss,boss.X,ai.NativeTargetX(initialMove.gridPoint.collumn))-boss.X,0,0)),"approach stop remains inside attack and requires second stage");
  // A terrain change must discard the cached approach instead of preserving a stale jump.
   sealedRoof=true;Time.time+=0.11f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.LaunchMove==null&&!j,"new ceiling invalidates pending approach");
   sealedRoof=false;for(int tick=0;tick<50&&plan.LaunchMove==null;tick++){Time.time+=0.16f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.LaunchMove!=null,"clear route can be planned again");
  bool clear=true,stable=true;initialMove=plan.LaunchMove;
  for(int tick=0;tick<100&&!j;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(!BossController.CollisionFree(start,new Vector3(boss.X,boss.Y,0),shape))clear=false;
    if(ai.actionQueue[0].type==EnemyActionType.Move&&ai.IsAtActionGridpoint(ai.actionQueue[0]))ai.actionQueue.RemoveAt(0);
   Input(ai,ref l,ref r,ref j,ref f);
    if(!j&&ai.actionQueue[0]!=initialMove&&ai.actionQueue[0].type!=EnemyActionType.Wait)stable=false;
  }
  Check(j&&clear&&stable&&plan.LaunchMove==null&&ai.actionQueue[0]==plan.HighJump,"approach retains direction then switches to checked high jump");
  Check(!l&&!r&&boss.xI==0,"takeoff clears approach velocity on both sides");
  float launchX=boss.X;boss.grounded=false;
  for(int tick=0;tick<180;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;boss.yI-=1100*boss.t;boss.Y+=boss.yI*boss.t;
   boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(boss.yI<0&&boss.Y<=344)break;
   if(!BossController.CollisionFree(start,new Vector3(boss.X,boss.Y,0),shape))clear=false;
   Input(ai,ref l,ref r,ref j,ref f);
  }
  var end=new Vector3(boss.X,344,0);
  Check(clear&&boss.yI<0&&boss.Y<=344&&CR666Terrain.TerrainHeight(boss.X)==344&&CR666Tactics.Margin(boss,end)>=24&&Math.Abs(boss.X-plan.Landing.x)<5,"approach and native jump reach bank without roof or wall collision, side="+side+" x="+boss.X+" expected="+plan.Landing.x+" y="+boss.Y+" clear="+clear+" reason="+plan.LastEscapeRejection);
  Check(!plan.Threats.InMelee(shape,end-start)&&plan.Threats.Risk(shape,end-start)<plan.Threats.Risk(shape,Vector3.zero),"two-stage escape leaves attack envelope");
  boss.Y=344;boss.grounded=true;boss.row=Map.GetRow(boss.Y);Input(ai,ref l,ref r,ref j,ref f);
  Check(!plan.Forced,"replacement flow completes the original overhang fixture after actual simulated landing");
  Console.WriteLine("Overhang side={0} approach={1:F1}, jump={2:F1}, rise=80",side,launchX-start.x,boss.X-launchX);
 }
 private static void ContinuousEscape(int side,float origin,float slotWidth){
  var boss=Reset();boss.X=origin;boss.Y=100;boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(origin);
  boss.width=8;boss.HalfWidth=12;boss.speed=100;boss.jumpForce=260;boss.JUMP_TIME=0.123f;
  var ai=AI(boss,EnemyActionType.Fire);ai.blockOffset=1.75f;
  BossController.Memory.Aim=new Vector3(origin-side*40,100,0);
  float left=origin-slotWidth/2,right=origin+slotWidth/2;
  // Supported floor under a low roof, with an opening to one side and a safe
  // landing beyond it. Intermediate stops remain inside the threat envelope.
  CR666Tactics.Supports=p=>p.x>=left&&p.x<=right?3:0;
  CR666Tactics.Margins=p=>p.x>=left&&p.x<=right?32:0;
  BossController.CollisionFree=(a,z,s)=>z.x>=left&&z.x<=right &&
   !(z.y>104 && side*(z.x-origin)<20) &&
   !(Math.Max(side*(a.x-origin),side*(z.x-origin))>48 &&
     Math.Min(side*(a.x-origin),side*(z.x-origin))<52 && Math.Min(a.y,z.y)<110);
  CombatThreats.Immediate=true;
  CombatThreats.RiskAt=p=>side*(p.x-origin)>=50?0:2;
  bool l=false,r=false,j=false,f=true;var plan=(CR666Plan)null;
  for(int tick=0;tick<64;tick++){
   Input(ai,ref l,ref r,ref j,ref f);plan=BossController.Memory.CR666;
   if(plan.LaunchMove!=null)break;Time.time+=0.16f;
  }
  Check(plan.LaunchMove!=null&&plan.LaunchTarget.row==boss.row&&(side>0?r:l),"ordinary jump route is found through repeated search side="+side+" origin="+origin+" width="+slotWidth+" action="+ai.actionQueue[0].type+" cursor="+plan.SearchCursor+" rejection="+plan.LastEscapeRejection);
  var move=plan.LaunchMove;float start=boss.X;bool stable=true;
  for(int tick=0;tick<150&&!j;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(ai.actionQueue[0].type==EnemyActionType.Move&&ai.IsAtActionGridpoint(ai.actionQueue[0]))ai.actionQueue.RemoveAt(0);
   Input(ai,ref l,ref r,ref j,ref f);
   if(!j&&ai.actionQueue[0]!=move&&ai.actionQueue[0].type!=EnemyActionType.Wait)stable=false;
  }
  Check(j&&stable&&side*(boss.X-start)>8&&CombatThreats.RiskAt(new Vector3(boss.X,100,0))==2,"native stop hands off a still-threatened approach to the checked jump");
  boss.grounded=false;boss.yI=boss.jumpForce;
  for(int tick=0;tick<120;tick++){
   if(l)boss.AddSpeedLeft();if(r)boss.AddSpeedRight();boss.X+=boss.xI*boss.t;
   if(j&&tick<12)boss.yI=boss.jumpForce;else boss.yI-=1100*boss.t;
   boss.Y+=boss.yI*boss.t;boss.row=Map.GetRow(boss.Y);boss.collumn=Map.GetCollumn(boss.X);Time.time+=boss.t;
   if(boss.yI<0&&boss.Y<=100)break;
   Input(ai,ref l,ref r,ref j,ref f);
  }
  Check(boss.yI<0&&boss.Y<=100&&side*(boss.X-start)>50&&CombatThreats.RiskAt(new Vector3(boss.X,100,0))<2,
   "actual simulated inputs reach lower risk after walk and ordinary jump side="+side+" x="+boss.X);
 }
 private static void ReplanFailures(){
  var boss=Reset();var ai=AI(boss,EnemyActionType.Fire);bool l=false,r=false,j=false,f=true;
  BossController.Memory.Aim=new Vector3(450,100,0);CombatThreats.Immediate=true;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<20?2:p.x>500?0:0.5f;
  BossController.CollisionFree=(a,z,s)=>z.y<=104;
  Input(ai,ref l,ref r,ref j,ref f);var plan=BossController.Memory.CR666;
  Check(ai.actionQueue[0].type==EnemyActionType.Move&&r,"initial supported escape emits right input");
  int failed=ai.actionQueue[0].gridPoint.collumn;
  for(int tick=0;tick<5;tick++){Time.time+=0.1f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.BlockedColumn==failed&&plan.BlockedDirection==1,"stationary move records a failed direction");
  for(int tick=0;tick<8&&!(ai.actionQueue[0].type==EnemyActionType.Move&&l);tick++){Time.time+=0.06f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(ai.actionQueue[0].type==EnemyActionType.Move&&l&&!r,"sustained threat chooses the other direction after blocked movement");
  boss=Reset();ai=AI(boss,EnemyActionType.Fire);CombatThreats.Immediate=true;CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<20?2:0;
  BossController.CollisionFree=(a,z,s)=>z.y<=104;l=r=j=false;f=true;Input(ai,ref l,ref r,ref j,ref f);plan=BossController.Memory.CR666;
  var old=ai.actionQueue[0];Input(ai,ref l,ref r,ref j,ref f);ai.actionQueue.RemoveAt(0);Time.time+=0.06f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.BlockedColumn==old.gridPoint.collumn&&ai.actionQueue[0]!=old,"native premature removal is recorded and replanned");
  boss=Reset();ai=AI(boss,EnemyActionType.Fire);CombatThreats.Immediate=true;CombatThreats.RiskAt=p=>2;
  BossController.CollisionFree=(a,z,s)=>z.y<=104&&Math.Abs(z.x-500)<4;l=r=j=false;f=true;
  for(int tick=0;tick<12;tick++){Input(ai,ref l,ref r,ref j,ref f);Time.time+=0.16f;}
  plan=BossController.Memory.CR666;Check(plan.SearchCursor>1&&plan.LastEscapeRejection!=null&&!l&&!r&&!j,"no exit retains a rejection reason and continues bounded search");
  CombatThreats.RiskAt=p=>p.x>520?0:2;BossController.CollisionFree=(a,z,s)=>z.y<=104;
  for(int tick=0;tick<12&&ai.actionQueue[0].type!=EnemyActionType.Move;tick++){Input(ai,ref l,ref r,ref j,ref f);Time.time+=0.16f;}
  Check(ai.actionQueue[0].type==EnemyActionType.Move&&r,"changed terrain and threat resume escape without a new hit event");
  boss=Reset();ai=AI(boss,EnemyActionType.Fire);CombatThreats.Immediate=true;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<32?2:0;
  BossController.CollisionFree=(a,z,s)=>Math.Abs(z.x-a.x)<=32;l=r=j=false;f=true;
  Input(ai,ref l,ref r,ref j,ref f);plan=BossController.Memory.CR666;
  Check(j&&plan.TrackedJump!=null,"checked jump starts under sustained attack");
  int jumpDirection=plan.TrackedJump.gridPoint.collumn<boss.collumn?-1:1;
  Time.time=0.4f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.TrackedJump==null&&plan.FailedJumpDirection==jumpDirection&&plan.FailedJumpUntil>Time.time,
   "jump that never leaves ground is marked failed");
  for(int tick=0;tick<10&&plan.TrackedJump==null;tick++){Time.time+=0.06f;Input(ai,ref l,ref r,ref j,ref f);}
  Check(plan.TrackedJump!=null&&(plan.TrackedJump.gridPoint.collumn<boss.collumn?-1:1)==-jumpDirection,
   "after a failed takeoff the next checked jump uses the other direction");
  boss.grounded=false;Input(ai,ref l,ref r,ref j,ref f);boss.grounded=true;boss.X=510;boss.collumn=Map.GetCollumn(boss.X);
  Time.time+=0.06f;Input(ai,ref l,ref r,ref j,ref f);
  Check(plan.FailedJumpDirection==-jumpDirection&&plan.FailedJumpX==510,"unexpected landing is marked and reconsidered");
  boss=Reset();ai=AI(boss,EnemyActionType.Fire);CombatThreats.Immediate=true;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<20?2:p.x>500?0:0.5f;
  bool rightOpen=true;BossController.CollisionFree=(a,z,s)=>z.y<=104&&(rightOpen||z.x<=500);
  l=r=j=false;f=true;Input(ai,ref l,ref r,ref j,ref f);Check(r,"route change fixture starts toward the safer side");
  rightOpen=false;Time.time=0.06f;Input(ai,ref l,ref r,ref j,ref f);
  Check(!r&&ai.actionQueue[0].type==EnemyActionType.Move&&l,"new obstacle cancels an active move and selects the checked other route");
  boss=Reset();ai=AI(boss,EnemyActionType.Fire);CombatThreats.Immediate=true;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<20?2:p.x>500?0:0.5f;
  BossController.CollisionFree=(a,z,s)=>z.y<=104;l=r=j=false;f=true;Input(ai,ref l,ref r,ref j,ref f);
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<20?2:p.x<500?0:3f;
  Time.time=0.06f;Input(ai,ref l,ref r,ref j,ref f);
  Check(l&&!r&&ai.actionQueue[0].type==EnemyActionType.Move,"changed attack envelope replaces an unsafe move");
 }
 private static void CheckProviders(){
  var boss=Reset();var hero=new JotabroMod.Jotabro{X=460,Y=100,fire=true};
  HeroController.players[0].character=hero;var threats=new CombatThreats();var shape=new Bounds(new Vector3(500,112,0),new Vector3(16,26,2));
  threats.Gather(boss,shape,null);
  Check(threats.areas.Count==1&&threats.areas[0].center.x==470&&threats.areas[0].size.x==24,"Jotabro anticipates one native punch");
  hero.lastPunch=new Bounds(new Vector3(465,107,0),new Vector3(12,12,0));hero.punchThreatUntil=0.18f;
  threats.Gather(boss,shape,null);Check(threats.areas.Count==1&&threats.areas[0].size.x==12,"wall contact replaces anticipated punch");
  Time.time=0.2f;hero.fireDelay=0.4f;threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"expired punch and cooldown outside horizon");
  var stand=hero.stand=new JotabroMod.StarPlatinum{owner=hero,SuppressNativeAttack=true};
  stand.visual.Offset=new Vector2(28,0);threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"summoning does not emit a fist");
  stand.state.Animate(0.01f,true);threats.Gather(boss,shape,null);
  Check(threats.areas.Count==1&&threats.Traces.Count==1&&threats.Traces[0].Start==shape.center&&threats.InMelee(shape,Vector3.zero),"detached fist uses the real stand position");
  stand.visual.Offset=new Vector2(50,0);threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"overextended fist is excluded");
  stand.visual.Offset=new Vector2(28,0);hero.frozen=true;threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"frozen character cannot punch");
  var other=new OtherProvider{X=1200};HeroController.players[0].character=other;threats.Gather(boss,shape,null);
  Check(threats.areas.Count==1&&threats.Traces.Count==0&&!threats.InMelee(shape,Vector3.zero),"remote skill is not classified as melee or filtered by caster distance");
  BossController.Lane=false;threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"occluded skill is not visible through terrain");BossController.Lane=true;
  other.playerNum=boss.playerNum;threats.Gather(boss,shape,null);Check(threats.areas.Count==0,"allied provider areas are filtered");
  other.playerNum=0;other.fail=true;threats.Gather(boss,shape,null);threats.Gather(boss,shape,null);
  Check(!AttackProviders.Bound(0)&&other.calls==4&&threats.areas.Count==0,"faulty provider is isolated without partial areas or repeated calls");
  HeroController.players[0].character=new OtherProvider();threats.Gather(boss,shape,null);
  Check(AttackProviders.Bound(0)&&threats.areas.Count==1,"same type replacement binds the new instance");
  AttackProviders.Reset();Check(!AttackProviders.Bound(0),"reset removes provider references");
 }
 public static int Run(){
  CheckProviders();
  NarrowPit(1);NarrowPit(-1);
  ProactiveOverhangPit(1);ProactiveOverhangPit(-1);
  OverhangPit(1);OverhangPit(-1);
  ContinuousEscape(1,500,160);ContinuousEscape(-1,500,160);
  ContinuousEscape(1,617.25f,192);ContinuousEscape(-1,617.25f,192);
  ReplanFailures();
  var attacker=new BroBase{fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  Check(CombatThreats.MeleeAttack(attacker,true),"held custom throwing-knife attack stays a threat between contact frames");
  attacker.fire=false;Check(!CombatThreats.MeleeAttack(attacker,true),"idle throwing-knife user does not create a held-fire threat");
  attacker.doingMelee=true;Check(CombatThreats.MeleeAttack(attacker,true),"active melee animation remains a threat");
  attacker.doingMelee=false;attacker.dashingMelee=true;Check(CombatThreats.MeleeAttack(attacker,true),"active melee dash remains a threat");
  var michaelBoss=Reset();var michael=new MichaelBroMod.MichaelBro{X=488.4f,Y=100,playerNum=0,fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  HeroController.players[0]=new Player{character=michael};
  PlayerSkillThreats.GatherAreas(michaelBoss);
  Check(AttackProviders.Bound(0)&&SkillThreats.MeleeAreas.Count==1&&!CombatThreats.MeleeAttack(michael,false),"custom slash replaces generic held-knife prediction");
  michael.fire=false;michael.swing.Begin(true);michael.swing.Advance(0.22f);PlayerSkillThreats.GatherAreas(michaelBoss);
  Check(SkillThreats.MeleeAreas.Count==1,"released combo still has a pending contact");
  michael.swing.Cancel();PlayerSkillThreats.GatherAreas(michaelBoss);
  Check(SkillThreats.MeleeAreas.Count==0&&AttackProviders.Traces.Count==0,"cancelled swing leaves no stale attack");
  michael.fire=true;michael.usingSpecial=true;PlayerSkillThreats.GatherAreas(michaelBoss);
  Check(SkillThreats.MeleeAreas.Count==0,"disabled slash cannot trigger held-knife fallback");
  michael.usingSpecial=false;HeroController.players[0].character=new BroBase{fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
  PlayerSkillThreats.GatherAreas(michaelBoss);
  Check(!AttackProviders.Bound(0)&&SkillThreats.MeleeAreas.Count==1,"switching to a legacy hero restores generic detection");
  HeroController.players[0].character=michael;
  var michaelAI=AI(michaelBoss,EnemyActionType.FacePoint);michaelAI.AddAction(EnemyActionType.Fire,2.3f);michaelAI.AddAction(EnemyActionType.Wait,0.2f);
  BossController.Memory.Aim=new Vector3(michael.X,michael.Y,0);
  BossController.CollisionFree=(a,z,s)=>Math.Abs(z.y-a.y)>0.01f||a.y>100;
  bool michaelLeft=false,michaelRight=false,michaelJump=false,michaelFire=false;
  Input(michaelAI,ref michaelLeft,ref michaelRight,ref michaelJump,ref michaelFire);
  Bounds michaelShape=new Bounds(new Vector3(500,113,0),new Vector3(16,26,2));CR666Plan michaelPlan=BossController.Memory.CR666;
  Check(michaelPlan.Threats.areas.Count==1&&michaelPlan.Threats.Traces.Count==1,"held slash creates one swept area and one melee trace through Gather");
  Check(michaelPlan.Threats.Urgent(michaelBoss,michaelShape)&&michaelPlan.Threats.InMelee(michaelShape,Vector3.zero),"gathered slash is urgent without synthetic flags");
  float michaelCurrent=michaelPlan.Threats.Risk(michaelShape,Vector3.zero);
  float michaelLanding=michaelPlan.Threats.Risk(michaelShape,michaelPlan.Landing-new Vector3(michaelBoss.X,michaelBoss.Y,0));
  Check(michaelAI.actionQueue.Count==1&&michaelAI.actionQueue[0].type==EnemyActionType.Jump&&michaelJump&&(michaelLeft!=michaelRight)&&michaelFire&&michaelLanding<michaelCurrent&&
   !michaelPlan.Threats.InMelee(michaelShape,michaelPlan.Landing-new Vector3(500,100,0))&&michaelRight==(michaelPlan.Landing.x>500),
   "MichaelBro threat flows through gathered risk into a checked jump and native-direction input");
  michaelBoss.grounded=false;
  for(int tick=0;tick<26;tick++){
   michaelBoss.X+=(michaelRight?1:michaelLeft?-1:0)*michaelBoss.speed*0.025f;
   michaelBoss.collumn=Map.GetCollumn(michaelBoss.X);Time.time+=0.025f;
   if(tick==7)michaelAI.actionQueue.Clear();
   Input(michaelAI,ref michaelLeft,ref michaelRight,ref michaelJump,ref michaelFire);
  }
  var jumpShift=new Vector3(michaelBoss.X-500,0,0);
  Check(Math.Abs(michaelBoss.X-michaelPlan.Landing.x)<=4&&!michaelPlan.Threats.InMelee(michaelShape,jumpShift)&&michaelPlan.Threats.Risk(michaelShape,jumpShift)<michaelCurrent,
   "horizontal inputs continue after the native jump expires and finish outside the slash envelope");
  Console.WriteLine("Simulated melee: start risk={0:F3}, predicted landing risk={1:F3}, input travel={2:F1}, final risk={3:F3}",michaelCurrent,michaelLanding,jumpShift.x,michaelPlan.Threats.Risk(michaelShape,jumpShift));
  michaelBoss=Reset();HeroController.players[0]=new Player{character=michael};var blockedAI=AI(michaelBoss,EnemyActionType.Fire);
  CR666Tactics.Supports=p=>0;bool blockedLeft=false,blockedRight=false,blockedJump=false,blockedFire=false;
  Input(blockedAI,ref blockedLeft,ref blockedRight,ref blockedJump,ref blockedFire);
  Check(blockedAI.actionQueue[0].type==EnemyActionType.Fire&&BossController.Memory.CR666.LastEscapeRejection!=null&&
   UnityEngine.Debug.Messages.Exists(x=>x.Contains("GR666 evasion rejected")),
   "no safe route keeps terrain gates intact and records the rejection reason");
  CR666Tactics.Supports=p=>3;BossController.CollisionFree=(a,z,s)=>z.y<=104&&Math.Abs(z.x-500)<=25;
  Time.time=1.1f;Input(blockedAI,ref blockedLeft,ref blockedRight,ref blockedJump,ref blockedFire);
  Check(!blockedJump&&blockedAI.actionQueue[0].type==EnemyActionType.Fire&&BossController.Memory.CR666.LastEscapeRejection.Contains("inside melee"),
   "low roof and native stops still in reach cannot produce a false escape");
  Time.time=1.16f;Input(blockedAI,ref blockedLeft,ref blockedRight,ref blockedJump,ref blockedFire);
  Check(UnityEngine.Debug.Messages.Count==2,"jump cooldown does not invent a failed trajectory or spam rejections");
  BossController.CollisionFree=(a,z,s)=>Math.Abs(z.y-a.y)>0.01f||a.y>100||Math.Abs(z.x-500)<=25;
  Time.time=1.3f;Input(blockedAI,ref blockedLeft,ref blockedRight,ref blockedJump,ref blockedFire);
  Check(blockedJump&&blockedAI.actionQueue[0].type==EnemyActionType.Jump&&BossController.Memory.CR666.LastEscapeRejection==null,
   "reopened jump exit replaces sustained Fire at next checked opportunity");
  foreach(int facing in new[]{-1,1}){
   var walker=Reset();var walkAI=AI(walker,EnemyActionType.Wait);
   var hero=new MichaelBroMod.MichaelBro{X=500-11.6f*facing,playerNum=0,fire=true,meleeType=BroBase.MeleeType.ThrowingKnife};
   hero.transform.localScale=new Vector3(facing,1,1);HeroController.players[0].character=hero;
   BossController.CollisionFree=(a,z,s)=>z.y<=104&&(z.x-500)*facing>=0;
   bool wl=false,wr=false,wj=false,wf=false;Input(walkAI,ref wl,ref wr,ref wj,ref wf);
   Check(walkAI.actionQueue[0].type==EnemyActionType.Move&&!wj&&wl!=wr&&wr==(facing>0),"checked movement under a low roof escapes to the open side");
   var walkPlan=BossController.Memory.CR666;float before=walkPlan.Threats.Risk(michaelShape,Vector3.zero);
   var move=walkAI.actionQueue[0];float expected=CR666Tactics.MoveStopX(walker,walker.X,walkAI.NativeTargetX(move.gridPoint.collumn));
   for(int tick=0;tick<110&&!walkAI.IsAtActionGridpoint(move);tick++){
    walker.X+=wr?1:wl?-1:0;walker.collumn=Map.GetCollumn(walker.X);Time.time+=0.01f;
    if(!walkAI.IsAtActionGridpoint(move))Input(walkAI,ref wl,ref wr,ref wj,ref wf);
   }
   var endShift=new Vector3(walker.X-500,0,0);
   Check(walkAI.IsAtActionGridpoint(move)&&walker.X==expected&&!walkPlan.Threats.InMelee(michaelShape,endShift)&&walkPlan.Threats.Risk(michaelShape,endShift)<before,
    "direction inputs reach native arrival outside melee with lower risk: start column="+move.gridPoint.collumn+", current="+walkAI.actionQueue[0].type+"/"+walkAI.actionQueue[0].gridPoint.collumn+", X="+walker.X+", expected="+expected+", risk="+before+"->"+walkPlan.Threats.Risk(michaelShape,endShift));
   hero.fire=false;walkPlan.Threats.Gather(walker,michaelShape,null);
   Check(!walkPlan.Threats.Urgent(walker,michaelShape)&&walkPlan.Threats.Risk(michaelShape,Vector3.zero)==0,"released slash is cleared by the next gather");
  }
  var b=Reset();Check(CR666Tactics.Walk(b,new Vector3(532,100,0)),"flat route");Check(CR666Tactics.CanMoveToward(b,532),"flat step");
  CR666Tactics.Supports=p=>p.x<524?2:3;CR666Tactics.Margins=p=>0;
  Check(CR666Tactics.Walk(b,new Vector3(532,100,0)),"partial support improves at destination");Check(CR666Tactics.CanMoveToward(b,532),"partial support plateau admits first step");
  b=Reset();CR666Tactics.Supports=p=>p.x<508?3:2;Check(!CR666Tactics.Walk(b,new Vector3(532,100,0)),"support loss rejected");Check(!CR666Tactics.CanMoveToward(b,532),"unsafe first step rejected");
  CR666Tactics.Supports=p=>0;Check(!CR666Tactics.Walk(b,new Vector3(532,100,0)),"no support rejected");b=Reset();BossController.Clear=false;Check(!CR666Tactics.Walk(b,new Vector3(532,100,0)),"wall rejected");
  b=Reset();CR666Tactics.Margins=p=>p.x<=500?32:16;Check(!CR666Tactics.CanMoveToward(b,532),"reduced margin rejected");
  b=Reset();b.health=20;CR666Tactics.Rooms=p=>p.x>=500?96:32;var ai=AI(b,EnemyActionType.Fire);bool left=false,right=false,jump=false,fire=true;
  Check(CR666Tactics.CanMoveToward(b,484),"low health supported step does not veto reduced corpse room");Input(ai,ref left,ref right,ref jump,ref fire);Check(left&&!right&&fire,"low health retreats from close player while firing");
  b=Reset();b.health=20;ai=AI(b,EnemyActionType.Fire);ai.AddAction(EnemyActionType.Wait,0.2f);CR666Tactics.Margins=p=>p.x<=500?16:48;CR666Tactics.Rooms=p=>p.x<=500?96:32;
  Check(CR666Tactics.Retreat(ai)&&ai.actionQueue[0].type==EnemyActionType.Move,"retreat scores corpse room instead of rejecting every supported route");Check(ai.actionQueue.Count==2,"successful retreat replaces prior fire queue");
  b=Reset();ai=AI(b,EnemyActionType.Fire);ai.AddAction(EnemyActionType.Wait,0.2f);CR666Tactics.Margins=p=>0;CR666Tactics.Supports=p=>0;
  Check(!CR666Tactics.Retreat(ai)&&ai.actionQueue.Count==2&&ai.actionQueue[0].type==EnemyActionType.Fire,"failed retreat preserves firing and recovery queue");
  b=Reset();ai=AI(b,EnemyActionType.Move);ai.actionQueue[0].gridPoint=new GridPoint(29,6);left=false;right=jump=fire=true;
  Check(!CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire)&&left&&!right&&!jump&&!fire,"backward move bypasses native facing probes and ledge jump");
  ai.crouchTime=0.1f;Check(CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire),"native crouch recovery retained");ai.crouchTime=0;
  ai.mentalState=MentalState.Idle;left=right=jump=fire=true;Check(!CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire)&&!left&&!right&&!jump&&!fire,"Idle clears previous combat input");
  ai.mentalState=MentalState.Alerted;ai.actionQueue.Clear();left=right=jump=fire=true;Check(!CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire)&&!left&&!right&&!jump&&!fire,"empty queue clears previous combat input");
  ai=AI(b,EnemyActionType.Fire);Targets.Alive=false;left=right=jump=fire=true;Input(ai,ref left,ref right,ref jump,ref fire);Check(!left&&!right&&!jump&&!fire,"dead target stops input even while observation is cached visible");
  b=Reset();b.grounded=false;ai=AI(b,EnemyActionType.Jump);BossController.Memory.CR666=new CR666Plan{HasLanding=true,Landing=new Vector3(550,100,0)};Targets.Alive=false;left=right=jump=fire=true;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(!left&&!right&&!jump&&!fire&&!BossController.Memory.CR666.HasLanding,"dead target cancels airborne landing and jump direction input");
  Targets.Alive=true;ai.mentalState=MentalState.Idle;BossController.Memory.CR666.HasLanding=true;left=right=jump=fire=true;Input(ai,ref left,ref right,ref jump,ref fire);Check(!left&&!right&&!jump&&!fire,"Idle airborne landing cannot restore old movement");
  ai.mentalState=MentalState.Alerted;ai.actionQueue.Clear();BossController.Memory.CR666.HasLanding=true;Input(ai,ref left,ref right,ref jump,ref fire);Check(right&&!left,"valid airborne landing survives an expired jump queue");
  b=Reset();ai=AI(b,EnemyActionType.Wait);fire=false;left=right=jump=false;Input(ai,ref left,ref right,ref jump,ref fire);Check(fire,"visible combat wait opens the same attack window as movement");
  fire=true;Input(ai,ref left,ref right,ref jump,ref fire);Check(fire,"combat wait preserves launcher fire");
  BossController.Lane=false;Input(ai,ref left,ref right,ref jump,ref fire);Check(!fire,"occluded muzzle stops maintained fire");
  BossController.Owner=false;BossController.Lane=true;left=true;right=false;fire=true;var received=new CR666Input{Left=true,Right=false,Fire=true};
  Check(CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire)&&left&&fire,"mirror inputs are not cleared by owner initialization");left=right=fire=false;CR666Tactics.MobileInput(ai,ref left,ref right,ref fire,false,false,false,received);Check(left&&!right&&fire,"mirror consumes synchronized movement and fire");
  b=Reset();Check(CR666Tactics.RocketWarmup(b)==0.2f,"GR666 first-shot wait defaults to 0.2 seconds");
  Plugin.Settings.CR666RocketWarmup=0;Check(CR666Tactics.RocketWarmup(b)==0,"zero first-shot wait skips the delay");
  Plugin.Settings.CR666RocketWarmup=2;Check(CR666Tactics.RocketWarmup(b)==2,"selected first-shot wait reaches the launcher");
  Plugin.Enabled=false;Check(CR666Tactics.RocketWarmup(b)==0.5f,"disabled plugin restores native first-shot wait");
  Plugin.Enabled=true;Plugin.Settings.AttackEnabled=false;Check(CR666Tactics.RocketWarmup(b)==0.5f,"disabled attack enhancement restores native first-shot wait");
  Plugin.Settings.AttackEnabled=true;Plugin.Settings.CR666RocketWarmup=0.2f;
  b=Reset();ai=AI(b,EnemyActionType.Move);var launcher=new NativeLauncher{fire=true};left=right=jump=fire=false;
  for(int tick=0;tick<90;tick++)launcher.RunFiring();
  Check(launcher.sound.Beeps>0&&launcher.Shots==0,"native warmup beeps precede any UseFire attempt");
  for(int tick=0;tick<1200;tick++){ai.actionQueue[0].type=tick%80<50?EnemyActionType.Move:EnemyActionType.Wait;Input(ai,ref left,ref right,ref jump,ref fire);launcher.fire=fire;launcher.RunFiring();}
  Check(launcher.Shots>0,"repeated short moves and waits produce rockets through native launcher warmup");
  b=Reset();ai=AI(b,EnemyActionType.Move);float nativeShort=ai.NativeTargetX(b.collumn+1);float shortened=CR666Tactics.MoveStopX(b,b.X,nativeShort);
  Check(shortened-b.X<16&&Math.Abs(b.X-shortened)<b.HalfWidth,"native arrival tolerance models the short real endpoint");
  ai.actionQueue[0].gridPoint=new GridPoint(b.collumn+1,b.row);b.X=shortened;
  Check(ai.IsAtActionGridpoint(ai.actionQueue[0]),"predicted shortened endpoint satisfies native Move completion");
  b=Reset();ai=AI(b,EnemyActionType.Fire);BossController.CollisionFree=(a,z,s)=>Math.Abs(z.x-a.x)<=32;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<32?1.875f:0f;CombatThreats.Immediate=true;
  nativeShort=ai.NativeTargetX(b.collumn+1);shortened=CR666Tactics.MoveStopX(b,b.X,nativeShort);
  Check(Math.Abs(shortened-b.X)<b.HalfWidth&&CombatThreats.RiskAt(new Vector3(shortened,b.Y,0))==1.875f,
   "one-column lateral action has zero real displacement and preserves melee risk");
  left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(ai.actionQueue[0].type==EnemyActionType.Jump,"checked jump competes with inadequate lateral candidates");
  Vector3 escape=BossController.Memory.CR666.Landing;float currentRisk=CombatThreats.RiskAt(new Vector3(b.X,b.Y,0));
  Check(Math.Abs(escape.x-b.X)>=16&&CombatThreats.RiskAt(escape)<currentRisk,
   "queued escape lands outside the attack zone with lower risk");
  Check(fire,"checked jump keeps the attack held through native launcher warmup");
  b=Reset();ai=AI(b,EnemyActionType.Fire);BossController.CollisionFree=(a,z,s)=>Math.Abs(z.x-a.x)<=32;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<5?1.875f:Math.Abs(p.x-500)<32?1.7f:0f;CombatThreats.Immediate=true;
  left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(ai.actionQueue[0].type==EnemyActionType.Jump&&CombatThreats.RiskAt(BossController.Memory.CR666.Landing)==0,
   "urgent melee compares a safer jump against a risk-reducing move that stays in range");
  b=Reset();ai=AI(b,EnemyActionType.Fire);CombatThreats.Immediate=true;
  var stops=new HashSet<float>();
  for(int column=b.collumn-6;column<=b.collumn+6;column++){
   ai.actionQueue[0].gridPoint=new GridPoint(column,b.row);
   for(int step=0;step<110&&!ai.IsAtActionGridpoint(ai.actionQueue[0]);step++)b.X+=Math.Sign(ai.NativeTargetX(column)-b.X);
   stops.Add(b.X);b.X=500;
  }
  CombatThreats.RiskAt=p=>p.x==500?1f:stops.Contains(p.x)?0.4f:0f;
  left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(ai.actionQueue[0].type==EnemyActionType.Jump&&CombatThreats.RiskAt(BossController.Memory.CR666.Landing)==0,
   "urgent melee still compares a safe jump when a lateral stop predicts risk at or below 0.5");
  b=Reset();ai=AI(b,EnemyActionType.Fire);BossController.CollisionFree=(a,z,s)=>Math.Abs(z.x-a.x)<=32;
  CombatThreats.RiskAt=p=>Math.Abs(p.x-500)<5?1.875f:Math.Abs(p.x-500)<32?1.7f:0f;
  attacker.doingMelee=false;attacker.dashingMelee=false;attacker.fire=true;attacker.meleeType=BroBase.MeleeType.ThrowingKnife;
  bool heldKnife=CombatThreats.MeleeAttack(attacker,true);CombatThreats.Immediate=heldKnife;left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(heldKnife&&ai.actionQueue[0].type==EnemyActionType.Jump&&CombatThreats.RiskAt(BossController.Memory.CR666.Landing)==0,
   "held custom knife threat enters the integrated urgent escape planner (detected="+heldKnife+", action="+ai.actionQueue[0].type+", landingRisk="+CombatThreats.RiskAt(BossController.Memory.CR666.Landing)+")");
  Time.time=2f;b.health=120;ai.actionQueue.Clear();ai.AddAction(EnemyActionType.Fire,new GridPoint(33,b.row),0.75f);
  left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
  Check(ai.actionQueue[0].type==EnemyActionType.Jump&&Math.Abs(BossController.Memory.CR666.Landing.x-b.X)>=16&&
   CombatThreats.RiskAt(BossController.Memory.CR666.Landing)<currentRisk,
   "revived boss escapes the same sustained-melee trap again");
  Check(CR666Terrain.PreservesHeight(100,100),"same height");Check(CR666Terrain.PreservesHeight(100,98),"two pixel tolerance");Check(!CR666Terrain.PreservesHeight(100,97),"three pixel loss rejected");Check(!CR666Terrain.PreservesHeight(100,84),"one tile descent rejected");Check(CR666Terrain.PreservesHeight(100,116),"higher support allowed");
  b=Reset();b.projectile=new DrunkRocket{projectileSize=3};BossController.Memory=new BossObservation{Player=0,Visible=true,Position=new Vector3(600,100,0),Aim=new Vector3(600,100,0)};
  ai=AI(b,EnemyActionType.Fire);HeroController.players[0].character=new TestVanDammeAnim{X=600,Y=100,width=8,height=12,playerNum=0};Map.units.Add(HeroController.players[0].character);
  bool fireContext=CR666Tactics.BeginFireAttempt(b);Check(fireContext,"native UseFire begins a tracked attempt for owned CR666");
  bool allowed=CR666Terrain.Weapon(b,517,118,160,0);CR666Tactics.RecordFireAttempt(b,allowed);
  Check(allowed&&CR666Tactics.FireSoundAllowed(b),"same native launch parameters permit both rocket generation and sound");
  CR666Tactics.EndFireAttempt(b);fireContext=CR666Tactics.BeginFireAttempt(b);
  allowed=CR666Terrain.Weapon(b,517,143,160,29);CR666Tactics.RecordFireAttempt(b,allowed);
  Check(fireContext&&!allowed&&!CR666Tactics.FireSoundAllowed(b),"uncoverable native trajectory suppresses projectile and its sound");
  CR666Tactics.EndFireAttempt(b);
  var probe=new FireProbe{playerNum=-1,projectile=new DrunkRocket{projectileSize=3}};AI(probe,EnemyActionType.Fire);
  UnityEngine.Random.Draws=0;UnityEngine.Random.Value=17;probe.Attempt();
  Check(probe.Spawned==1&&probe.Sounds==1&&UnityEngine.Random.Draws==1&&probe.SpawnX==517&&probe.SpawnY==118&&probe.SpawnVX==160&&probe.SpawnVY==2,
   "UseFire reuses its single native draw at the spawn boundary and plays one launch sound");
  Map.units[0].Y=60;UnityEngine.Random.Value=44;probe.Attempt();
  Check(probe.Spawned==1&&probe.Sounds==1&&UnityEngine.Random.Draws==2&&CR666Tactics.FireSoundAllowed(probe),
   "an overflight suppresses both spawn and launch sound, then releases the sound gate");
  Map.units[0].Y=100;Map.units[0].height=8;probe.projectile=new Rocket{projectileSize=4};
  Check(!CR666Terrain.Weapon(probe,517,118,160,0)&&CR666Terrain.Weapon(probe,517,117.9f,160,0),
   "vertical projectile hit range uses native half-size and strict boundary");
  BossController.Memory.Aim=new Vector3(600,135,0);BossController.Memory.Velocity=new Vector3(0,100,0);
  Check(CR666Terrain.Weapon(probe,517,143,160,0)&&!CR666Terrain.Weapon(probe,517,178,160,0),
   "live target motion is projected once with bounded lead, independent of the display aim offset");
  b=Reset();CR666Terrain.Remaining=84;Check(!CR666Terrain.BlastSupport(b,new Vector3(500,100,0),new Vector3(500,116,0),28),"landing blast cannot expose lower layer");CR666Terrain.Remaining=100;Check(CR666Terrain.BlastSupport(b,new Vector3(500,100,0),new Vector3(500,116,0),28),"surviving support allowed");
  b=Reset();Check(Fire(b),"clear lane");Map.units.Add(new Unit{X=526,Y=100,playerNum=0});Check(Fire(b),"point blank unit impact does not trigger a self-blast veto");Map.units.Clear();Map.units.Add(new Unit{X=610,Y=100,playerNum=0});Check(Fire(b),"distant unit hit allowed");Map.units.Clear();Map.units.Add(new Unit{X=526,Y=100,playerNum=0,health=0});Check(Fire(b),"corpse impact does not trigger a self-blast veto");
  b=Reset();Map.units.Add(new Unit{X=526,Y=100,height=12,playerNum=0});Check(CR666Terrain.Weapon(b,517,118,160,0),"native upper unit hit retains support checks without a self-blast veto");Check(CR666Terrain.Weapon(b,517,98,160,0),"native lower unit hit retains support checks without a self-blast veto");
  Map.units.Clear();Map.units.Add(new Unit{X=517,Y=100,playerNum=0});Check(Fire(b),"unit impact does not trigger a self-blast veto");
  Map.units.Clear();Map.units.Add(new Unit{X=526,Y=100,playerNum=-1,catchFriendly=true});Check(Fire(b),"friendly bullet catcher impact does not trigger a self-blast veto");Map.units.Clear();Map.units.Add(new Unit{X=526,Y=100,playerNum=0,invulnerable=true});Check(Fire(b),"invulnerable unit cannot cause native impact");
  b=Reset();Physics.Hits=new[]{new RaycastHit{collider=new Collider(),distance=8}};Check(Fire(b),"near wall impact allowed with intact support");Physics.Hits=new[]{new RaycastHit{collider=new Collider(),distance=80}};Check(Fire(b),"distant wall allowed");
  b=Reset();Physics.Overlaps=new[]{new Collider()};Check(!Fire(b),"muzzle overlap rejected");Physics.Overlaps=new[]{new Collider{transform=b.transform}};Check(Fire(b),"own collider excluded");
  b=Reset();Physics.Hits=new[]{new RaycastHit{collider=new Collider(),distance=53}};Check(Fire(b),"stationary outside blast");b.xI=200;Check(Fire(b),"predicted body blast no longer rejects firing");
  b=Reset();b.xI=160;Physics.Hits=new[]{new RaycastHit{collider=new Collider(),distance=80}};Check(Fire(b),"moving body blast no longer rejects firing at rocket impact time");
  b=Reset();Map.units.Add(new Unit{X=532,Y=145,height=20,playerNum=0,grounded=false,yI=-260});
  Check(Fire(b),"falling player impact retains support checks without a self-blast veto");
  Map.units.Clear();Map.units.Add(new Unit{X=585,Y=100,playerNum=0,xI=-200});Check(Fire(b),"approaching player impact retains support checks without a self-blast veto");
  Map.units.Clear();Map.units.Add(new Unit{X=532,Y=145,height=20,playerNum=0,grounded=false,yI=260});Check(Fire(b),"player moving upward away from the lane remains clear");
  b=Reset();CR666Tactics.Margins=p=>p.x<=508?32:16;BossController.Memory.Aim=new Vector3(450,100,0);ai=AI(b,EnemyActionType.Fire);left=right=jump=false;fire=true;
  Check(!CR666Tactics.CanMoveToward(b,516),"full lookahead has insufficient margin");
  Input(ai,ref left,ref right,ref jump,ref fire);Check(right&&!left&&fire,"short supported step still evades while firing");
  b=Reset();ai=AI(b,EnemyActionType.Jump);ai.blockOffset=-3.1667f;Vector3 landing;
  Check(CR666Terrain.Jump(ai,new GridPoint(33,b.row),false,0.2f,out landing),"production jump simulation finds supported landing");
  Check(landing.x==ai.NativeTargetX(33)&&landing.y==b.Y,"jump landing uses native horizontal target and preserves floor height");
  BossController.CollisionFree=(a,z,s)=>z.y<=104;
  Check(!CR666Terrain.Jump(ai,new GridPoint(33,b.row),false,0.2f,out landing),"low ceiling rejects ordinary short jump before input");
  Check(!CR666Terrain.Jump(ai,new GridPoint(33,b.row+8),true,0.35f,out landing),"low ceiling rejects charged jump before input");
  foreach(float offset in new float[]{-5f,-3.1667f,0f,1.75f,4.75f}){
   b=Reset();ai=AI(b,EnemyActionType.Fire);ai.blockOffset=offset;
   Check(CR666Tactics.TargetX(ai,33)==ai.NativeTargetX(33),"planned x matches native center with offset "+offset);
   Check(Map.GetCollumn(Map.GetBlocksX(33)+offset)==(offset<0?32:33),"native left-edge roundtrip exposes offset-dependent column shift");
   CR666Tactics.Margins=p=>p.x>=520&&p.x<=536?48:p.x<520?16:0;
   BossController.CollisionFree=(a,z,s)=>z.y<=104;
   CombatThreats.RiskAt=p=>p.x>=515?0:2;CombatThreats.Immediate=true;
   left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
   Check(ai.actionQueue[0].type==EnemyActionType.Move,"integrated evasion keeps a checked Move with offset "+offset);
   float actual=ai.NativeTargetX(ai.actionQueue[0].gridPoint.collumn);
   float stop=CR666Tactics.MoveStopX(b,b.X,actual);
   Check(stop>=515&&stop<=536&&CR666Tactics.CanMoveToward(b,stop),"queued evasion endpoint remains on checked support offset="+offset+" column="+ai.actionQueue[0].gridPoint.collumn+" x="+stop);
   Check(right&&!left&&fire&&!jump,"integrated evasion emits movement and fire without native ledge jump");
   float previous=b.X;b.X=stop;Check(ai.IsAtActionGridpoint(ai.actionQueue[0]),"movement endpoint matches native queue completion");b.X=previous;
   b=Reset();b.health=20;ai=AI(b,EnemyActionType.Fire);ai.blockOffset=offset;
   CR666Tactics.Margins=p=>p.x>=520&&p.x<=536?48:p.x<520?16:0;CR666Tactics.Rooms=p=>p.x>=520?108:32;
   left=right=jump=fire=false;Input(ai,ref left,ref right,ref jump,ref fire);
   Check(ai.actionQueue[0].type==EnemyActionType.Move&&right&&fire,"low health integrated retreat survives input validation with offset "+offset);
   actual=ai.NativeTargetX(ai.actionQueue[0].gridPoint.collumn);
   stop=CR666Tactics.MoveStopX(b,b.X,actual);
   Check(stop>=520&&stop<=536,"low health retreat checks support and corpse room at the native stop");
  }
  b=Reset();ai=AI(b,EnemyActionType.Move);BossController.Memory.Player=0;BossController.Memory.Visible=true;BossController.Memory.Aim=new Vector3(600,100,0);BossController.Memory.CR666=new CR666Plan{Forced=true};left=right=jump=fire=false;
  CR666Tactics.MobileInput(ai,ref left,ref right,ref fire,false,false,false,new CR666Input());Check(fire,"forced evasive movement keeps weapon fire enabled");
  b=Reset();b.grounded=false;ai=AI(b,EnemyActionType.UseSpecial2);BossController.Memory.Player=0;BossController.Memory.Visible=true;BossController.Memory.Aim=new Vector3(600,100,0);BossController.Memory.CR666=new CR666Plan{Forced=true};left=right=jump=fire=false;
  CR666Tactics.MobileInput(ai,ref left,ref right,ref fire,false,true,false,new CR666Input());Check(fire,"forced super jump keeps weapon fire enabled");
  b.fire=true;b.usingSpecial2=true;b.transform.localScale=new Vector3(-1,1,1);
  CR666Tactics.FaceTarget(b);Check(b.transform.localScale.x>0,"super jump charge faces the live attack target");
  b.usingSpecial=true;b.transform.localScale=new Vector3(-1,1,1);CR666Tactics.FaceTarget(b);
  Check(b.transform.localScale.x<0,"grenade animation keeps native facing");b.usingSpecial=false;
  b.usingSpecial2=false;Time.time=1;Check(!CR666Tactics.HoldLauncher(b),"held fire runs native launcher");
  b.fire=false;Time.time=1.1f;Check(CR666Tactics.HoldLauncher(b),"short input gap preserves launcher deployment");
  Time.time=1.3f;Check(!CR666Tactics.HoldLauncher(b),"launcher closes after input gap expires");
  b.fire=true;Time.time=2;CR666Tactics.HoldLauncher(b);b.fire=false;BossController.Lane=false;Time.time=2.1f;
  Check(!CR666Tactics.HoldLauncher(b),"lost sight releases launcher immediately");BossController.Lane=true;
  b.fire=true;Time.time=3;CR666Tactics.HoldLauncher(b);b.fire=false;BossController.Owner=false;Time.time=3.1f;
  Check(!CR666Tactics.HoldLauncher(b),"mirror launcher remains native");BossController.Owner=true;
  b=Reset();ai=AI(b,EnemyActionType.UseSpecial2);BossController.Memory.CR666=new CR666Plan{Forced=true};Targets.Alive=false;
  Check(CR666Tactics.BeginInput(ai,ref left,ref right,ref jump,ref fire),"losing a previously selected player does not cancel forced escape");
  b=Reset();ai=AI(b,EnemyActionType.UseSpecial2);ai.jumpChargeCounter=0.2f;left=right=fire=false;
  CR666Tactics.MobileInput(ai,ref left,ref right,ref fire,false,true,false,new CR666Input());
  Check(!left&&!right&&fire,"launcher input preserves native stationary super jump charge");
  b=Reset();ai=AI(b,EnemyActionType.Fire);
  Map.units.Add(new Unit{X=520,Y=180,playerNum=0});
  Check(CR666Terrain.Weapon(b,517,118,160,0),"same-faction damage proxy does not replace actual hero in trajectory prediction");
  BossController.Memory.Visible=false;Check(!Fire(b),"invisible cached target cannot bypass trajectory checks");
  BossController.Memory.Visible=true;BossController.Memory.Npc=true;Check(!Fire(b),"NPC fallback cannot authorize player rocket fire");
  BossController.Memory.Npc=false;Targets.Alive=false;Check(!Fire(b),"dead or hidden player stops actual rocket generation");
  Targets.Alive=true;BossController.Lane=false;Check(!Fire(b),"current player behind cover stops actual rocket generation");
  BossController.Lane=true;BossController.Observations.Remove(b);Check(!Fire(b),"missing observation cannot authorize a blind rocket");
  BossController.Observations[b]=BossController.Memory;HeroController.players[0].character=null;
  Check(!Fire(b),"empty live player slot cannot authorize a blind rocket");
  b=Reset();HeroController.players[0].character.X=450;Check(!Fire(b),"player crossing behind the muzzle rejects old forward shots");
  foreach(int side in new int[]{-1,1})foreach(float width in new float[]{8,12})foreach(float offset in new float[]{-3.1667f,1.75f}){
   ForcedSuper(side,width,offset,false);ForcedSuper(side,width,offset,true);
  }
  ForcedFailures();
  ForcedApproachFailures();ForcedAirDanger();
  NarrowPit(-1,true);NarrowPit(1,true);
  b=Reset();var aqua=new AquabroMod.Aquabro{X=500,playerNum=0};var effect=new AquabroMod.AquabroSkillVisual{Area=new Bounds(new Vector3(500,100,0),new Vector3(24,20,0))};
  aqua.skillVisuals.Add(effect);HeroController.players[0].character=aqua;var aquaThreats=new CombatThreats();
  aquaThreats.Gather(b,new Bounds(new Vector3(500,113,0),new Vector3(16,26,2)),null);
  Check(AttackProviders.Bound(0)&&aquaThreats.areas.Count==1&&!aquaThreats.InMelee(new Bounds(new Vector3(500,113,0),new Vector3(16,26,2)),Vector3.zero),"Aquabro existing interface forwards effect areas as skills without inventing melee");
  Check(effect.Horizon>0,"Aquabro production interface passes threat horizon to its effect fixture");
  return checks;
 }
}
'@
Add-Type -TypeDefinition $code
$checks = [CR666OfflineRegression]::Run()
$retreat = Get-CR666RegressionMethod $tactics 'internal static bool Retreat('
if ($retreat -match 'EnemyActionType\.FacePoint') { throw 'Retreat still queues FacePoint' }
if ($retreat -notmatch 'CanMoveToward' -or $retreat -notmatch 'BlockedColumn') { throw 'Retreat selection lacks execution checks' }
$nativeUseFire = Get-CR666RegressionMethod $nativeBody 'protected override void UseFire('
$shotWindow = Get-CR666RegressionMethod $terrain 'private static bool ShotWindow('
$meleeThreat = Get-CR666RegressionMethod $threats 'internal static bool MeleeAttack('
$threatGather = Get-CR666RegressionMethod $threats 'internal void Gather('
$skillGeometry = Get-CR666RegressionMethod $skillThreats 'internal static void GatherGeometry(Unit observer, List<Bounds> areas, bool projectiles)'
$playerGatherAreas = Get-CR666RegressionMethod $playerThreats 'internal static void GatherAreas(Unit observer)'
$playerGeometry = Get-CR666RegressionMethod $playerThreats 'private static void GatherGeometry(Unit observer, bool projectiles)'
$urgent = Get-CR666RegressionMethod $threats 'internal bool Urgent('
$risk = Get-CR666RegressionMethod $threats 'internal float Risk('
$evade = Get-CR666RegressionMethod $tactics 'private static void Evade('
$firePrefix = Get-CR666RegressionMethod $tactics 'private static bool Prefix(DolphLundrenSoldier __instance, ref float x, ref float y, float xSpeed, float ySpeed)'
if ($meleeThreat -notmatch 'hero as BroBase' -or $meleeThreat -notmatch 'BroBase\.MeleeType\.ThrowingKnife' -or
    $threatGather -notmatch 'MeleeAttack\(hero, !AttackProviders\.Bound\(player\)\)') {
    throw 'Sustained held ThrowingKnife attacks must feed the player melee threat collector.'
}
if ($skillGeometry -notmatch 'GatherMelee\(observer, areas\)' -or $skillGeometry -notmatch 'areas\.AddRange\(meleeAreas\)' -or
    $playerGatherAreas -notmatch 'GatherGeometry\(observer, false\)' -or
    $playerGeometry -notmatch 'SkillThreats\.GatherGeometry\(observer, Areas, projectiles\)' -or
    $threatGather -notmatch 'PlayerSkillThreats\.GatherAreas\(observer\)' -or
    $threatGather -notmatch 'areas\.AddRange\(PlayerSkillThreats\.Areas\)' -or
    $urgent -notmatch 'Clearance\(body, areas, blasts\) < 32f' -or
    $risk -notmatch 'Clearance\(body, areas, blasts\)') {
    throw 'MichaelBro melee areas must flow through production gathering, urgency and risk scoring.'
}
if ($evade -notmatch 'bool compareJump = urgent \|\|' -or
    $evade -notmatch 'plan\.LastEscapeRejection = reason' -or $evade -notmatch 'Debug\.Log') {
    throw 'Urgent escape must compare checked jumps and record why no safe route was selected.'
}
if ([regex]::Matches($nativeUseFire, 'Random\.Range\(0, 45\)').Count -ne 1 -or $shotWindow -match 'Random\.Range') {
    throw 'Shot planning must reuse native UseFire randomness without sampling a second launch angle.'
}
if ($firePrefix -notmatch 'CR666Terrain\.Weapon\(__instance, x, y, xSpeed, ySpeed\)' -or
    $firePrefix -notmatch 'RecordFireAttempt\(__instance, allowed\)' -or $firePrefix -notmatch 'return allowed') {
    throw 'Fire generation and the recorded sound permission must share the same Weapon result and arguments.'
}
Write-Host "GR666 offline regression passed: $checks behavior checks, retreat queue checks, and native fire handoff checks."

if ($RuntimeProbePath) {
    # Read-only runtime probe generated from the same production methods, using Unity physics.
    $probe = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace CR666RuntimeRegression {
public static class Enhancement { public const int Pursuit = 1, Evasion = 2; }
public class Settings { public bool Has(Unit body, int feature) { return true; } }
public static class Plugin { public static Settings Settings = new Settings(); }
public class BossObservation { public Vector3 Aim; }
public static class MovementSpeedController {
 public static float Multiplier(Unit body) {
  return (float)Assembly.Load("EnemyAIEnhancement").GetType("EnemyAIEnhancement.MovementSpeedController").GetMethod("Multiplier", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { body });
 }
}
public static class BossController {
 public static bool Segment(Unit body, Vector3 start, Vector3 end, Bounds shape) {
  return (bool)Assembly.Load("EnemyAIEnhancement").GetType("EnemyAIEnhancement.BossController").GetMethod("Segment", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { body, start, end, shape });
 }
}
public static class CR666Tactics {
'@
    foreach ($signature in @('internal static float TargetX(', 'internal static float MoveStopX(', 'private static Bounds Shape(', 'private static int SupportCount(', 'internal static bool Supported(', 'internal static float Margin(', 'internal static bool Walk(', 'internal static bool CanMoveToward(', 'private static void CombatMovementInput(')) {
        $probe += (Get-CR666RegressionMethod $tactics $signature).Replace('private static void CombatMovementInput(', 'internal static void CombatMovementInput(')
    }
    if ($HighGroundProbe) {
        $probe += (Get-CR666RegressionMethod $tactics 'private static bool HighEscape(').Replace('CR666Plan plan, CombatThreats threats,','CombatThreats threats,').Replace('if (FailedJump(plan, launch.x, TargetX(ai, column))) continue;','')
        $probe += @'
 public static string CheckBank(DolphLundrenSoldier body, DolfLundgrenAI ai) {
  var threats = new CombatThreats(body);
  Bounds shape = Shape(body);
  float risk = threats.Risk(shape, Vector3.zero);
  if (!threats.InMelee(shape, Vector3.zero)) throw new Exception("No cached close attack at these coordinates.");
  Vector3 start = new Vector3(body.X, body.Y, 0f), landing;
  GridPoint destination;
  if (!HighEscape(ai, body, threats, shape, risk, start, out destination, out landing)) {
   for(int distance=1;distance<=6;distance++) for(int side=-1;side<=1;side+=2) {
    int column=body.collumn+side*distance;
    Vector3 launch=new Vector3(MoveStopX(body,body.X,TargetX(ai,column)),body.Y,0f);
    if(Mathf.Abs(launch.x-start.x)<8f || !Walk(body,launch)) continue;
    if(!HighEscape(ai,body,threats,shape,risk,launch,out destination,out landing)) continue;
    string approach="Checked approach col="+column+" launch="+launch+" bank="+destination.collumn+"@"+landing+
     " risk="+risk+" -> "+threats.Risk(shape,landing-start)+" margin="+Margin(body,landing);
    ScriptContext.Logger(approach); return approach;
   }
   throw new Exception("No reachable bank or supported approach in this scene.");
  }
  string result = "High escape col=" + destination.collumn + " row=" + destination.row + " from=" + start + " to=" + landing +
   " risk=" + risk + " -> " + threats.Risk(shape, landing-start) + " margin=" + Margin(body, landing) + " candidates:";
  for(int i=-10;i<=10;i++) {
   if(Mathf.Abs(i)<2) continue;
   if(CR666Terrain.HighGround(ai, body.collumn+i, out destination, out landing)) result += " " + destination.collumn + "@" + landing;
  }
  return result;
 }
}
// Read only the owner's last threat snapshot. Do not run Gather, Think or GetInput in game.
public class CombatThreats {
 readonly object snapshot;
 public CombatThreats(Unit body) {
  Type controller = Assembly.Load("EnemyAIEnhancement").GetType("EnemyAIEnhancement.BossController");
  var observations = (System.Collections.IDictionary)AccessTools.Field(controller, "Observations").GetValue(null);
  object memory = observations[body];
  object plan = AccessTools.Field(memory.GetType(), "CR666").GetValue(memory);
  snapshot = AccessTools.Field(plan.GetType(), "Threats").GetValue(plan);
 }
 public bool InMelee(Bounds shape, Vector3 shift) { return (bool)AccessTools.Method(snapshot.GetType(), "InMelee").Invoke(snapshot, new object[]{shape, shift}); }
 public float Risk(Bounds shape, Vector3 shift) { return (float)AccessTools.Method(snapshot.GetType(), "Risk").Invoke(snapshot, new object[]{shape, shift}); }
}
public static class CR666Terrain {
 public static string JumpRejection;
'@
        foreach ($signature in @('private static bool RejectJump(', 'private static bool FlightFrom(', 'private static bool Removed(', 'private static bool Floor(', 'internal static bool Landing(', 'internal static bool HighGround(', 'internal static bool HighGroundFrom(', 'internal static bool HighSurfaceFrom(', 'internal static bool JumpRoute(', 'internal static bool JumpFrom(')) {
            $probe += Get-CR666RegressionMethod $terrain $signature
        }
    }
    $probe += @'
}
public static class RuntimeProbe {
 public static string Main() {
  DolphLundrenSoldier body = UnityEngine.Object.FindObjectOfType<DolphLundrenSoldier>();
  if (body == null || Time.timeScale != 0f) throw new Exception("Requires an existing frozen CR666 scene.");
  DolfLundgrenAI ai = body.GetComponent<DolfLundgrenAI>();
  MethodInfo nativeTarget = typeof(PolymorphicAI).GetMethod("GetTargetX", BindingFlags.Instance | BindingFlags.NonPublic);
  int checks = 0;
  for (int offset = -6; offset <= 6; offset++) {
   int column = body.collumn + offset;
   float expected = (float)nativeTarget.Invoke(ai, new object[] { new GridPoint(column, body.row) });
   if (Mathf.Abs(CR666Tactics.TargetX(ai, column) - expected) > 0.001f) throw new Exception("Native target mismatch.");
   checks++;
  }
'@
    if ($HighGroundProbe) {
        $probe += '  string result = CR666Tactics.CheckBank(body, ai); ScriptContext.Logger(result); return result;'
    } else {
        $probe += @'
  Vector3 start = new Vector3(body.X, body.Y, 0);
  Vector3 aim = HeroController.GetPlayerPosition(0);
  int direction = aim.x < body.X ? 1 : -1;
  float reach = Mathf.Max(16f, body.speed * MovementSpeedController.Multiplier(body) * 0.15f);
  bool fullStep = CR666Tactics.CanMoveToward(body, body.X + direction * reach);
  bool left = false, right = false;
  CR666Tactics.CombatMovementInput(ai, body, new BossObservation { Aim = aim }, ref left, ref right);
  if (fullStep || !(direction < 0 ? left && !right : right && !left))
   throw new Exception("Scene does not reproduce full-step rejection with an available shorter step.");
  checks++;
  return checks + " real-physics checks passed. Native target coordinates agree. Full lookahead rejected=" + !fullStep + "; shortened movement=" + left + "," + right + "; no game state changed.";
'@
    }
    $probe += "`n }`n}`n}"
    [IO.File]::WriteAllText($RuntimeProbePath, $probe, (New-Object Text.UTF8Encoding($false)))
    Write-Host "Generated read-only runtime probe $RuntimeProbePath"
}
