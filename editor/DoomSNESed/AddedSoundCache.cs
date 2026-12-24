namespace DoomSNESed {
 internal static class AddedSoundCache {
  internal const int Init=0x1f3e25;
  static readonly byte[] Native={0xa9,0x80,0xff,0x8d,0x8c,0x08,0x8d,0x99,0x08,0x8d,0xa6,0x08,0x8d,0xb3,0x08};
  // The native initializer caches waveFF in all four idle stream slots.
  // FF is a real DSP wave ID, so a first use falsely hits an unloaded cache.
  // Wave0 denotes a resident/non-turbo entry and cannot be a streamed request.
  internal static void Apply(byte[] target){Bin.Require(Bin.Matches(target,Init,Native),"Native turbo cache initializer differs;cannot enable added wave255.");target[Init+2]=0;}
 }
}
