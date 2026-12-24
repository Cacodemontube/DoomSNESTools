namespace DoomSNESed {
 // DoomFX rlram7.a RAM7C0: the first column's two unused 64-byte tiles.
 // AMLevelText is30bytes (RLCharX27), followed by8 SingleBitArray bytes.
 // The HUD occupies separate padding cells; render workspaces start above9D00.
 public static class MouseSharedRamLayout {
  public const int PaddingStart=0x400+18*64,PaddingEnd=PaddingStart+2*64,NativeEnd=PaddingStart+30+8,Yaw=0x8e8;
  public static void Verify(byte[] rom){GameplayHudLayout.VerifyContext(rom);Bin.Require(NativeEnd<=GameplayHudLayout.Buffer&&GameplayHudLayout.Buffer+28<=GameplayHudLayout.Strip&&GameplayHudLayout.Strip+2<=GameplayHudLayout.Clock&&GameplayHudLayout.Clock+8<=Yaw&&Yaw+2<=PaddingEnd,"Mouse yaw overlaps native/HUD character padding.");Bin.Require(GameplayHudLayout.CpuClock+10==MousePortReaderCode.State&&MousePortReaderCode.State+6==MouseMotionCode.Output&&MouseMotionCode.Output+6<=0x100,"Mouse CPU state overlaps HUD/stack storage.");}
 }
}
