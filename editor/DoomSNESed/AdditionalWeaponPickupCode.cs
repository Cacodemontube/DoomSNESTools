using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Fixed-object collection routing only. Additional object definitions, sprite
 // catalogs, allocation ownership and editor integration are separate.
 public static class AdditionalWeaponPickupCode {
  public const int Hook=0x2c02,Size=192;
  public static readonly byte[] Native={0xa0,0,0x3f,0xdf,0xb2,0x3e,0x55,0x3d,0x40,0x3e,0xa0,0xa6};
  static void Word(List<byte> c,int r,int value){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)value,(byte)(value>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Weapon pickup branch exceeds range.");c[p+1]=unchecked((byte)d);}
  static void Return(List<byte> c,int pc){Word(c,12,pc);c.AddRange(new byte[]{0xab,0,0xbc,0x3d,0x9b,1});}
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Weapon pickup helper exceeds bank 5F.");var b=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] jump={0xf0,(byte)address,(byte)(address>>8),0xac,0x5f,0x3d,0x9c,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);return b;}
  // Native message entries 0 and 1 belong to player starts and are never
  // collected as pickups. The message owner binds them to added slots 8/9.
  // Read this stable table in bank 0, so text relocation needs no code fixups.
  static void Message(List<byte> c){
   c.AddRange(new byte[]{0xa0,0,0xb0,0x3f,0xdf});Word(c,0,16);c.AddRange(new byte[]{0xb2,0x60});Word(c,14,0xadc9);c.AddRange(new byte[]{0xbe,0x1e,0x50,0xef,0xde,0x3d,0xef,0x20,0xb0});int absent=Branch(c,9);c.AddRange(new byte[]{0x3e,0xa0,0x0d});
   for(int i=0;i<2;i++){Word(c,0,97);c.AddRange(new byte[]{0xbe,0x1e,0x50,0xef,0xde,0x3d,0xef,0x3e,0xa0,(byte)(0x0e+i)});}
   Word(c,0,180);c.AddRange(new byte[]{0x3e,0xa0,0x10});Target(c,absent,c.Count);
  }
  public static byte[] Build(int firstType,int secondType,int firstAmmo=0xffff,int firstGrant=0,int firstLimit=0,int secondAmmo=0xffff,int secondGrant=0,int secondLimit=0,bool messages=false){Bin.Require(firstType>=70&&firstType<=256&&secondType>=70&&secondType<=256&&firstType!=secondType,"Additional pickup types must be distinct added objects.");foreach(var values in new[]{new[]{firstAmmo,firstGrant,firstLimit},new[]{secondAmmo,secondGrant,secondLimit}})Bin.Require(values[1]>=0&&values[1]<=127&&(values[1]==0||new[]{0x5e,0x60,0x62,0x64}.Contains(values[0])&&values[2]>=1&&values[2]<=16383),"Invalid additional weapon pickup ammo grant.");var c=new List<byte>();c.AddRange(Native);Word(c,1,firstType);c.AddRange(new byte[]{0x3f,0x61});int first=Branch(c,9);Word(c,1,secondType);c.AddRange(new byte[]{0x3f,0x61});int second=Branch(c,9);Return(c,0xac0e);Target(c,first,c.Count);c.AddRange(new byte[]{0x3e,0xa2,0x95});Word(c,3,0x40);c.AddRange(new byte[]{0xa2,16});Word(c,1,firstAmmo);Word(c,4,firstGrant);Word(c,6,firstLimit);int shared=Branch(c,5);Target(c,second,c.Count);c.AddRange(new byte[]{0x3e,0xa2,0x95});Word(c,3,0x80);c.AddRange(new byte[]{0xa2,18});Word(c,1,secondAmmo);Word(c,4,secondGrant);Word(c,6,secondLimit);Target(c,shared,c.Count);
   c.AddRange(new byte[]{0x24,0xb4});int noAmmo=Branch(c,9);c.AddRange(new byte[]{0xa0,0x47,0x3d,0x40,0xe0});int noPack=Branch(c,11);c.AddRange(new byte[]{0x26,0x56});Target(c,noPack,c.Count);c.AddRange(new byte[]{0x41,0x3f,0x66});int full=Branch(c,13);c.AddRange(new byte[]{0x54,0x3f,0x66});int fits=Branch(c,12);c.AddRange(new byte[]{0x20,0xb6});Target(c,fits,c.Count);c.Add(0x31);Target(c,noAmmo,c.Count);Target(c,full,c.Count);
   c.AddRange(new byte[]{0x3d,0xa0,0xec,0x16,0x73,0xc3,0x3e,0xa0,0xec,0x26,0xb6});int owned=Branch(c,8);c.AddRange(new byte[]{0x3e,0xa2,0xf2});Target(c,owned,c.Count);if(messages)Message(c);Return(c,0xac57);int size=messages?Size+64:Size;Bin.Require(c.Count<=size,"Weapon pickup helper exceeds budget.");while(c.Count<size)c.Add(1);return c.ToArray();
  }
 }
}


