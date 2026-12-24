using System;
namespace DoomSNESed {
 // Persisted source policy; callers receive copies of target masks.
 public sealed class EnemyBlastPolicy {
  public const int Size=32;
  readonly int[] targets;
  public int Docile{get;private set;}public int Friends{get;private set;}
  public int[] Targets{get{return (int[])targets.Clone();}}
  public EnemyBlastPolicy(int docile,int friends,int[] masks){
   Bin.Require(docile>=0&&docile<=511&&friends>=0&&friends<=511&&(docile&friends)==0&&masks!=null&&masks.Length==9,"Invalid enemy blast policy.");
   foreach(int mask in masks)Bin.Require(mask>=0&&mask<=511,"Invalid enemy blast target mask.");
   Docile=docile;Friends=friends;targets=(int[])masks.Clone();
  }
  internal byte[] Data(){var b=new byte[Size];Bin.W16(b,0,Docile);Bin.W16(b,2,Friends);for(int i=0;i<9;i++)Bin.W16(b,4+i*2,targets[i]);return b;}
  internal static EnemyBlastPolicy Read(byte[] b,int p){
   Bin.Require(b!=null&&p>=0&&p<=b.Length-Size,"Truncated enemy blast policy.");var masks=new int[9];for(int i=0;i<9;i++)masks[i]=Bin.U16(b,p+4+i*2);
   for(int i=22;i<Size;i++)Bin.Require(b[p+i]==0,"Unknown enemy blast policy fields.");
   return new EnemyBlastPolicy(Bin.U16(b,p),Bin.U16(b,p+2),masks);
  }
 }
}
