using System;
namespace DoomSNESed {
 // Separate state identity: cannot match the existing pickup boost record.
 // One inactive native movable slot, invalidated by the normal map pool reset.
 // Lookup/create ABI is the already verified PlayerBoostStorageCode template.
 public static class PlayerConditionStorageCode {
  public const int Size=PlayerBoostStorageCode.Size;
  public static readonly int[] Signature={0x5344,0x434e,0x3030,0x2131};
  public static byte[] Build(int capacity){Bin.Require(capacity>=1&&capacity<=18000,"Condition stamina capacity must be1..18000 ticks.");return PlayerBoostStorageCode.BuildWithSignature(Signature,capacity,0);}
 }
}
