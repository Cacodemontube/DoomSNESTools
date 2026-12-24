using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Address-independent state data for an additional weapon. Executable callbacks
 // remain in native bank 0; installing this data requires a bank-aware dispatcher.
 public sealed class NativeWeaponState {
  public int Callback,Ticks,Image,Next;
 }
 public sealed class NativeWeaponProgram {
  static readonly int[] NativeCallbacks={0x8605,0x8637,0x8658,0x865e,0x8679,0x86b1,0x8752,0x875d,0x8762,0x8a07,0x8a1b,0x8a3f,0x8bb9,0x8bd1,0x8be0,0x8bf0,0x8c11,0x8c01,0x8a2f};
  static readonly int[] ImageCounts={4,3,6,4,3,6,4,3};
  public int Template,Ammo;public int[] Roots;public NativeWeaponState[] States;
  public static NativeWeaponProgram Capture(byte[] source,WeaponDefinition weapon){
   WeaponEngine.Verify(source,weapon);int table=0x764+weapon.Index*10;
   var addresses=new List<int>();var roots=new int[4];
   for(int i=0;i<4;i++){int p=Bin.U16(source,table+i*2)&0x7fff;roots[i]=p;if(!addresses.Contains(p))addresses.Add(p);}
   for(int i=0;i<addresses.Count;i++){int p=addresses[i];Bin.Require(p>=0x7b4&&p+6<=0x916&&addresses.Count<=64,"Weapon state escapes the verified native table.");int next=Bin.U16(source,p+4)&0x7fff;if(!addresses.Contains(next))addresses.Add(next);}
   var result=new NativeWeaponProgram{Template=weapon.Index,Ammo=Bin.U16(source,table+8),Roots=roots.Select(p=>addresses.IndexOf(p)).ToArray(),States=addresses.Select(p=>new NativeWeaponState{Callback=Bin.U16(source,p),Ticks=source[p+2],Image=source[p+3],Next=addresses.IndexOf(Bin.U16(source,p+4)&0x7fff)}).ToArray()};result.Build(0x1f0010);return result;
  }
  public static NativeWeaponProgram Read(byte[] data,int offset,int length,int address,int template){
   Bin.Require(data!=null&&offset>=0&&length>=34&&offset<=data.Length-length&&(length-10)%6==0,"Invalid additional weapon data allocation.");int count=(length-10)/6;
   Bin.Require(count<=64&&address>=0x1f0000&&address<=0x200000-length,"Additional weapon allocation escapes bank 5F.");
   Func<int,int> index=word=>{int delta=(word&65535)-((address+10)&65535);Bin.Require(delta>=0&&delta%6==0&&delta/6<count,"Weapon state pointer escapes ownership.");return delta/6;};
   var result=new NativeWeaponProgram{Template=template,Ammo=Bin.U16(data,offset+8),Roots=Enumerable.Range(0,4).Select(i=>index(Bin.U16(data,offset+i*2))).ToArray(),States=new NativeWeaponState[count]};
   for(int i=0;i<count;i++){int p=offset+10+i*6;result.States[i]=new NativeWeaponState{Callback=Bin.U16(data,p),Ticks=data[p+2],Image=data[p+3],Next=index(Bin.U16(data,p+4))};}
   Bin.Require(Bin.Matches(data,offset,result.Build(address)),"Additional weapon data differs from canonical state graph.");return result;
  }
  public byte[] Build(int address){
   Bin.Require(Template>=0&&Template<8&&Roots!=null&&Roots.Length==4&&States!=null&&States.Length>=4&&States.Length<=64,"Invalid additional weapon state graph.");
   Bin.Require(address>=0x1f0000&&address<=0x200000-(10+States.Length*6),"Weapon state data must fit native bank 5F.");
   Bin.Require(Ammo==0xffff||Ammo==0x5e||Ammo==0x60||Ammo==0x62||Ammo==0x64,"Unknown weapon ammo address.");
   var data=new byte[10+States.Length*6];for(int i=0;i<4;i++){Bin.Require(Roots[i]>=0&&Roots[i]<States.Length,"Weapon state root is unavailable.");Bin.W16(data,i*2,address+10+Roots[i]*6);}Bin.W16(data,8,Ammo);
   for(int i=0;i<States.Length;i++){var s=States[i];Bin.Require(s!=null&&NativeCallbacks.Contains(s.Callback)&&s.Ticks>=1&&s.Ticks<=127&&s.Image>=0&&s.Image<ImageCounts[Template]*4&&(s.Image&3)==0&&s.Next>=0&&s.Next<States.Length,"Invalid weapon state record.");int p=10+i*6;Bin.W16(data,p,s.Callback);data[p+2]=(byte)s.Ticks;data[p+3]=(byte)s.Image;Bin.W16(data,p+4,address+10+s.Next*6);}
   return data;
  }
 }
}
