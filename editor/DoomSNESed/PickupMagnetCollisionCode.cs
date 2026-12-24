using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development entry adapter; not installed in a live ROM. R12=promoted item,
 // R11=bank0 return bridge, native 8.8 VX/VY already prepared in object RAM.
 // Uses enemy line/sector collisions without AI, triggers or gravity/target logic.
 public static class PickupMagnetCollisionCode {
  public const int Size=64,NativeEntry=0x9fdf,CollisionPolicy=0xa6d0;
  public static void ValidateLayout(byte[] b){PickupMagnetPoolCode.ValidateLayout(b);int objects=ActorObjectTables.DefinitionBase(b);byte[] entry={0x3e,0xa0,0xa8,0xa0,GraphicsAssets.CpuBank(objects),0x3f,0xdf,0xbc,0x3e,0x55,0x3d,0x40,0x3f,0x85,0xf1,0,0,0x1e,0x51,0xef,0x3e,0xa0,0x92,0xbc,0x3e,0x56};Bin.W16(entry,15,objects+2);Bin.Require(Bin.Matches(b,0x1fcb,entry),"Unmapped native attraction collision entry.");}
  public static byte[] Build(int diameter){Bin.Require(diameter>=2&&diameter<=16,"Attraction body diameter must be2..16.");var c=new List<byte>{
   0xf1,0x22,1,0xa0,0,0x3d,0x31, // no line use/trigger/item processing
   0xf1,0x52,1,0xa0,8,0x3d,0x31, // collide with solid objects only
   0xf0,0xd0,0xa6,0x3e,0xa0,0xa8, // native enemy collision policy
   0xa0,(byte)diameter,             // physical body, not pickup reach
   0xf1,0xdf,0x9f,0xa8,0,0xb1,0x3d,0x98,1};
   while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
