namespace DoomSNESed {
 // Separate inactive record identity: shares the allocator mechanism, never
 // the boost record itself. Native map reset invalidates both independently.
 public static class PlayerMovementStorageCode {
  public const int Size=PlayerBoostStorageCode.Size,Crouching=6,PreviousJoy=8,VerticalSpeed=10,Fraction=12;
  public static readonly int[] Signature={0x5344,0x4d54,0x3030,0x2131};
  public static byte[] Build(){return PlayerBoostStorageCode.BuildWithSignature(Signature,0,0);}
 }
}
