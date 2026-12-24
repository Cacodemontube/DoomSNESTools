using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 [System.ComponentModel.TypeConverter(typeof(FriendlyEnumConverter))] public enum NativeSoundQueuePolicy {Original,PreferLouder,KeepFirst}
 public static class NativeSoundRulesCode {
  public const int Hook=0x5716,Window=38,Lookup=0xd73c,Return=0xd77a,Size=256,Queue=0x5758,QueueBytes=34,Capacity=0x5752,PlayerVolume=0x5787;
  public static readonly byte[] Native="f1 00 04 3f 61 06 5b f1 fe 00 3f 61 07 18 03 11 50 21 50 a0 59 3f df f0 5b 86 1e 51 ef de 16 3d ef f0 fc 01 11 9f".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static readonly byte[] NativeQueue="f4 1e 03 a6 00 d4 e1 0b 11 d4 3d 44 63 9e 95 0a f4 66 06 f1 26 50 24 05 ec 1e 26 b6 2e 09 03 16 b3 36".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  // R0 already holds the native max-axis distance. R4/R1 are scratch in the
  // sound ABI; preserve caller R11 in R4 until the bank0 continuation restores
  // it. No shared alignment slot, RAM state, sample table or effect ID changes.
  public static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Sound distance helper must fit native bank5e.");var b=Enumerable.Repeat((byte)1,Window).ToArray();byte[] entry={0x24,0xbb,0xf1,(byte)address,(byte)(address>>8),0xab,0x5e,0xb1,0x3d,0x9b,1},lookup={0x2b,0xb4,0xff,(byte)(Lookup&255),(byte)(Lookup>>8),1},finish={0x2b,0xb4,0x9b,1};Buffer.BlockCopy(entry,0,b,0,entry.Length);Buffer.BlockCopy(lookup,0,b,12,lookup.Length);Buffer.BlockCopy(finish,0,b,18,finish.Length);return b;}
  static void Exit(AutomapSectorPolygonCode.Code c,bool cutoff){c.Word(0,0x8000+Hook+(cutoff?18:12));c.Emit(0xab,0,0xb0,0x3d,0x9b,1);}
  public static byte[] Build(int address,int hearing,int worldVolume){Bridge(address);Bin.Require(hearing>=0&&hearing<=1024&&worldVolume>=0&&worldVolume<=255,"Invalid native hearing distance or world volume.");var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);c.Word(1,hearing);c.Emit(0xb0,0x3f,0x61);c.If(13,"cutoff");c.Word(1,254);c.Emit(0xb0,0x3f,0x61);c.If(12,"close");
   // Original inverse-distance table and full16-bit index arithmetic. GSU
   // UMULT is8-bit and would wrap at distance512, so it cannot replace these
   // additions. The native close boundary254 is independent of gain.
   c.Emit(0x20,0x03,0x11,0x50,0x21,0x50,0xa0,0x59,0x3f,0xdf);c.Word(0,0x865b);c.Emit(0x1e,0x51,0xef,0xde,0x16,0x3d,0xef);c.Word(0,worldVolume*2);c.Emit(0x11,0x9f);Exit(c,false);
   c.Mark("close");c.Word(1,worldVolume);Exit(c,false);c.Mark("cutoff");Exit(c,true);Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(used<=Size,"Native sound helper exceeds its reservation.");Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;return b;
  }
  public static byte[] QueuePolicy(NativeSoundQueuePolicy policy){Bin.Require(Enum.IsDefined(typeof(NativeSoundQueuePolicy),policy),"Choose an available sound queue policy.");if(policy==NativeSoundQueuePolicy.Original)return(byte[])NativeQueue.Clone();if(policy==NativeSoundQueuePolicy.KeepFirst){var b=(byte[])NativeQueue.Clone();b[0]=0xff;b[1]=(byte)(Return&255);b[2]=(byte)(Return>>8);b[3]=1;return b;}
   // Strict unsigned low-byte comparison. Keep the oldest on equal volume;
   // replace the quietest only when the incoming sound is louder. Every
   // entry retains its original effect ID and stored playback volume.
   var c=new List<byte>{0xf4,0x1e,3,0xb3,0x16,0x9e,0xae,0};int loop=c.Count;c.AddRange(new byte[]{0xd4,0xe1,0x0b,0,0xd4,0x3d,0x44,0x3f,0x66,0x0d,0,1,0x26,0xb0,0x2e,0xb4,5,0,1});int end=c.Count;c.AddRange(new byte[]{0x24,0xbe,9,0,0xb3,0x34});c[loop+3]=(byte)(end-loop-4);c[loop+10]=unchecked((byte)(loop-(loop+11)));c[loop+17]=unchecked((byte)(loop-(loop+18)));c[end+3]=(byte)(Return-(0x8000+Queue+end+4));Bin.Require(c.Count<=QueueBytes,"Native queue policy exceeds its original code window.");while(c.Count<QueueBytes)c.Add(1);return c.ToArray();
  }
 }
}
