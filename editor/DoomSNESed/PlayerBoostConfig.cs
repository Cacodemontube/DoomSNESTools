using System;
namespace DoomSNESed {
 // Shared development schema for the pickup program and eventual project/UI
 // integration. A zero factor leaves an existing effect alone; it does not
 // cancel it. Enabled effects replace their factor and refresh their duration.
 public sealed class PlayerBoostConfig {
  public const int PickupCount=22,FieldCount=4,LevelLong=65535;
  readonly int[,] rows;
  public PlayerBoostConfig(){rows=new int[PickupCount,FieldCount];}
  public PlayerBoostConfig(int[,] values){Validate(values);rows=(int[,])values.Clone();}
  static int Row(int type){Bin.Require(type>=27&&type<=48,"Unknown boost pickup type.");return type-27;}
  static int Field(int effect){Bin.Require(effect==0||effect==1,"Unknown boost effect.");return effect*2;}
  static void Check(int factor,int timer){Bin.Require((factor==0||factor>=2&&factor<=4)&&(factor==0?timer==0:timer>=1&&timer<=32767||timer==LevelLong),"Boost requires no change (0/0), or a 2x/3x/4x factor with 1..32767 fields or a level-long duration.");}
  public static void Validate(int[,] values){Bin.Require(values!=null&&values.GetLength(0)==PickupCount&&values.GetLength(1)==FieldCount,"Boost pickup table requires 22 rows and 4 fields.");for(int r=0;r<PickupCount;r++)for(int e=0;e<2;e++)Check(values[r,e*2],values[r,e*2+1]);}
  public void Set(int type,int effect,int factor,int timer){int r=Row(type),f=Field(effect);Check(factor,timer);rows[r,f]=factor;rows[r,f+1]=timer;}
  public int Factor(int type,int effect){return rows[Row(type),Field(effect)];}
  public int Duration(int type,int effect){return rows[Row(type),Field(effect)+1];}
  public bool Enabled{get{for(int r=0;r<PickupCount;r++)if(rows[r,0]!=0||rows[r,2]!=0)return true;return false;}}
  public int[,] Snapshot(){return (int[,])rows.Clone();}
  public static int SecondsToFields(double seconds){Bin.Require(!double.IsNaN(seconds)&&!double.IsInfinity(seconds)&&seconds>0&&seconds<=32767.0/60,"Boost duration must be greater than zero and at most 546.1167 seconds.");int fields=(int)Math.Round(seconds*60,MidpointRounding.AwayFromZero);Bin.Require(fields>=1,"Boost duration must be at least half a native field.");return fields;}
  public static PlayerBoostConfig Read(byte[] data,int table){Bin.Require(data!=null&&table>=0&&table<=data.Length-PickupCount*FieldCount*2,"Truncated boost pickup table.");var values=new int[PickupCount,FieldCount];for(int r=0;r<PickupCount;r++)for(int f=0;f<FieldCount;f++)values[r,f]=Bin.U16(data,table+r*8+f*2);return new PlayerBoostConfig(values);}
 }
}
