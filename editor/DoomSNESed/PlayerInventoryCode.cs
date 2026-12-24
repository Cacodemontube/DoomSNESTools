using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Native inventory initializer: same-bank JSR replacing the original
 // STZ _PlayerBackPack at1ffae3; ownership and allocation use EngineStorage.
 public static class PlayerInventoryCode {
  public const int Hook=0x1ffae3,Size=128,Table=64;
  public static readonly int[] Ram={0x6dd,0x6d3,0x6d5,0x6d7,0x6d9};
  public static int[,] Read(byte[] bytes,int address){Bin.Require(address>=0x1f0000&&address+Size<=bytes.Length,"Inventory helper outside ROM bank.");var values=new int[5,5];for(int f=0;f<5;f++)for(int s=0;s<5;s++)values[f,s]=Bin.U16(bytes,address+Table+f*10+s*2);Bin.Require(Bin.Matches(bytes,address,Build(address,values)),"Inventory helper code differs from the verified format.");return values;}
  public static byte[] Build(int address,int[,] values){Bin.Require(address>=0x1f0000&&address+Size<=0x200000,"Inventory helper must fit CPU ROM bank5f.");Bin.Require(values!=null&&values.GetLength(0)==5&&values.GetLength(1)==5,"Inventory table requires five fields and five skills.");var code=new List<byte>();Action<int> emit=v=>code.Add((byte)v);Action<int,int> word=(op,v)=>{emit(op);emit(v);emit(v>>8);};emit(8);emit(0xc2);emit(0x30);emit(0x48);emit(0xda);word(0xad,0x736);word(0x29,255);word(0xc9,5);emit(0x90);emit(3);word(0xa9,0);emit(0x0a);emit(0xaa);
  for(int field=0;field<5;field++){int table=address+Table+field*10;emit(0xbf);emit(table);emit(table>>8);emit(0x5f);word(0x8d,Ram[field]);}word(0x9c,0x6e3);emit(0xfa);emit(0x68);emit(0x28);emit(0x60);Bin.Require(code.Count<=Table,"Inventory helper exceeds table boundary.");while(code.Count<Size)emit(0xea);byte[] result=code.ToArray();for(int field=0;field<5;field++)for(int skill=0;skill<5;skill++){int value=values[field,skill];Bin.Require(value>=0&&value<=32767,"Inventory grants must be 0..32767.");Bin.W16(result,Table+field*10+skill*2,value);}return result;}
 }
}
