param()
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'src\HarmonyDiagnostics.WorldState.cs')
function Get-ProductionMethod([string]$signature) {
    $start = $source.IndexOf($signature)
    if ($start -lt 0) { throw "Missing production method: $signature" }
    $end = $source.IndexOf('{', $start) + 1
    $depth = 1
    while ($depth -gt 0 -and $end -lt $source.Length) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    return $source.Substring($start, $end - $start)
}
# Only replace the sender's stream constructor to count input copies. The send
# loop and compressor remain production code; serialization and RPC are substitutes.
$sender = (Get-ProductionMethod 'private static void SendWorldStates(').Replace('new MemoryStream()', 'new TrackedInputStream()')
$compressor = Get-ProductionMethod 'private static byte[] CompressWorldStates('
$writerStart = $source.IndexOf('[System.Runtime.InteropServices.StructLayout(')
$writerEnd = $source.IndexOf('private static void SendWorldStates(')
if ($writerStart -lt 0 -or $writerEnd -lt $writerStart) { throw 'Missing production number writer' }
$numberWriter = $source.Substring($writerStart, $writerEnd - $writerStart)
$fixture = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
public enum PID { TargetOthers, TargetOne }
public delegate void RpcSignature<T1,T2>(T1 epoch, T2 bytes);
public sealed class TrackedInputStream : MemoryStream {
 public static int Copies;
 public static long CopiedBytes;
 public override byte[] ToArray() { Copies++; CopiedBytes+=Length; return base.ToArray(); }
}
namespace Networking {
 public static class Networking {
  public static void RPC<T1,T2>(PID target, RpcSignature<T1,T2> rpc, T1 epoch, T2 bytes, bool reliable) {
   if(!reliable) throw new Exception("reliable RPC flag changed");
   WorldSendFixture.Capture(target,(long)(object)epoch,(byte[])(object)bytes,true);
  }
  public static void UnreliableRPC<T1,T2>(PID target, bool first, bool second, RpcSignature<T1,T2> rpc, T1 epoch, T2 bytes) {
   if(!first || second) throw new Exception("unreliable RPC flags changed");
   WorldSendFixture.Capture(target,(long)(object)epoch,(byte[])(object)bytes,false);
  }
 }
}
public static class WorldSendFixture {
 private sealed class WorldSnapshot { public byte[] Bytes; }
 private sealed class Packet { public PID Target; public long Epoch; public byte[] Bytes; public bool Reliable; }
 private static long _worldEpoch=73;
 private static readonly List<Packet> Packets=new List<Packet>();
 private static readonly List<byte[]> Retained=new List<byte[]>();
 private static readonly List<byte[]> ExpectedRetained=new List<byte[]>();
 private static Action OnSend;
 private static int Checks;
 private static void WriteWorldState(BinaryWriter writer, WorldSnapshot state) { writer.Write(state.Bytes); }
 private static void ReceiveCompressedWorldStatesRPC(long epoch, byte[] bytes) { throw new Exception("unexpected local dispatch"); }
__SENDER__
__COMPRESSOR__
__NUMBER_WRITER__
 public static void Capture(PID target, long epoch, byte[] bytes, bool reliable) {
  Packets.Add(new Packet { Target=target,Epoch=epoch,Bytes=bytes,Reliable=reliable });
  var callback=OnSend; OnSend=null;
  if(callback!=null) callback();
 }
 private static void Require(bool value, string message) {
  if(!value) throw new Exception(message);
  Checks++;
 }
 private static WorldSnapshot[] Make(params int[] lengths) {
  var states=new WorldSnapshot[lengths.Length];
  for(var i=0;i<lengths.Length;i++) {
   var bytes=new byte[lengths[i]]; new Random(i+lengths[i]).NextBytes(bytes);
   states[i]=new WorldSnapshot { Bytes=bytes };
  }
  return states;
 }
 private static byte[] Join(WorldSnapshot[] states, int start, int count) {
  using(var stream=new MemoryStream()) {
   for(var i=start;i<start+count;i++) stream.Write(states[i].Bytes,0,states[i].Bytes.Length);
   return stream.ToArray();
  }
 }
 private static byte[] LegacyCompress(byte[] bytes) {
  using(var output=new MemoryStream()) {
   using(var zip=new DeflateStream(output,CompressionMode.Compress,true)) zip.Write(bytes,0,bytes.Length);
   return output.ToArray();
  }
 }
 private static void CheckPacket(int index, byte[] raw, PID target, bool reliable) {
  var packet=Packets[index];
  Require(packet.Target==target && packet.Epoch==_worldEpoch && packet.Reliable==reliable,"routing/epoch at "+index);
  var expected=LegacyCompress(raw);
  Require(Convert.ToBase64String(packet.Bytes)==Convert.ToBase64String(expected),"legacy compressed bytes at "+index);
  using(var input=new MemoryStream(packet.Bytes))
  using(var zip=new DeflateStream(input,CompressionMode.Decompress))
  using(var output=new MemoryStream()) {
   var buffer=new byte[257]; int count;
   while((count=zip.Read(buffer,0,buffer.Length))>0) output.Write(buffer,0,count);
   Require(Convert.ToBase64String(output.ToArray())==Convert.ToBase64String(raw),"decoded payload at "+index);
  }
  Retained.Add(packet.Bytes); ExpectedRetained.Add(expected);
 }
 private static void CheckCase(bool reliable, int[] lengths, params int[] groupCounts) {
  Packets.Clear();
  var states=Make(lengths);
  SendWorldStates(states,PID.TargetOne,reliable);
  Require(Packets.Count==groupCounts.Length,"packet count for "+String.Join(",",Array.ConvertAll(lengths,x=>x.ToString())));
  var start=0;
  for(var i=0;i<groupCounts.Length;i++) {
   CheckPacket(i,Join(states,start,groupCounts[i]),PID.TargetOne,reliable);
   start+=groupCounts[i];
  }
  Require(start==states.Length,"missing states");
 }
 private static void CheckNumberWriter() {
  using(var expected=new MemoryStream()) using(var actual=new MemoryStream()) {
   var oldWriter=new BinaryWriter(expected); BinaryWriter newWriter=new WorldBinaryWriter(actual);
   var random=new Random(73); var bytes=new byte[8];
   var singles=new[]{0,unchecked((int)0x80000000),0x7f800000,unchecked((int)0xff800000),0x7fc00001,1,0x007fffff,0x7f7fffff};
   var doubles=new[]{0L,long.MinValue,0x7ff0000000000000L,unchecked((long)0xfff0000000000000UL),0x7ff8000000000001L,1L,0x000fffffffffffffL,0x7fefffffffffffffL};
   for(int i=0;i<100000;i++) {
    random.NextBytes(bytes);
    float f=i<singles.Length?BitConverter.ToSingle(BitConverter.GetBytes(singles[i]),0):BitConverter.ToSingle(bytes,0);
    double d=i<doubles.Length?BitConverter.ToDouble(BitConverter.GetBytes(doubles[i]),0):BitConverter.ToDouble(bytes,0);
    oldWriter.Write(f); oldWriter.Write(d); newWriter.Write(f); newWriter.Write(d);
   }
   oldWriter.Flush(); newWriter.Flush();
   Require(Convert.ToBase64String(expected.ToArray())==Convert.ToBase64String(actual.ToArray()),"float/double wire bytes changed");
   Console.WriteLine("PASS: 100000 float/double pairs including signed zero, infinities, NaN and subnormals");
  }
 }
 public static void Run() {
  CheckNumberWriter();
  foreach(var reliable in new[] { false,true }) {
   CheckCase(reliable,new int[0]);
   CheckCase(reliable,new[] { 1 },1);
   CheckCase(reliable,new[] { 999 },1);
   CheckCase(reliable,new[] { 1000 },1);
   CheckCase(reliable,new[] { 1001 },1);
   CheckCase(reliable,new[] { 400,600,3 },2,1);
   CheckCase(reliable,new[] { 700,700,13 },2,1);
   CheckCase(reliable,new[] { 9000,27,400,600,1 },1,3,1);
   CheckCase(reliable,new[] { 300,300,300,300,9,5000,7 },4,2,1);
  }
  Packets.Clear();
  var outer=Make(700,700,13); var inner=Make(1600,7);
  OnSend=delegate { SendWorldStates(inner,PID.TargetOne,false); };
  SendWorldStates(outer,PID.TargetOthers,true);
  Require(Packets.Count==4,"nested packet count");
  CheckPacket(0,Join(outer,0,2),PID.TargetOthers,true);
  CheckPacket(1,Join(inner,0,1),PID.TargetOne,false);
  CheckPacket(2,Join(inner,1,1),PID.TargetOne,false);
  CheckPacket(3,Join(outer,2,1),PID.TargetOthers,true);
  for(var i=0;i<Retained.Count;i++)
   Require(Convert.ToBase64String(Retained[i])==Convert.ToBase64String(ExpectedRetained[i]),"retained packet overwritten at "+i);
  Console.WriteLine("Input ToArray copies="+TrackedInputStream.Copies+", copied payload bytes="+TrackedInputStream.CopiedBytes);
  Require(TrackedInputStream.Copies==0,"sender still copies its uncompressed input before compression");
  Console.WriteLine("PASS: "+Checks+" send checks across "+Retained.Count+" packets");
 }
}
'@
Add-Type -TypeDefinition ($fixture.Replace('__SENDER__', $sender).Replace('__COMPRESSOR__', $compressor).Replace('__NUMBER_WRITER__', $numberWriter))
[WorldSendFixture]::Run()
