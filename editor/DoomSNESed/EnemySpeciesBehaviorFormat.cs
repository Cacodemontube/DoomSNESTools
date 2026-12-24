using System;
using System.Linq;
using System.Text;
namespace DoomSNESed {
 // Versioned owned species-target format. Private prototypes are not recognized.
 // Paired near/far code, target masks and hooks relocate together.
 public static class EnemySpeciesBehaviorFormat {
  public const int Size=976,Selector=512,Departure=768,Settings=960,TargetSettings=464;
  static void Range(int p){Bin.Require(((p>>16)==30||(p>>16)==31)&&(p&65535)>=16&&(p&65535)+Size<=65536,"Species behavior program must fit GSU bank5E or5F.");}
  static void Targets(int[] targets){Bin.Require(targets!=null&&targets.Length==9&&targets.All(v=>v>=0&&v<=511),"Expected nine valid enemy target masks.");}
  public static byte[] Near(int p,int ledges,int docile,int friends){
   Range(p);int next;var b=EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);
   Bin.Require(b.Skip(224).Take(16).All(v=>v==1),"Species behavior departure bridge overlaps router.");
   int departure=p+Departure;
   Buffer.BlockCopy(new byte[]{0xf0,(byte)departure,(byte)(departure>>8),0xab,(byte)(0x40+(p>>16)),0x3d,0x9b,1},0,b,224,8);
   Buffer.BlockCopy(new byte[]{0xb4,0x61,0xa6,25,0xff,0x96,0xa7,1},0,b,232,8);
   Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAI006"),0,b,240,8);
   Bin.W16(b,248,ledges|((p>>16)==30?0x8000:0));return b;
  }
  public static byte[] Build(int p,int ledges,int docile,int friends,int[] targets){
   Range(p);Targets(targets);int next;EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);
   byte[] b=Enumerable.Repeat((byte)1,Size).ToArray(),router=EnemyBehaviorProgramCode.FarTargetsCompact(p,ledges,docile,friends,next,targets);
   Buffer.BlockCopy(router,0,b,0,Selector);
   Buffer.BlockCopy(EnemyTargetCursorCode.BuildCompact(p+Selector),0,b,Selector,256);
   Buffer.BlockCopy(EnemyLedgeDepartureCode.BuildCompact(p+Departure,ledges),0,b,Departure,192);
   Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAIF06"),0,b,Settings,8);
   Bin.W16(b,Settings+8,ledges);Bin.W16(b,Settings+10,docile);Bin.W16(b,Settings+12,friends);Bin.W16(b,Settings+14,next);return b;
  }
  public static int[] TargetMasks(byte[] body,int start){return Enumerable.Range(0,9).Select(i=>Bin.U16(body,start+TargetSettings+i*2)).ToArray();}
  public static int[] Read(byte[] near,byte[] far,int p){
   Range(p);Bin.Require(near!=null&&near.Length==256&&far!=null&&far.Length==Size,"Invalid species behavior pair length.");
   int ledges=Bin.U16(near,248)&511,docile=Bin.U16(near,250),friends=Bin.U16(near,252);int[] targets=TargetMasks(far,0);
   Bin.Require(near.SequenceEqual(Near(p,ledges,docile,friends))&&far.SequenceEqual(Build(p,ledges,docile,friends,targets)),"Species behavior differs from exact paired format.");return new[]{ledges,docile,friends}.Concat(targets).ToArray();
  }
  public static void Rebase(byte[] near,byte[] far,int oldAddress,int newAddress,out byte[] newNear,out byte[] newFar){
   int[] state=Read(near,far,oldAddress);newNear=Near(newAddress,state[0],state[1],state[2]);newFar=Build(newAddress,state[0],state[1],state[2],state.Skip(3).ToArray());
  }
 }
}
