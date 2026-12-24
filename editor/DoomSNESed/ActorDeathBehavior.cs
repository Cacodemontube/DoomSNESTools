using System;using System.Linq;
namespace DoomSNESed {
 public enum ActorDeathBehavior {Custom=-1,OrdinaryCorpse=0,BaronE1M8=1,CyberdemonE2M8=2,SpiderLevelExit=3,CacodemonFall=4,LostSoulDisappear=5,BarrelExplosion=6}
 internal static class NativeActorDeathCallbacks {
  internal const int Pickup=0x90f3;
  internal static readonly int[] Values={0x9129,0x9193,0x9163,0x916c,0x913f,0x90fd};
  static readonly int[] Entries={0x90f3,0x9129,0x9193,0x9163,0x916c,0x913f,0x90fd};
  static readonly string[] Signatures={"bc 3e 54 40 a1 10 c1 05 2d 90 a0 16 5c 3d 40 3f","3d a0 ba e0 90 bc 3e 54 40 a1 28 3d 71 90 ba 11","3d a0 3d f1 01 08 61 08 8d 01 f1 8a 01 3d 41 d0","3d a0 3d f1 02 08 61 08 bc a0 0b 3e a0 f4 05 b6","a0 0b 3e a0 f4 05 b6 01 fb 5e 90 a0 5f 3f df a5","a0 16 5c 3d 40 3f 8e f1 82 30 51 12 40 a0 0e 5c","a0 16 5c 3d 40 3f 8e f1 8c 30 21 50 3d a0 b9 e0"};
  static readonly byte[][] Code=Signatures.Select(s=>s.Split(' ').Select(v=>Convert.ToByte(v,16)).ToArray()).ToArray();
  internal static void Verify(byte[] source){EnemyEngine.Verify(source);for(int i=0;i<Entries.Length;i++)Bin.Require(PwadBoss.MatchesCallback(source,Entries[i]&0x7fff,Code[i]),"Native actor death routine differs from the verified engine.");}
  internal static int Get(byte[] source,ActorDeathBehavior behavior){Verify(source);Bin.Require(behavior>=ActorDeathBehavior.OrdinaryCorpse&&behavior<=ActorDeathBehavior.LostSoulDisappear,"Choose a supported native death behavior.");return Values[(int)behavior];}
 }
 public static class ActorDeathBehaviors {
  static int Callback(byte[] source,ActorDeathBehavior value){
   if(value==ActorDeathBehavior.BarrelExplosion){ActorBarrelBlast.Verify(source);Bin.Require(Bin.Matches(source,0x10ca,new byte[]{0xf0,0xd4,0x2b,0x67,0xa0,0x1e,0x09,0x2b,0x5c,0x40,0xa1,0x0d,0x2e,0x12,0x1e,0x51}),"Native barrel death callback differs from the verified engine.");return 0x90ca;}
   Bin.Require(value>=ActorDeathBehavior.OrdinaryCorpse&&value<=ActorDeathBehavior.LostSoulDisappear,"Choose a supported native death behavior.");
   return NativeActorDeathCallbacks.Get(source,value);
  }
  public static ActorDeathBehavior Get(byte[] source,MarineActorProgram program){
   int value=Bin.U16(program.Bytes,ActorDeathSafety.CallbackOffset(program));
   for(int i=0;i<7;i++)if(value==Callback(source,(ActorDeathBehavior)i))return (ActorDeathBehavior)i;
   return ActorDeathBehavior.Custom;
  }
  public static void Set(byte[] source,MarineActorProgram program,ActorDeathBehavior value){
   int action=Callback(source,value),field=ActorDeathSafety.CallbackOffset(program);
   if(value==ActorDeathBehavior.BarrelExplosion){
    if(Bin.U16(program.Bytes,field)==action)return;
    var next=program.Relocate(program.Address);int state=0x1f0000+Bin.U16(next.Bytes,9)-next.Address,pointer=state+4;
    Bin.Require(next.Relocations.Contains(pointer),"Actor death state has no owned relocation.");
    int current=0x1f0000+Bin.U16(next.Bytes,pointer)-next.Address;
    if(field==current+7&&Bin.Matches(next.Bytes,current,new byte[]{8,0xb9,8,0xba,8,0xbb,0x81})&&Bin.Matches(next.Bytes,current+9,new byte[]{1,0xbb})){
     Bin.W16(program.Bytes,field,action);Bin.W16(program.Bytes,13,NativeBlastSettings.NonzeroDamage(Bin.U16(program.Bytes,13)));return;
    }
    int start=next.Bytes.Length;byte[] sequence=Bin.Slice(source,0x1fe028,11),bytes=new byte[start+sequence.Length];Buffer.BlockCopy(next.Bytes,0,bytes,0,start);Buffer.BlockCopy(sequence,0,bytes,start,sequence.Length);
    next.Bytes=bytes;next.ScriptLength+=sequence.Length;Bin.W16(next.Bytes,pointer,next.Address+start);
    Bin.W16(next.Bytes,13,Bin.U16(source,0x1f0000+ActorBarrelBlast.Definition+13));
    Bin.W16(next.Bytes,23,Bin.U16(source,0x1f0000+ActorBarrelBlast.Definition+15));
    next.Relocate(next.Address);ActorSpriteFrames.Validate(source,next);
    program.Bytes=next.Bytes;program.ScriptLength=next.ScriptLength;return;
   }
   // CallbackOffset proves that these two bytes are an external action, not
   // an owned state pointer. No graph resize or additional ROM space is needed.
   Bin.W16(program.Bytes,field,action);
  }
 }
}
