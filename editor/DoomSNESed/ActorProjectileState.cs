using System;using System.Linq;
namespace DoomSNESed {
 public static class ActorProjectileState {
  public static int[] FromSource(byte[] source){var owned=ActorProjectileOwnedFormat.Find(source);var choices=new int[256,4];if(owned!=null)choices=ActorProjectileOwnedFormat.Read(owned.Data,owned.InitialAddress+16);else{var original=EnemyProjectileQueueSettings.Original(source);for(int e=0;e<9;e++)for(int c=0;c<4;c++)choices[e+6,c]=original[e,c];}return choices.Cast<int>().ToArray();}
  public static void Validate(int[] values){Bin.Require(values!=null&&values.Length==1024&&values.Select((v,i)=>ActorProjectileQueueCode.Supported(i/4,v)).All(v=>v),"Expected256 actor projectile rows with4valid native carriers.");}
  public static int[,] Matrix(int[] values){Validate(values);var result=new int[256,4];for(int type=0;type<256;type++)for(int c=0;c<4;c++)result[type,c]=values[type*4+c];return result;}
  public static int[] Remove(int[] values,int type){Validate(values);Bin.Require(type>=70&&type<256,"Choose an added actor type to remove.");var result=new int[1024];for(int actor=0;actor<256;actor++)if(actor!=type)Array.Copy(values,actor*4,result,(actor>type?actor-1:actor)*4,4);return result;}
 }
}
