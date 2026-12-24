using System;
using System.Collections.Generic;
using System.Linq;
namespace DoomSNESed {
 // Shared gameplay/pause-menu cycle. UI and whole-game verification remain;
 // rlplayer2.a _RLP17200, retail USA $833c.
 public static class WeaponCycleOrderCode {
  public const int Hook=0x33c,CpuHook=0x1fa7e4,Cpu=48,Size=128,Successors=96,Bits=112;
  public static readonly byte[] Native={0xd2,0xd2,0x22,0x3e,0x7f,9,5,4,0x14,0x71,9,0xf4,0xb2,0x90};
  public static readonly byte[] CpuNative={0xe8,0xe8,0xbf,0x3b,0x0b,0x5c,0x24,0,0xf0,0xf6,0x8a,0x29,15,0,0x8d,0x12,7};
  public static int[] Normalize(int[] order){
   Bin.Require(order!=null&&order.Length==8&&order.All(v=>v>=0&&v<8)&&order.Distinct().Count()==8,"Weapon order must contain each of the eight weapons exactly once.");
   int first=Array.IndexOf(order,0);return Enumerable.Range(0,8).Select(i=>order[(first+i)%8]).ToArray();
  }
  static void Address(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Weapon cycle helper must fit bank5f.");}
  public static byte[] Bridge(int p){Address(p);return new byte[]{0x24,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,0x28,0xb4,1,1};}
  public static byte[] CpuBridge(int p){Address(p);var b=Enumerable.Repeat((byte)0xea,CpuNative.Length).ToArray();b[0]=0x20;b[1]=(byte)(p+Cpu);b[2]=(byte)((p+Cpu)>>8);return b;}
  static int Branch(List<byte> c){int p=c.Count;c.AddRange(new byte[]{9,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int delta=target-p-2;Bin.Require(delta>=-128&&delta<=127,"Weapon cycle branch exceeds range.");c[p+1]=(byte)delta;}
  static void Lookup(List<byte> c,int p){c.AddRange(new byte[]{0xf0,(byte)p,(byte)(p>>8),0x1e,0x52});}
  public static byte[] Build(int p,int[] order){
   Address(p);order=Normalize(order);
   // R1 retains ownership, R2 selected weapon, R4 temporarily saves R8.
   // ROM reads preserve the LMS RAM address used by the native SBK store.
   var c=new List<byte>{0xa0,0x5f,0x3f,0xdf};int loop=c.Count;
   Lookup(c,p+Successors);c.AddRange(new byte[]{0x12,0xef,0x22,0x3e,0x7f});int fist=Branch(c);
   Lookup(c,p+Bits);c.AddRange(new byte[]{0xef,0x71});int missing=Branch(c);Target(c,missing,loop);Target(c,fist,c.Count);
   c.AddRange(new byte[]{0xb2,0x90,0xa0,0x5c,0x3f,0xdf,0xf0,(byte)((Hook+10)&255),(byte)(((Hook+10)|0x8000)>>8),0xa8,0,0x3d,0x98,1});
   Bin.Require(c.Count<=Cpu,"Weapon cycle helper exceeds GSU code area.");while(c.Count<Cpu)c.Add(1);
   // Pause-menu weapon shortcut uses the same cycle. Temporarily include Fist
   // for the same bounded fallback as the GSU path; restore native Temp/stack.
   var cpu=new List<byte>{0xa5,0,0x48,9,1,0,0x85,0};int cpuLoop=cpu.Count;
   foreach(int table in new[]{Successors,Bits}){int q=p+table;cpu.AddRange(new byte[]{0xbf,(byte)q,(byte)(q>>8),0x5f});if(table==Successors)cpu.Add(0xaa);}
   cpu.AddRange(new byte[]{0x24,0,0xf0,0});cpu[cpu.Count-1]=(byte)(cpuLoop-cpu.Count);
   cpu.AddRange(new byte[]{0x68,0x85,0,0x8a,0x8d,0x12,7,0x60});
   Bin.Require(Cpu+cpu.Count<=Successors,"Weapon cycle CPU helper exceeds code area.");c.AddRange(cpu);while(c.Count<Successors)c.Add(0xea);while(c.Count<Size)c.Add(1);
   var bytes=c.ToArray();for(int i=0;i<16;i++){bytes[Successors+i]=0;bytes[Bits+i]=(byte)((i&1)==0?1<<(i/2):0);}
   for(int i=0;i<8;i++)bytes[Successors+order[i]*2]=(byte)(order[(i+1)%8]*2);
   return bytes;
  }
  public static int[] Read(byte[] bytes,int p){
   Address(p);return ReadPayload(bytes,p,p);
  }
  public static int PayloadAddress(byte[] bytes,int offset){Bin.Require(offset>=0&&offset+Size<=bytes.Length,"Partial weapon cycle helper.");int p=0x1f0000+Bin.U16(bytes,offset+5)-Successors;Address(p);return p;}
  public static int[] ReadPayload(byte[] bytes,int offset,int p){
   Address(p);Bin.Require(offset>=0&&offset+Size<=bytes.Length,"Partial weapon cycle helper.");var order=new int[8];int current=0;
   for(int i=0;i<8;i++){Bin.Require(current>=0&&current<16&&(current&1)==0&&!order.Take(i).Contains(current/2),"Invalid weapon cycle successor chain.");order[i]=current/2;current=bytes[offset+Successors+current];}
   Bin.Require(current==0&&Bin.Matches(bytes,offset,Build(p,order)),"Unknown weapon cycle helper.");return order;
  }
 }
}
