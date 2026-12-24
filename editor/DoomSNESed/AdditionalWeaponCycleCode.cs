using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Ten-slot cycle using the six existing key bits plus two added-weapon bits
 // in PlayerKeys. Lifecycle/key-clear ownership validation remains required.
 public static class AdditionalWeaponCycleCode {
  public const int Cpu=64,Successors=128,Bits=148,Reset=176,Size=208;
  public static int[] Normalize(int[] order){Bin.Require(order!=null&&order.Length==10&&order.All(v=>v>=0&&v<10)&&order.Distinct().Count()==10,"Weapon order must contain all ten slots once.");int first=Array.IndexOf(order,0);return Enumerable.Range(0,10).Select(i=>order[(first+i)%10]).ToArray();}
  static void Address(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Additional weapon cycle helper exceeds bank 5F.");}
  public static byte[] Bridge(int p){Address(p);return new byte[]{0x24,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,0x28,0xb4,1,1};}
  public static byte[] CpuBridge(int p){Address(p);var b=Enumerable.Repeat((byte)0xea,WeaponCycleOrderCode.CpuNative.Length).ToArray();b[0]=0x20;b[1]=(byte)(p+Cpu);b[2]=(byte)((p+Cpu)>>8);return b;}
  static void Lookup(List<byte> c,int p){c.AddRange(new byte[]{0xf0,(byte)p,(byte)(p>>8),0x1e,0x52});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Additional cycle branch exceeds range.");c[p+1]=unchecked((byte)d);}
  public static byte[] ResetBridge(int p){Address(p);int target=p+Reset;return new byte[]{0x22,(byte)target,(byte)(target>>8),0x5f,0xea};}
  public static byte[] Build(int p,int[] order){Address(p);order=Normalize(order);var c=new List<byte>{0x3d,0xa1,0xec,0x3d,0xa2,0xf2,0xa0,0x5f,0x3f,0xdf};int loop=c.Count;Lookup(c,p+Successors);c.AddRange(new byte[]{0x12,0xef,0x22,0xb2});int fist=Branch(c,9);Lookup(c,p+Bits);c.AddRange(new byte[]{0xef,0xde,0x3d,0xef,0x71});int missing=Branch(c,9);Target(c,missing,loop);Target(c,fist,c.Count);c.AddRange(new byte[]{0xb2,0x90,0xa0,0x5c,0x3f,0xdf,0xf0,0x46,0x83,0xa8,0,0x3d,0x98,1});Bin.Require(c.Count<=Cpu,"Additional cycle GSU code exceeds budget.");while(c.Count<Cpu)c.Add(1);
   var cpu=new List<byte>{0xa5,0,0x48,0xaf,0xd8,1,0x70,9,0,1,0x85,0};int cpuLoop=cpu.Count;foreach(int table in new[]{Successors,Bits}){int q=p+table;cpu.AddRange(new byte[]{0xbf,(byte)q,(byte)(q>>8),0x5f});if(table==Successors)cpu.Add(0xaa);}cpu.AddRange(new byte[]{0x24,0,0xf0,0});cpu[cpu.Count-1]=unchecked((byte)(cpuLoop-cpu.Count));cpu.AddRange(new byte[]{0x68,0x85,0,0x8a,0x8d,0x12,7,0x60});Bin.Require(Cpu+cpu.Count<=Successors,"Additional cycle CPU code exceeds budget.");c.AddRange(cpu);while(c.Count<Size)c.Add(0);var bytes=c.ToArray();for(int i=0;i<10;i++){bytes[Successors+order[i]*2]=(byte)(order[(i+1)%10]*2);Bin.W16(bytes,Bits+i*2,i<8?1<<(i+8):1<<(i-2));}byte[] reset={0xe2,0x20,8,0x48,0xad,0xdf,6,0x29,0xc0,0x8d,0xdf,6,0x68,0x28,0x6b};Buffer.BlockCopy(reset,0,bytes,Reset,reset.Length);return bytes;
  }
 }
}

