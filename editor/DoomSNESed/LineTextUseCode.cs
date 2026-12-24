using System;using System.Linq;
namespace DoomSNESed {
 // Separate retail Use dispatcher. Keep the legacy walk generators byte
 // identical so projects/ROMs from the previous release remain readable.
 public static class LineTextUseCode {
  public const int Hook=0x3655,Replay=0xb661,Resume=0xb566,DispatchSize=64;
  public static readonly byte[] Native={0xef,0xde,0x14,0x3d,0xef,0x3e,0xa4,0xb0,0xa0,0,0x3f,0xdf,0xf1,0x6f,0xb6,0xb4,0x9e,0x50,0x1e,0x51,0xef,0xde,0x1f,0x3d,0xef,1};
  static int Unique(byte[] data,byte[] pattern){var matches=Enumerable.Range(0,data.Length-pattern.Length+1).Where(p=>Bin.Matches(data,p,pattern)).ToArray();Bin.Require(matches.Length==1,"Text-use template no longer has a unique native continuation.");return matches[0];}
  public static byte[] Bridge(int address){var data=LineTextTriggerBridge.HookCode(address);data[2]=data[14]=data[17]=0xb0;return data;}
  public static byte[] Dispatch(int address,int entry){byte[] data=LineTextTriggerBridge.Dispatch(address,LineTextDocument.Action,entry);int table=Unique(data,new byte[]{0xf1,3,0xad}),ret=Unique(data,new byte[]{0xf0,0xe5,0xab});Bin.W16(data,table+1,0xb66f);Bin.W16(data,ret+1,Replay);return data;}
  public static byte[] State(int address,int records,int count,bool enabled){
   byte[] data=LineTextTriggerStateCode.Build(address,records,count,enabled);
   if(enabled&&count>0){Bin.Require(Bin.Matches(data,0,new byte[]{0x3d,0xa0,0x8e,0x3d,0xa1,0xc6,0xb0,0x3f,0x61,8}),"Native player guard changed.");Buffer.BlockCopy(data,12,data,0,data.Length-12);for(int i=data.Length-12;i<data.Length;i++)data[i]=1;}
   int packed=Unique(data,new byte[]{0x3e,0xa4,0xa6}),ret=Unique(data,new byte[]{0xf0,8,0xab});data[packed+2]=0xb0;Bin.W16(data,ret+1,Resume);return data;
  }
 }
}
