using System;using System.ComponentModel;
namespace DoomSNESed {
 public static class ControlTurning {
  public const string Key="controls.turning.speed";
  public static readonly int[] Addresses={0x1c0952,0x1c0957,0x1c095d,0x1c0962,0x1c09a4,0x1c09b7};
  static readonly bool[] Negative={true,true,false,false,false,true};
  public static void Verify(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Controller turning mappings for relocated engines are not verified.");foreach(int p in Addresses)Bin.Require(b[p-1]==0xa0,"Unsupported controller turn immediate.");int cap=Bin.U16(b,Addresses[2]),step=Bin.U16(b,Addresses[3]),run=Bin.U16(b,Addresses[4]);Bin.Require(cap>0&&cap<=8192&&step>0&&step<=8192&&run>0&&run<=8192&&Bin.U16(b,Addresses[0])==((-cap)&65535)&&Bin.U16(b,Addresses[1])==((-step)&65535)&&Bin.U16(b,Addresses[5])==((-run)&65535),"Native turn input signs/limits are inconsistent.");}
  public static int Get(EngineSettings s,byte[] b){Verify(b);int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value:100;}
  public static void Set(EngineSettings s,byte[] b,int value){Verify(b);Bin.Require(value>=25&&value<=300,"Turning speed must be 25..300 percent.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==100)s.Values.Remove(Key);else s.Values[Key]=value;}
  public static void Apply(Rom rom,byte[] target){int value;if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;Verify(rom.Bytes);Bin.Require(value>=25&&value<=300,"Invalid controller turn speed.");for(int i=0;i<Addresses.Length;i++){int p=Addresses[i],old=Bin.U16(rom.Bytes,p),magnitude=Negative[i]?65536-old:old,scaled=Math.Min(8192,(magnitude*value+50)/100),encoded=Negative[i]?(-scaled)&65535:scaled;for(int j=0;j<2;j++){byte b=(byte)(encoded>>(8*j));if(target[p+j]!=b)rom.Budget.EnginePatched++;target[p+j]=b;}}}
 }
 public sealed class TurningProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public TurningProperties(EngineSettings s,byte[] b){settings=s;bytes=b;ControlTurning.Verify(b);}
  [Category("Controller"),DisplayName("Turning speed (%)"),Description("25..300 percent relative to the loaded ROM. Scales left/right turn acceleration and normal/running turn limits together. Does not change forward or strafe speed or host mouse sensitivity.")]
  public int Speed {get{return ControlTurning.Get(settings,bytes);}set{ControlTurning.Set(settings,bytes,value);}}
  [Category("Controller"),DisplayName("Circle strafing"),Description("Allow Left/Right turning while holding a strafe shoulder button. Turning during strafing uses the configured normal/running turn limit immediately; ordinary turning keeps native acceleration. Respects Always run and Run-button jump/crouch assignments. Reserves 560 ROM bytes, retained when disabled. Analyze checks native bank capacity.")]
  public bool CircleStrafe{get{return CircleStrafeSettings.Get(settings,bytes);}set{CircleStrafeSettings.Set(settings,bytes,value);}}
 }
}
