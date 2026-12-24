using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Input primitives for an owning live-look loader. No hooks are installed.
 public static class NativeLookControlsCode {
  static void Motion(TitleMenuInputCode.Code c,int word,bool invert){c.Word(0xad,word);for(int i=0;i<7;i++){c.Word(0xc9,0x8000);c.Emit(0x6a);}if(invert){c.Word(0x49,65535);c.Emit(0x1a);}}
  public static byte[] Collect(int pc,int rawJoy,int motion,int fps,int delta,bool mouseLook,bool runLook,bool invertMouse){
   Bin.Require(pc>=0&&pc<=65536-256,"Native look collector crosses its bank.");int[] fields={rawJoy,motion,fps,delta};foreach(int p in fields)Bin.Require(p>=0&&p<0x1fff&&(p+1<0x100||p>=0x200)&&(p+1<pc||p>=pc+256),"Native look collector state overlaps code/stack or leaves WRAM mirrors.");for(int i=0;i<fields.Length;i++)for(int j=0;j<i;j++)Bin.Require(Math.Abs(fields[i]-fields[j])>=2,"Native look collector fields overlap.");
   var c=new TitleMenuInputCode.Code(pc);c.Emit(0x08,0xc2,0x20,0x48,0xd8);
   if(mouseLook)Motion(c,motion,invertMouse);else if(runLook){c.Word(0xad,rawJoy);c.Word(0x89,0x8000);c.If(0xf0,"zero");Motion(c,motion,invertMouse);c.Jump("save");c.Mark("zero");c.Word(0xa9,0);}else c.Word(0xa9,0);
   c.Mark("save");c.Word(0x8d,delta);
   if(runLook){c.Word(0xad,rawJoy);c.Word(0x89,0x8000);c.If(0xf0,"done");c.Word(0x29,0x0c00);c.Word(0xc9,0x0800);c.If(0xf0,"up");c.Word(0xc9,0x0400);c.If(0xd0,"done");c.Word(0xad,fps);c.Word(0x29,255);c.Emit(0x0a);c.Word(0x49,65535);c.Emit(0x1a);c.Jump("add");c.Mark("up");c.Word(0xad,fps);c.Word(0x29,255);c.Emit(0x0a);c.Mark("add");c.Emit(0x18);c.Word(0x6d,delta);c.Word(0x8d,delta);}
   c.Mark("done");c.Emit(0x68,0x28,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=256,"Native look collector exceeds its slot.");return c.Bytes.ToArray();
  }
  static void Merge(TitleMenuInputCode.Code c,bool filter,bool held){if(filter){c.Word(0xad,MouseMotionCode.Output);c.Word(0x29,0xf0ff);c.Word(0x0d,0x6f4);}else{c.Word(0xad,0x6f4);c.Word(0x0d,MouseMotionCode.Output);}if(held)c.Word(0x29,0xffcf);c.Word(0x8d,0x6f4);}
  // Replaces only the existing WRAM converter after its predecessor loader.
  // Native port-1 conversion still supplies controller turning/acceleration.
  public static byte[] Convert(byte[] rom,bool filter,bool mouseLook,bool runLook){
   if(!mouseLook&&!runLook)return DualDeviceCpuCode.Convert(rom,filter);Bin.Require(Bin.Matches(rom,0x1c0914,new byte[]{0xad,0xb3,6,0x29,0xff,0}),"Unknown native ConvertJOY entry.");var c=new TitleMenuInputCode.Code(DualDeviceCpuCode.ConvertWram);var calls=new List<int>();Action call=()=>{calls.Add(c.Bytes.Count+1);c.Word(0x20,0);};
   if(runLook){c.Word(0xad,0x6b1);c.Word(0x89,0x8000);c.If(0xf0,"plain");c.Emit(0x48);c.Word(0x29,0xf3cf);c.Word(0x8d,0x6b1);call();c.Emit(0x68);c.Word(0x8d,0x6b1);Merge(c,filter,true);c.Word(0x9c,0x6f8);c.Emit(0x60);}
   c.Mark("plain");call();Merge(c,filter,false);c.Word(0xad,0x6f8);
   if(!mouseLook){c.Emit(0x18);c.Word(0x6d,MouseMotionCode.Output+4);c.If(0x50,"safe");c.If(0x30,"positive");c.Word(0xa9,0x8000);c.Jump("safe");c.Mark("positive");c.Word(0xa9,0x7fff);c.Mark("safe");c.Word(0x8d,0x6f8);}c.Emit(0x60);
   int original=DualDeviceCpuCode.ConvertWram+c.Bytes.Count;c.Emit(0xad,0xb3,6,0x29,0xff,0,0x5c,0x1a,0x29,0x7e);foreach(int p in calls){c.Bytes[p]=(byte)original;c.Bytes[p+1]=(byte)(original>>8);}c.Finish();Bin.Require(c.Bytes.Count<=256,"Native look converter exceeds its WRAM slot.");return c.Bytes.ToArray();
  }
 }
}
