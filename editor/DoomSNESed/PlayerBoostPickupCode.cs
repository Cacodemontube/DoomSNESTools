using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development accepted-pickup wrapper, before native item removal. Not wired
 // into exported ROMs yet. Replaces the configured effect and refreshes its
 // duration; factor0 leaves that effect alone. Uses the original MVType value,
 // including soldier-drop6 -> Clip28. Only runs after native acceptance.
 public static class PlayerBoostPickupCode {
  public const int Size=512,Table=320;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Boost pickup branch exceeds range.");c[p+1]=(byte)d;}
  static void Get(List<byte> c,int into){c.AddRange(new byte[]{0xef,0xde,0x3d,0xef,0xde,(byte)(0x20+into),0xb0});}
  static void Native(List<byte> c,int pc){c.AddRange(new byte[]{0xa0,0,0x3f,0xdf});Word(c,0,pc);c.AddRange(new byte[]{0xab,0,0x3d,0x9b,1});}
  static int FinishWhen(List<byte> c,int condition){int pass=Branch(c,condition==7?6:7);int word=c.Count;Word(c,12,0);c.AddRange(new byte[]{0x9c,1});Target(c,pass,c.Count);return word;}
  static void Row(List<byte> c,int p){c.AddRange(new byte[]{0x3d,0xa0,0xa6,0xa1,6,0x3f,0x61});int placed=Branch(c,8);c.AddRange(new byte[]{0xa0,28});Target(c,placed,c.Count);c.AddRange(new byte[]{0xa1,27,0x61,0x50,0x50,0x50});Word(c,1,p+Table);c.AddRange(new byte[]{0x1e,0x51});}
  public static byte[] Build(int p,int storage,int[,] rows,int attractionContinuation=0){
   Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000&&storage>=0x1e0010&&storage+PlayerBoostStorageCode.Size<=0x1f0000,"Boost pickup code must fit bank5e.");
   PlayerBoostConfig.Validate(rows);
   Bin.Require(attractionContinuation==0||attractionContinuation>=0x1e0010&&attractionContinuation+PickupMagnetCollectCode.Size<=0x1f0000,"Invalid attraction continuation.");
   var c=new List<byte>{0x3d,0xa0,0xa6,0xa1,6,0x3f,0x61};int soldier=Branch(c,9);c.AddRange(new byte[]{0xa1,27,0x3f,0x61});int low=FinishWhen(c,7);c.AddRange(new byte[]{0xa1,49,0x3f,0x61});int high=FinishWhen(c,6);Target(c,soldier,c.Count);
   c.AddRange(new byte[]{0xa0,0x5e,0x3f,0xdf});Row(c,p);Get(c,3);c.AddRange(new byte[]{0x20,0xb3});int damage=Branch(c,8);c.AddRange(new byte[]{0xde,0xde});Get(c,3);c.AddRange(new byte[]{0x20,0xb3});int none=Branch(c,9);Target(c,damage,c.Count);
   int returnWord=c.Count;Word(c,11,0);Word(c,12,storage);c.AddRange(new byte[]{0x9c,1});
   c[returnWord+1]=(byte)(p+c.Count);c[returnWord+2]=(byte)((p+c.Count)>>8);
   c.AddRange(new byte[]{0x20,0xb6});int noSpace=Branch(c,9);Row(c,p);
   for(int effect=0;effect<2;effect++){Get(c,3);Get(c,4);c.AddRange(new byte[]{0x20,0xb3});int absent=Branch(c,9);c.AddRange(new byte[]{0xa0,(byte)(effect==0?6:10),0xb6,0x11,0x50,0xb3,0x31,0xd1,0xd1,0xb4,0x31});Target(c,absent,c.Count);}
   int finish=c.Count;foreach(int b in new[]{none,noSpace})Target(c,b,finish);foreach(int word in new[]{low,high}){c[word+1]=(byte)(p+finish);c[word+2]=(byte)((p+finish)>>8);}
   if(attractionContinuation!=0){Word(c,12,attractionContinuation);c.AddRange(new byte[]{0x9c,1});}else{
    for(int i=0;i<17;i++)c.Add(PickupMagnetCollectCode.Native[i]);int fixedBranch=c.Count-3;
    for(int i=17;i<23;i++)c.Add(PickupMagnetCollectCode.Native[i]);Native(c,0xab08);Target(c,fixedBranch,c.Count);Native(c,0xac79);
   }
   Bin.Require(c.Count<=Table,"Boost pickup wrapper exceeds table ("+c.Count+").");while(c.Count<Size)c.Add(1);byte[] result=c.ToArray();for(int r=0;r<22;r++)for(int f=0;f<4;f++)Bin.W16(result,Table+r*8+f*2,rows[r,f]);return result;
  }
 }
}
