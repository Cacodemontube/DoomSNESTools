using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Private general blast policy classifier. R7=pending key,R13=target,R11=return.
 // R0 result0native/1hit/2skip; only R0/R2/R6/R14/flags scratch, RAM/banks read-only.
 // Tagged full-byte identities snapshot original6..14 or added70..255. Known
 // stale/reused shooter slots fail closed; unowned player blasts stay native.
 public static class ActorBlastTargetCode {
  public static byte[] Build(int address,ActorBehaviorState state){
   return Build(address,state,false);
  }
  // The same allegiance rules can classify a projectile before impact, while
  // its ownership record still uses the launch-slot key rather than a queued
  // BFG radius key. Birth, record lifetime and impact routing must be installed
  // together before enabling this entry in an exported ROM.
  internal static byte[] BuildForProjectile(int address,ActorBehaviorState state){return Build(address,state,true);}
  static byte[] Build(int address,ActorBehaviorState state,bool projectile){
   state.Validate();Bin.Require(address>=0&&address<65536,"Blast classifier address must fit its bank.");var c=new AutomapSectorPolygonCode.Code(address);c.Word(6,0);c.Word(14,projectile?0xa001:EnemyBlastTargetCode.PendingKey);c.Emit(0xb7,0x3f,0x6e);c.If(12,"native");c.Word(14,projectile?0xa064:EnemyBlastTargetCode.PendingKey+14);c.Emit(0xb7,0x3f,0x6e);c.If(13,"native");c.Word(2,PickupMagnetPoolCode.FixedStart);
   c.Mark("scan");c.Emit(0x42,0x20,0xb0);c.If(8,"next");c.Word(14,2);c.Emit(0xb2,0x10,0x5e,0x40,0x3f,0x67);c.If(8,"next");c.Word(14,4);c.Emit(0xb2,0x10,0x5e,0x40);c.Word(14,ActorBlastIdentity.Mask);c.Emit(0x20,0x7e);c.Word(14,ActorBlastIdentity.Marker);c.Emit(0x3f,0x6e);c.If(8,"next");ActorBlastIdentity.Decode(c,2,4,14);c.Word(14,6);c.Emit(0x3f,0x6e);c.If(12,"next");c.Word(14,15);c.Emit(0x3f,0x6e);c.If(12,"validIdentity");c.Word(14,70);c.Emit(0x3f,0x6e);c.If(12,"next");c.Mark("validIdentity");c.Emit(0x20,0xb6);c.If(8,"native");c.Emit(0x26,0xb2);
   c.Mark("next");c.Word(14,8);c.Emit(0x22,0x5e);c.Word(14,PickupMagnetPoolCode.FixedEnd);c.Emit(0xb2,0x3f,0x6e);c.If(8,"scan");c.Emit(0x20,0xb6);c.If(9,"native");c.Word(14,6);c.Emit(0xb6,0x10,0x5e,0x40,0x22,0xb0);c.Word(14,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xb2,0x10,0x6e);c.If(12,"skip");c.Word(14,PickupMagnetPoolCode.MovableEnd);c.Emit(0xb2,0x3f,0x6e);c.If(13,"skip");c.Word(14,38);c.Mark("alignOwner");c.Emit(0x20,0xb0);c.If(9,"ownerAligned");c.Emit(0x20,0x6e);c.If(12,"skip");c.Jump("alignOwner");
   c.Mark("ownerAligned");c.Emit(0x42,0xd0);c.If(9,"skip");ActorBlastIdentity.Decode(c,6,4,14);c.Emit(0x20,0x1e,0xa0,5,0x52,0x3d,0x40,0x3f,0x6e);c.If(8,"skip");c.Emit(0xb2,0x3f,0x6d);c.If(9,"skip");
   c.Emit(0xa0,5,0x52,0x3d,0x40);var groups=new List<byte[]>();for(int type=6;type<256;type++){if(type>=15&&type<70||state.Modes[type]==0)continue;c.Word(14,type);c.Emit(0x3f,0x6e);if(state.Modes[type]==1)c.If(9,"skip");else{int group=groups.FindIndex(b=>b.SequenceEqual(state.Targets[type]));if(group<0){group=groups.Count;groups.Add(state.Targets[type]);}c.If(9,"group"+group);}}
   c.Jump("hit");for(int group=0;group<groups.Count;group++){c.Mark("group"+group);c.Word(14,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbd,0x12,0x6e);c.If(12,"skip");c.Word(14,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbd,0x3f,0x6e);c.If(13,"skip");c.Word(14,38);c.Mark("alignTarget"+group);c.Emit(0x20,0xb2);c.If(9,"targetAligned"+group);c.Emit(0x22,0x6e);c.If(12,"skip");c.Jump("alignTarget"+group);c.Mark("targetAligned"+group);c.Emit(0xa0,5,0x5d,0x3d,0x40);for(int target=6;target<256;target++)if((target<15||target>=70)&&(groups[group][target/8]&(1<<(target&7)))!=0){c.Word(14,target);c.Emit(0x3f,0x6e);c.If(9,"hit");}c.Jump("skip");}
   c.Mark("hit");c.Word(0,1);c.Jump("return");c.Mark("skip");c.Word(0,2);c.Jump("return");c.Mark("native");c.Word(0,0);c.Mark("return");c.Emit(0x9b,1);Bin.Require(address+c.Bytes.Count<=65536,"General BFG policy exceeds its native code bank.");c.Finish();return c.Bytes.ToArray();
  }
 }
}


