using System.Linq;
namespace DoomSNESed {
 // R7 is dead in RLCheckCeiling: its only later use is assigned from R13
 // before damage; closing-task callers do not read it before returning to
 // the dispatcher. Platforms reload FPSCount on their next invocation.
 public static class PlayerCrouchCeilingBridge {
  public const int Hook=0x5e40;
  public static readonly byte[] Native={0xc0,0x16,0x3f,0x85,0xf0,0x9d,0xfe,0x1e,0x56,0xbc,0x3e,0x5e,0x11,0x40,0xef};
  public static byte[] NativeFor(byte[] rom){var actor=ActorModule.Find(rom);return NativeForObjects(actor==null?ActorObjectTables.NativeObjects:actor.Objects);}
  internal static byte[] NativeForObjects(int objects){ActorCrouchLink.ValidateObjectBase(objects);var bytes=(byte[])Native.Clone();Bin.W16(bytes,5,objects+3);return bytes;}
  public static byte[] Build(int address){PlayerCrouchCeilingHeightCode.BuildFarHook(address);var b=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] jump={0x27,0xb8,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5e,0x3d,0x98,1};System.Buffer.BlockCopy(jump,0,b,0,jump.Length);b[14]=0xb7;return b;}
 }
}
