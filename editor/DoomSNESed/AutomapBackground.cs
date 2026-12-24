using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class AutomapBackground {
  public const int Start=0x69e9,Length=119;public const string Key="automap.background";
  static readonly byte[] Original=Convert.FromBase64String("/fLp+AkAAqwS8P8AOdnZOdnZOdnZOdnZOdnZOdnZOdnZOdnZYDnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2fAA/znZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZ2TnZPNkpV+gIkQE=");
  public static byte[] Build(int color){return BuildCore(color,false);}
  internal static byte[] BuildCycle(int color){return BuildCore(color,true);}
  static byte[] BuildCore(int color,bool cycle){Bin.Require(color>=0&&color<256,"Choose a background palette index (0..255).");var code=new List<byte>();Action<int> emit=v=>code.Add((byte)v);Action<int,int> word=(op,value)=>{emit(op);emit(value);emit(value>>8);};Action<int,int> branch=(op,target)=>{int p=Start+code.Count;emit(op);emit(target-p-2);emit(1);};int overlay=-1;if(cycle){code.AddRange(new byte[]{0x3d,0xa0,0xf3,0xe0,9,0,1});overlay=4;}emit(0xa8);emit(9);for(int plane=0;plane<4;plane++)word(0xf2+plane,((color&(1<<(plane*2)))!=0?255:0)|((color&(2<<(plane*2)))!=0?65280:0));int strip=Start+code.Count;emit(0xa6);emit(18);int tile=Start+code.Count;for(int plane=0;plane<4;plane++){emit(0xac);emit(8);word(0xfd,0x8000+Start+code.Count+3);emit(0xb2+plane);emit(0x39);emit(0xd9);emit(0x3c);emit(0xd9);}emit(0xe6);branch(8,tile);emit(0x29);emit(0x57);emit(0xe8);branch(8,strip);branch(5,Start+Length);if(cycle){code[overlay+1]=(byte)(code.Count-overlay-2);code.AddRange(new byte[]{0x3d,0x4c,0xa0,1,0x3d,0x4e,0xff,0x60,0xea,1});}Bin.Require(code.Count<=107,"Automap background code exceeds reserved space.");while(code.Count<Length)emit(1);byte[] data=code.ToArray();Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes(cycle?"DSTAMC01":"DSTAMB01"),0,data,107,8);data[115]=(byte)color;data[116]=1;data[117]=data[118]=0;return data;}
  public static int Read(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Unmapped automap background.");byte[] actual=Bin.Slice(b,Start,Length);if(actual.SequenceEqual(Original))return 129;if(AutomapOverlay.ClearIsOverlay(b))return b[Start+115];int color=b[Start+115];Bin.Require(actual.SequenceEqual(Build(color)),"Unsupported automap background clear code.");return color;}
  public static void Apply(Rom rom,byte[] target){int value;if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;Read(rom.Bytes);Bin.Require(value>=0&&value<=255,"Invalid automap background color.");if(AutomapOverlay.Get(rom.Project.Engine,rom.Bytes)!=0)return;byte[] data=Build(value);for(int i=0;i<data.Length;i++){if(target[Start+i]!=data[i])rom.Budget.EnginePatched++;target[Start+i]=data[i];}}
 }
}


