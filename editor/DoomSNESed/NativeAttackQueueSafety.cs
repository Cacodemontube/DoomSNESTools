using System;
namespace DoomSNESed {
 // rlenemies5.a _RLEA2000: entries contain an actor word and an action word.
 // A target refresh can clear TObj after an animation queued its attack.
 // The retail missing-target branch advances only past the actor word, then
 // reads the action as an actor. Reuse _RLEA8200's two increments to consume
 // the action as well. Its existing INC R11 delay slot remains unchanged.
 internal static class NativeAttackQueueSafety {
  internal const int Operand=0x1966;
  static readonly byte[] Prefix={0x4b,0xdb,0x2c,0xb0,0x09,0x35,0xa0,0x22,0x5c,0x40,0x2d,0xb0,0x09};
  static readonly byte[] Suffix={0xdb,0x1a,0x4b,0x3e,0xab,0xbc,0x9a,0x01};
  static readonly byte[] Advance={0xdb,0xdb,0x05,0xc6,0x4b};
  internal static int Repair(byte[] image){
   Bin.Require(image!=null&&image.Length>=0x200000,"Enemy attack queue requires a complete Doom SNES ROM.");
   if(RomLayout.SourceBuilt(image))return 0;
   if(ActorModule.Find(image)==null&&ActorRefireOwnedFormat.Find(image)==null)return 0;
   Bin.Require(Bin.Matches(image,0x1959,Prefix)&&Bin.Matches(image,Operand+1,Suffix)&&Bin.Matches(image,0x1990,Advance)&&(image[Operand]==0xf2||image[Operand]==0x29),"The ROM uses an unmapped native enemy attack queue; its missing-target continuation cannot be repaired safely.");
   if(image[Operand]==0x29)return 0;
   image[Operand]=0x29;return 1;
  }
 }
}
