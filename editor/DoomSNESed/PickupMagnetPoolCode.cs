using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Verified retail ABI only. Not installed in ROMs yet. The source archive's
 // 38-byte movable structure is confirmed by the retail allocation instructions.
 public static class PickupMagnetPoolCode {
  public const int MovableStart=0x5a8e,MovableEnd=0x6966,FixedStart=0x6966,FixedEnd=0x6f06,Stride=38,AllocatedCount=0x172,ProcessingCount=0x174,ProcessingList=0x70b6,Size=96;
  public static void ValidateLayout(byte[] b){
   Bin.Require(!RomLayout.SourceBuilt(b),"Relocated pickup attraction pool mappings are not verified.");
   byte[] count={0x3d,0xa0,0xb9,0xa1,0x63,0x3f,0x61,7,3,0xd0,0x9b,1,0x90};
   byte[] pool={0xf2,0x68,0x5a,0xa1,0x26,0x22,0x51,0x42,0xd0,8,0xfb,0x22,0x1c,0xf1,0xb5,0x70,0xd1,0x41,0xd0,8,0xfb,0xd1,0xec,0xe1,0xbc,0x31,0xdc,0x3d,0xa0,0xba,0xd0,0x90};
   byte[] end={0xf6,6,0x6f,0xba,0x66,0x2a,8,4,0x1d};
   Bin.Require(Bin.Matches(b,0xdc2,count)&&Bin.Matches(b,0xdd0,pool)&&Bin.Matches(b,0x1de3,end),"Unmapped native pickup object pools/counters.");
  }
  // Returns R8=first free non-player slot, or0. Read-only; clobbers R0..R2,
  // R8 and flags; preserves other registers and both banks; returns via R11.
  public static byte[] Build(){var c=new List<byte>();Action<int> branchFail=op=>{c.AddRange(new byte[]{(byte)op,5,1,0xa8,0,0x9b,1});};
   c.AddRange(new byte[]{0x3d,0xa0,0xb9,0xa1,1,0x3f,0x61});branchFail(13);
   c.AddRange(new byte[]{0xa1,99,0x3f,0x61});branchFail(12);
   int first=MovableStart+Stride;c.AddRange(new byte[]{0xf8,(byte)first,(byte)(first>>8),0xa1,Stride,0xa2,99});int loop=c.Count;
   c.AddRange(new byte[]{0x48,0xd0,9,0,1});int found=c.Count-3;
   c.AddRange(new byte[]{0x28,0x51,0xe2,8,0,1});int again=c.Count-3;c[again+1]=(byte)(loop-again-2);
   c.AddRange(new byte[]{0xa8,0});int finish=c.Count;c.AddRange(new byte[]{0x9b,1});c[found+1]=(byte)(finish-found-2);
   Bin.Require(c.Count<=Size,"Pickup pool search exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
