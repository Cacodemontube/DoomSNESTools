using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Refresh native sway after wdUse state handling and
 // before sprite positioning. Other states retain their original offsets.
 // R5/R7 are dead here: _RLDoSectors reloads FPSRatio/FPSCount before use.
 // R8/R14 are also replaced by the following native sector-task dispatcher.
 public static class WeaponFireBobCode {
  public const int Hook=0x554,Size=128;
  public static readonly byte[] Native={0x3d,0xa1,0x2c,0xa0,0x7f,0x51,0x3d,0xa1,0x2d,0x3e,0xa0,0xf0};
  static readonly byte[] sway={0x3d,0xa0,0xfc,0xa1,0x3f,0x71,0xa1,0x20,0x11,0x3d,0x81,0xa0,0x4a,0x3f,0xdf,0xf0,0xd1,0xe6,0x1e,0x51,0x3d,0xa6,0x1a,0xef,0xde,0xf4,0xff,3,0x21,0x74,0xf4,0xd1,0xe4,0x3d,0xef,0xb4,0x1e,0x51,0x11,0x9f,0xef,0xde,0x3e,0xa1,0x2c,0x3d,0xef,0x11,0x9f,0x3e,0xa1,0x2d,0xa0,0,0x3f,0xdf};
  public static byte[] NativeSway(int cycle){return NativeSway(cycle,false);}
  public static byte[] NativeSway(int cycle,bool inverted){Bin.Require(Enum.IsDefined(typeof(WeaponBobCycle),cycle),"Invalid firing bob cycle.");var body=(byte[])sway.Clone();body[4]=(byte)(cycle-1);body[7]=(byte)(2048/cycle);body[32]=(byte)(inverted?0xe8:0xe4);return body;}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1f0010&&p+64<=0x200000,"Firing bob helper must fit bank5f.");return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,1,1,1,1};}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  public static byte[] Build(bool enabled,int cycle){return Build(enabled,cycle,false);}
  public static byte[] Build(bool enabled,int cycle,bool inverted){
   Bin.Require(Enum.IsDefined(typeof(WeaponBobCycle),cycle),"Invalid firing bob cycle.");var c=new List<byte>{0xa0,(byte)(enabled?1:0),0x20,0xb0};int disabled=Branch(c,9);
   c.AddRange(new byte[]{0x3d,0xa0,0x29,0xa1,6,0x3f,0x61});int notFiring=Branch(c,8);
   c.AddRange(new byte[]{0x25,0xb4,0x27,0xb6});c.AddRange(NativeSway(cycle,inverted));c.AddRange(new byte[]{0x24,0xb5,0x26,0xb7});
   foreach(int p in new[]{disabled,notFiring}){int delta=c.Count-p-2;Bin.Require(delta>=-128&&delta<=127,"Firing bob branch exceeds range.");c[p+1]=(byte)delta;}
   c.AddRange(Native);c.AddRange(new byte[]{0xf0,0x60,0x85,0xa8,0,0x3d,0x98,1});Bin.Require(c.Count<=124,"Firing bob helper exceeds allocation.");while(c.Count<Size)c.Add(1);var bytes=c.ToArray();Bin.W16(bytes,124,(enabled?1:0)|(inverted?2:0));Bin.W16(bytes,126,cycle);return bytes;
  }
  static byte[] BuildLegacyProfile(bool enabled,int cycle,bool inverted,int axes,int length){
   Bin.Require(Enum.IsDefined(typeof(WeaponBobCycle),cycle)&&axes>=1&&axes<=3&&(length==128||!enabled&&length==64),"Invalid movement-bob profile.");
   var c=new List<byte>{0x3d,0xa0,0x29,0xa1,4,0x3f,0x61};int ready=Branch(c,9);var done=new List<int>();
   if(enabled){c.AddRange(new byte[]{0xa1,6,0x3f,0x61});done.Add(Branch(c,8));c.AddRange(new byte[]{0x25,0xb4,0x27,0xb6});c.AddRange(NativeSway(cycle,inverted));c.AddRange(new byte[]{0x24,0xb5,0x26,0xb7});}
   else done.Add(Branch(c,5));
   c[ready+1]=(byte)(c.Count-ready-2);
   if(inverted&&(axes&2)!=0)c.AddRange(new byte[]{0x3d,0xa0,0x1a,0xd0,3,0x3d,0xa1,0x2d,0x21,0x50,0x3e,0xa1,0x2d});
   if((axes&1)==0)c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0x2c});
   if((axes&2)==0)c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0x2d});
   foreach(int p in done){int delta=c.Count-p-2;Bin.Require(delta>=-128&&delta<=127,"Movement-bob branch exceeds range.");c[p+1]=(byte)delta;}
   c.AddRange(Native);c.AddRange(new byte[]{0xf0,0x60,0x85,0xa8,0,0x3d,0x98,1});Bin.Require(c.Count<=length-4,"Movement-bob helper exceeds allocation.");while(c.Count<length)c.Add(1);var bytes=c.ToArray();Bin.W16(bytes,length-4,(enabled?1:0)|(inverted?2:0)|4|(axes<<3));Bin.W16(bytes,length-2,cycle);return bytes;
  }
  public static byte[] BuildProfile(bool enabled,int cycle,bool inverted,int axes,int length){return BuildProfileCore(enabled,cycle,inverted,axes,length,false);}
  public static byte[] BuildBankProfile(bool enabled,int cycle,bool inverted,int axes,int length){return BuildProfileCore(enabled,cycle,inverted,axes,length,true);}
  static byte[] BuildProfileCore(bool enabled,int cycle,bool inverted,int axes,int length,bool bankAware){
   Bin.Require(Enum.IsDefined(typeof(WeaponBobCycle),cycle)&&axes>=1&&axes<=3&&(length==(bankAware?176:160)||!enabled&&length==(bankAware?112:96)),"Invalid movement-bob profile.");
   var c=new List<byte>{0x3d,0xa0,0x29,0xa1,4,0x3f,0x61};var ready=new List<int>{Branch(c,9)};var done=new List<int>();
   c.AddRange(new byte[]{0xa1,6,0x3f,0x61});done.Add(Branch(c,8));
   // Native use animations link back to wdReady without resetting WeaponState.
   // Read the current animation callback before deciding this is still firing.
   // ROMB does not invalidate the GSU prefetched ROM byte: select its
   // bank before loading R14, so the callback fetch uses the new bank.
   if(bankAware)c.AddRange(new byte[]{0x3d,0xa0,0xee,0xa1,16,0x3f,0x61,0x0a,6,1,0xa0,0,5,3,1,0xa0,0x5f,0x3f,0xdf,0x3d,0xae,0x2a});else c.AddRange(new byte[]{0x3d,0xae,0x2a,0xa0,0,0x3f,0xdf});c.AddRange(new byte[]{0xef,0xde,0x3d,0xef,0xf1,0x79,0x86,0x3f,0x61});ready.Add(Branch(c,9));
   c.AddRange(new byte[]{0xf1,0x5e,0x86,0x3f,0x61});ready.Add(Branch(c,9));
   if(enabled){c.AddRange(new byte[]{0x25,0xb4,0x27,0xb6});c.AddRange(NativeSway(cycle,inverted));c.AddRange(new byte[]{0x24,0xb5,0x26,0xb7});}
   else done.Add(Branch(c,5));
   foreach(int p in ready)c[p+1]=(byte)(c.Count-p-2);
   if(inverted&&(axes&2)!=0)c.AddRange(new byte[]{0x3d,0xa0,0x1a,0xd0,3,0x3d,0xa1,0x2d,0x21,0x50,0x3e,0xa1,0x2d});
   if((axes&1)==0)c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0x2c});
   if((axes&2)==0)c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0x2d});
   foreach(int p in done){int delta=c.Count-p-2;Bin.Require(delta>=-128&&delta<=127,"Movement-bob branch exceeds range.");c[p+1]=(byte)delta;}
   foreach(int p in ready)Bin.Require(c[p+1]<128,"Movement-bob ready branch exceeds range.");
   if(bankAware)c.AddRange(new byte[]{0xa0,0,0x3f,0xdf});
   c.AddRange(Native);c.AddRange(new byte[]{0xf0,0x60,0x85,0xa8,0,0x3d,0x98,1});Bin.Require(c.Count<=length-4,"Movement-bob helper exceeds allocation.");while(c.Count<length)c.Add(1);var bytes=c.ToArray();Bin.W16(bytes,length-4,(enabled?1:0)|(inverted?2:0)|36|(bankAware?64:0)|(axes<<3));Bin.W16(bytes,length-2,cycle);return bytes;
  }
  public static int[] ReadConfig(byte[] bytes,int p){
   Bin.Require(p>=0x1f0010&&p+64<=0x200000&&p+64<=bytes.Length,"Firing bob payload outside bank.");
   foreach(int length in new[]{64,96,112,128,160,176}){if(p+length>Math.Min(bytes.Length,0x200000))continue;int flags=Bin.U16(bytes,p+length-4),cycle=Bin.U16(bytes,p+length-2);if(!Enum.IsDefined(typeof(WeaponBobCycle),cycle))continue;
    bool profile=(flags&4)!=0;int axes=profile?(flags>>3)&3:3;
    if(profile&&(flags&~127)==0&&(flags&96)==96&&axes>=1&&(length==176||length==112&&(flags&1)==0)&&Bin.Matches(bytes,p,BuildBankProfile((flags&1)!=0,cycle,(flags&2)!=0,axes,length)))return new[]{flags&1,cycle,(flags>>1)&1,axes,3,length};
    if(profile&&(flags&~63)==0&&(flags&32)!=0&&axes>=1&&(length==160||length==96&&(flags&1)==0)&&Bin.Matches(bytes,p,BuildProfile((flags&1)!=0,cycle,(flags&2)!=0,axes,length)))return new[]{flags&1,cycle,(flags>>1)&1,axes,2,length};
    if(profile&&(flags&~31)==0&&axes>=1&&(length==128||length==64&&(flags&1)==0)&&Bin.Matches(bytes,p,BuildLegacyProfile((flags&1)!=0,cycle,(flags&2)!=0,axes,length)))return new[]{flags&1,cycle,(flags>>1)&1,axes,1,length};
    if(length==128&&flags<=3&&Bin.Matches(bytes,p,Build((flags&1)!=0,cycle,(flags&2)!=0)))return new[]{flags&1,cycle,(flags>>1)&1,3,0,length};
   }
   throw new System.IO.InvalidDataException("Unknown firing/movement bob helper.");
  }
  public static int[] Read(byte[] bytes,int p){return ReadConfig(bytes,p).Take(3).ToArray();}
  // Private-profile prototype output is deliberately not accepted by Read or
  // Kind25 ownership/export. A complete renderer/profile format is still needed.
  public static byte[] BuildForLayout(bool enabled,int cycle,EngineRamLayout layout,int continuation){
   Bin.Require(layout!=null&&continuation>=0x8000&&continuation<=0xffff,"Invalid firing-bob profile continuation.");var bytes=Build(enabled,cycle);var original=EngineRamLayout.Retail;
   layout.RemapWordInstruction(bytes,7,original,false,0,"WeaponState");
   layout.RemapWordInstruction(bytes,21,original,false,0,"VBlankTotal");
   layout.RemapWordInstruction(bytes,41,original,false,6,"PlayerSway");
   layout.RemapWordInstruction(bytes,63,original,true,1,"WeaponXOffset");
   layout.RemapWordInstruction(bytes,70,original,true,1,"WeaponYOffset");
   layout.RemapWordInstruction(bytes,81,original,false,1,"WeaponXOffset");
   layout.RemapWordInstruction(bytes,87,original,false,1,"WeaponYOffset");
   layout.RemapWordInstruction(bytes,90,original,true,0,"WeaponX");
   Bin.W16(bytes,94,continuation);return bytes;
  }
 }
}
