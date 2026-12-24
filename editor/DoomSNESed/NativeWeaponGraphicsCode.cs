using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // CPU graphics metadata extension, copied to WRAM before the GSU starts.
 // Source-built/XBAND layouts and conflicts with other WRAM owners require
 // separate validation before compiler integration.
 public static class NativeWeaponGraphicsCode {
  public const int Wram=0x5200,Stride=24,Table=264,Size=320;
  public static readonly int[] Hooks={0x1c09fe,0x1c0a04,0x1c0be1,0x1c0bea,0x1c0bf0,0x1c0bfb,0x1c0c00,0x1c0c05,0x1c0c0a,0x1c0c0f,0x1c0c1c};
  public static readonly int[] Sources={0x2a81,0x2a91,0x2b4d,0x2bbd,0x2bcd,0x2b9d,0x2bad,0x2b7d,0x2b8d,0x2b5d,0x2b6d};
  public static byte[] Bridge(int field){Bin.Require(field>=0&&field<11,"Unknown weapon graphics field.");int target=Wram+field*Stride;return new byte[]{0x22,(byte)target,(byte)(target>>8),0x7e};}
  public static int[,] Capture(byte[] source,int first,int second){Bin.Require(!RomLayout.SourceBuilt(source)&&first>=0&&first<8&&second>=0&&second<8,"Unsupported additional weapon graphics template.");var values=new int[11,2];for(int i=0;i<11;i++){Bin.Require(Bin.Matches(source,Hooks[i],new byte[]{0xbf,(byte)Sources[i],(byte)(Sources[i]>>8),0x7e}),"Weapon graphics lookup mapping differs.");for(int slot=0;slot<2;slot++)values[i,slot]=Bin.U16(source,0x1c0000+Sources[i]-0x2000+(slot==0?first:second)*2);}return values;}
  public static byte[] Build(int[,] fields){Bin.Require(fields!=null&&fields.GetLength(0)==11&&fields.GetLength(1)==2,"Two complete weapon graphics records are required.");var bytes=Enumerable.Repeat((byte)0xea,Size).ToArray();for(int i=0;i<11;i++){
   var c=new List<byte>{8,0xe0,16};if(i<2)c.Add(0);c.AddRange(new byte[]{0x90,6,0x28});int data=Wram+Table+i*4-16;c.AddRange(new byte[]{0xbf,(byte)data,(byte)(data>>8),0x7e,0x6b,0x28,0xbf,(byte)Sources[i],(byte)(Sources[i]>>8),0x7e,0x6b});Buffer.BlockCopy(c.ToArray(),0,bytes,i*Stride,c.Count);for(int slot=0;slot<2;slot++){Bin.Require(fields[i,slot]>=0&&fields[i,slot]<=65535,"Weapon graphics field exceeds a word.");Bin.W16(bytes,Table+i*4+slot*2,fields[i,slot]);}
  }return bytes;}
  public static byte[] InitializeAtReset(int module,int reset){Bin.Require(module>=0x1f0000&&module<=0x200000-Size&&reset>=0x1f0000&&reset<=0x1fffff,"Weapon level initializer exceeds bank5F.");return new byte[]{8,0x78,0xc2,0x30,0x48,0xda,0x5a,0x8b,0xa2,(byte)module,(byte)(module>>8),0xa0,(byte)(Wram&255),(byte)(Wram>>8),0xa9,(byte)((Size-1)&255),(byte)((Size-1)>>8),0x54,0x7e,0x5f,0xab,0x7a,0xfa,0x68,0x28,0x5c,(byte)reset,(byte)(reset>>8),0x5f};}
  public static byte[] Initialize(int module){Bin.Require(module>=0x1f0000&&module<=0x200000-Size,"Weapon WRAM module must fit ROM bank 5F.");return new byte[]{0xc2,0x30,0x8b,0xa2,0,0,0xa0,0,0x20,0xa9,0xaa,0x31,0x54,0x7e,0x5c,0xa2,(byte)module,(byte)(module>>8),0xa0,(byte)(Wram&255),(byte)(Wram>>8),0xa9,(byte)((Size-1)&255),(byte)((Size-1)>>8),0x54,0x7e,0x5f,0xa2,0xab,0x31,0xa0,0xab,0x51,0xab,0x6b};}
 }
}


