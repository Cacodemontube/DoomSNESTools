using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Per-actor movement options precede the independent sound/weapon footers.
 // Private until native ledge ownership/export and gameplay are integrated.
 public static class ActorMovementProfile {
  const int Size=16;static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTAMV01"),Sound=Encoding.ASCII.GetBytes("DSTAFU01"),Weapon=Encoding.ASCII.GetBytes("DSTAWP01");
  static int InsertAt(MarineActorProgram p){int end=p.Bytes.Length;if(end>=41&&Bin.Matches(p.Bytes,end-Size,Weapon))end-=Size;if(end>=41&&Bin.Matches(p.Bytes,end-Size,Sound))end-=Size;return end;}
  static int At(MarineActorProgram p){int end=InsertAt(p);return end>=41&&Bin.Matches(p.Bytes,end-Size,Tag)?end-Size:-1;}
  public static bool LedgeDrop(MarineActorProgram program){int p=At(program);if(p<0)return false;Bin.Require(Bin.U16(program.Bytes,p+8)==1&&Bin.U16(program.Bytes,p+10)==1&&program.Bytes.Skip(p+12).Take(4).All(b=>b==0),"Unknown actor movement metadata.");foreach(int field in program.Relocations)Bin.Require(field+1<p&&0x1f0000+Bin.U16(program.Bytes,field)<program.Address+p,"Actor state links enter movement metadata.");return true;}
  public static MarineActorProgram SetLedgeDrop(MarineActorProgram input,bool enabled){var program=input.Relocate(input.Address);int old=At(program);if(old>=0){var shortened=new byte[program.Bytes.Length-Size];Buffer.BlockCopy(program.Bytes,0,shortened,0,old);Buffer.BlockCopy(program.Bytes,old+Size,shortened,old,shortened.Length-old);program.Bytes=shortened;program.ScriptLength-=Size;}if(!enabled)return program.Relocate(program.Address);int p=InsertAt(program);Bin.Require(program.Address+program.Bytes.Length+Size<=0x200000,"Actor movement metadata exceeds bank5F.");var data=new byte[program.Bytes.Length+Size];Buffer.BlockCopy(program.Bytes,0,data,0,p);Buffer.BlockCopy(Tag,0,data,p,8);Bin.W16(data,p+8,1);Bin.W16(data,p+10,1);Buffer.BlockCopy(program.Bytes,p,data,p+Size,program.Bytes.Length-p);program.Bytes=data;program.ScriptLength+=Size;return program.Relocate(program.Address);}
 }
}
