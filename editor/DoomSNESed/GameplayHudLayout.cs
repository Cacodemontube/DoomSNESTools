using System;using System.Linq;
namespace DoomSNESed {
 public static class GameplayHudLayout {
  public const int Kind=51,Size=2688,Font=2048,Tick=2176,Reset=2304,Mirror=2368,Metadata=2432,MillisTable=2496;
  public const int Buffer=0x8a8,Strip=Buffer+28,Clock=0x8e0,CpuClock=0xc0;
  public const int CpuTickHook=0x1c0677,CpuResetHook=0x1c0045,CpuMirrorHook=0x1c07d6,NativeFont=0x6573,FontBytes=93,NativeStop=0x816f;
  public const int LoaderHook=0x1f9f55,Bootstrap=2624,WramTick=0x6000,WramReset=0x6080,WramMirror=0x60c0;
  public static readonly byte[] LoaderNative={0xa2,0,0,0xa0,0,0x20,0xa9,0xaa,0x31,0x8b,0x54,0x7e,0x5c,0xab,0x60};
  public static readonly int[] DrawHooks={0x6520,0x6541,0x6568};
  public static readonly byte[] Flush={0xa1,0,0xa2,0,0x3d,0x4c,0,1},TickNative={0xee,0xfc,6,0xce,0xe9,6},ResetNative={0x9c,0xea,6,0xe2,0x20},MirrorNative={0xad,0xf2,6,0x8f,0xee,1,0x70};
  public static byte[] FontTemplate(byte[] rom){byte bank=rom[NativeMessageCatalog.FontBank];Bin.Require(bank==0||bank==0x5f&&NativeMessageAllocation.Find(rom)!=null,"Unverified native message font bank.");var code=Bin.Slice(rom,NativeFont,FontBytes);code[NativeMessageCatalog.FontBank-NativeFont]=0;return code;}
  public static void VerifyContext(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom),"Gameplay HUD mappings for relocated source engines are not verified.");Bin.Require(EngineRamLayout.Retail.Address("NumKills")==0x4c&&EngineRamLayout.Retail.Address("NumSecrets")==0x4e&&EngineRamLayout.Retail.Address("AutoMapMode")==0x1e6&&EngineRamLayout.Retail.Bytes==0x1fa,"Unsupported gameplay counter RAM layout.");Bin.Require(Bin.Matches(rom,0x16b,new byte[]{0xa0,0x70,0x3e,0xdf,0,1})&&Bin.Matches(FontTemplate(rom),0,new byte[]{0xa0,0,0x3d,0x4e,0xfa,0xce,0x0c,0xf9,0x0e,0x15,0xad,0,2})&&Bin.Matches(rom,NativeFont+FontBytes-2,new byte[]{0x9b,1}),"Native small-font or stop routine differs from the verified layout.");Bin.Require(Bin.Matches(rom,0x1c0686,new byte[]{0xad,0xea,6,0xc9,0x0f,0x0e}),"Native level-clock context differs.");}
  public static byte[] DrawBridge(int payload,int strip){int address=payload+strip*32;Bin.Require(payload>=0&&(payload&65535)+Size<=65536&&payload+Size<=0x200000&&strip>=0&&strip<3,"HUD helper exceeds native ROM.");return new byte[]{0xf0,(byte)address,(byte)(address>>8),0xa8,(byte)(0x40+(address>>16)),0x3d,0x98,1};}
  public static byte[] CpuBridge(int payload,int offset,int length){int address=0x7e0000+(offset==Tick?WramTick:offset==Reset?WramReset:WramMirror);var b=Enumerable.Repeat((byte)0xea,length).ToArray();b[0]=0x22;b[1]=(byte)address;b[2]=(byte)(address>>8);b[3]=(byte)(address>>16);return b;}
  public static byte[] LoaderBridge(int payload){var b=Enumerable.Repeat((byte)0xea,LoaderNative.Length).ToArray();b[0]=0x4c;Bin.W16(b,1,payload+Bootstrap);return b;}
 }
}

