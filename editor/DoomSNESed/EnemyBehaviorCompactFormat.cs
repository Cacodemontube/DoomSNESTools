using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Compact owned successor in GSU bank5E/5F. Retains executable instructions
 // while reducing per-section NOP reservations. Near ledge bit15 records5E.
 public static class EnemyBehaviorCompactFormat {
  public const int Size=752,Departure=544,Settings=736;
  static void Range(int p){Bin.Require(((p>>16)==30||(p>>16)==31)&&(p&65535)>=16&&(p&65535)+Size<=65536,"Compact enemy program must fit bank5E or5F.");}
  public static byte[] Near(int p,int ledges,int docile,int friends){
   Range(p);int next;var b=EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);Bin.Require(b.Skip(224).Take(16).All(v=>v==1),"Compact router overlaps departure bridge.");int departure=p+Departure;Buffer.BlockCopy(new byte[]{0xf0,(byte)departure,(byte)(departure>>8),0xab,(byte)(0x40+(p>>16)),0x3d,0x9b,1},0,b,224,8);Buffer.BlockCopy(new byte[]{0xb4,0x61,0xa6,25,0xff,0x96,0xa7,1},0,b,232,8);Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAI005"),0,b,240,8);Bin.W16(b,248,ledges|((p>>16)==30?0x8000:0));return b;
  }
  public static byte[] Build(int p,int ledges,int docile,int friends){
   Range(p);int next;EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);var b=Enumerable.Repeat((byte)1,Size).ToArray();var router=EnemyBehaviorProgramCode.FarCompact(p,ledges,docile,friends,next);var departure=EnemyLedgeDepartureCode.BuildCompact(p+Departure,ledges);Buffer.BlockCopy(router,0,b,0,router.Length);Buffer.BlockCopy(departure,0,b,Departure,departure.Length);Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAIF05"),0,b,Settings,8);Bin.W16(b,Settings+8,ledges);Bin.W16(b,Settings+10,docile);Bin.W16(b,Settings+12,friends);Bin.W16(b,Settings+14,next);return b;
  }
  public static int[] Read(byte[] near,byte[] far,int p){Range(p);Bin.Require(near!=null&&near.Length==256&&far!=null&&far.Length==Size,"Invalid compact pair length.");int ledges=Bin.U16(near,248)&511,docile=Bin.U16(near,250),friends=Bin.U16(near,252);Bin.Require(near.SequenceEqual(Near(p,ledges,docile,friends))&&far.SequenceEqual(Build(p,ledges,docile,friends)),"Compact behavior differs from exact paired format.");return new[]{ledges,docile,friends};}
  public static void Rebase(byte[] near,byte[] far,int oldAddress,int newAddress,out byte[] newNear,out byte[] newFar){var masks=Read(near,far,oldAddress);newNear=Near(newAddress,masks[0],masks[1],masks[2]);newFar=Build(newAddress,masks[0],masks[1],masks[2]);}
  public static byte[] InstallPrivate(byte[] source,int p,int ledges,int docile,int friends){
   Range(p);EnemyLedges.Verify(source);EnemyBehaviorFormat.VerifyContexts(source);Bin.Require(source[EnemyEngine.MovementBankOperand]==0x5f&&EngineStorage.Owned(source).Any(b=>b.Kind==EngineStorage.MovementKind&&b.Pointers.Length==9)&&Bin.Matches(source,EnemyLedgeDepartureCode.StepHook,new byte[]{0xb4,0x61,0xa6,25})&&source.Skip(p).Take(Size).Count()==Size&&source.Skip(p).Take(Size).All(v=>v==255),"Compact private destination/context differs.");var near=Near(p,ledges,docile,friends);var far=Build(p,ledges,docile,friends);Read(near,far,p);var result=(byte[])source.Clone();Buffer.BlockCopy(near,0,result,EnemyLedges.Start,256);Buffer.BlockCopy(far,0,result,p,Size);foreach(var h in EnemyBehaviorFormat.Hooks())Buffer.BlockCopy(h.Value,0,result,h.Key,h.Value.Length);WadConverter.Checksum(result);return result;
  }
 }
}
