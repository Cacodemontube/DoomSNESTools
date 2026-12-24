using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Private expanded mouse/controller loader. Keep the existing entry offset
 // so ownership discovery can retain its original bridge shape.
 public static class NativeLookBootstrapCode {
  public const int Entry=MouseBootstrapCode.Bootstrap,Bootstrap=2560,Size=3072,ResetWram=0x6d00;
  static byte[] Poll(bool mapped,bool mouseEnabled){
   if(mouseEnabled){var original=DualDeviceCpuCode.Poll(mapped);Bin.Require(original[original.Length-1]==0x6b,"Unexpected mouse poll return.");return original.Take(original.Length-1).Concat(new byte[]{0x22,0,0x6a,0x7e,0x6b}).ToArray();}
   var c=new TitleMenuInputCode.Code(DualDeviceCpuCode.PollWram);if(mapped)c.Emit(0x22,0,0x62,0x7e);else c.Emit(ControllerPollCode.Native);c.Emit(0x22,0,0x6a,0x7e,0x6b);c.Finish();return c.Bytes.ToArray();
  }
  public static byte[] Reset(){return new byte[]{0x22,0xc0,0x6c,0x7e,0x22,0x40,0x69,0x7e,0x6b};}
  public static MouseBootstrapCode.Part[] Parts(byte[] rom,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions=null){return PartsWithContext(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions,false);}
  public static MouseBootstrapCode.Part[] PartsWithContext(byte[] rom,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions,bool highContext){
   Bin.Require((mouseLook||runLook)&&(!mouseLook||mouseEnabled),"Native look needs a look mode and continuous mouselook needs the mouse device enabled.");NativeLookLifecycleCode.VerifyRetail(rom);actions=actions??MouseActionCode.Default;MouseActionCode.Validate(actions);
   var parts=new List<MouseBootstrapCode.Part>(MouseBootstrapCode.Parts(rom,mapped,hud,actions));int offset=MouseBootstrapCode.Size;
   Action<int,byte[]> add=(w,b)=>{parts.Add(new MouseBootstrapCode.Part{Offset=offset,Wram=w,Bytes=b});offset+=(b.Length+1)&~1;};
   add(DualDeviceCpuCode.ConvertWram,NativeLookControlsCode.Convert(rom,actions.Any(v=>v>=9),mouseLook,runLook));
   add(NativeLookLifecycleCode.AccumulateWram,NativeLookLifecycleCode.Accumulate(mouseLook,runLook,invert));add(NativeLookLifecycleCode.PadWram,NativeLookLifecycleCode.Pad(runLook));add(NativeLookLifecycleCode.SampleWram,NativeLookLifecycleCode.Sample());add(NativeLookLifecycleCode.PublishWram,NativeLookLifecycleCode.Publish());add(NativeLookLifecycleCode.InitializeWram,NativeLookLifecycleCode.Initialize(highContext));add(NativeLookLifecycleCode.FrameWram,NativeLookLifecycleCode.Frame(highContext));add(DualDeviceCpuCode.PollWram,Poll(mapped,mouseEnabled));add(ResetWram,Reset());add(NativeLookLifecycleCode.TableWram,NativeLookProjectionCode.BuildSlopeTable());
   Bin.Require(offset<=Bootstrap,"Native look helpers overlap their expanded ROM bootstrap.");return parts.ToArray();
  }
  public static byte[] Build(byte[] rom,int payload,int previous,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions=null){
   return BuildParts(rom,payload,previous,mapped,hud,Parts(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions),Bootstrap,Size);
  }
  internal static byte[] BuildParts(byte[] rom,int payload,int previous,bool mapped,bool hud,MouseBootstrapCode.Part[] parts,int bootstrap,int size){
   Bin.Require((payload>>16)==31&&(payload&65535)+size<=65536,"Native look bootstrap must fit bank5F.");Bin.Require(previous==0||previous>=0x1f0000&&previous<0x200000,"Native look bootstrap has an invalid predecessor.");Bin.Require(previous!=0||!mapped&&!hud,"Native look bootstrap needs its controller/HUD predecessor.");Bin.Require(previous==0||previous<payload||previous>=payload+size,"Native look bootstrap cannot call itself.");
   var bytes=Enumerable.Repeat((byte)0xea,size).ToArray();foreach(var p in parts)Buffer.BlockCopy(p.Bytes,0,bytes,p.Offset,p.Bytes.Length);bytes[Entry]=0x4c;Bin.W16(bytes,Entry+1,payload+bootstrap);
   var c=new TitleMenuInputCode.Code((payload+bootstrap)&65535);if(previous==0)c.Emit(GameplayHudLayout.LoaderNative.Take(14).ToArray());else c.Word(0x20,previous);c.Emit(0x08,0x48,0xda,0x5a,0x8b);
   foreach(var p in parts){c.Word(0xa2,payload+p.Offset);c.Word(0xa0,p.Wram);c.Word(0xa9,p.Bytes.Length-1);c.Emit(0x54,0x7e,0x5f);}c.Emit(0x22,0,0x69,0x7e,0x22,0xc0,0x6c,0x7e);
   Action<int,byte[]> patch=(address,code)=>{for(int i=0;i<code.Length;i+=2){int high=i+1<code.Length?code[i+1]:rom[0x1c0000+address-0x2000+i+1];c.Word(0xa9,code[i]|high<<8);c.Emit(0x8f,(byte)(address+i),(byte)((address+i)>>8),0x7e);}};
   patch(0x286a,DualDeviceCpuCode.PollBridge());patch(0x2914,DualDeviceCpuCode.ConvertBridge());patch(0x27d6,new byte[]{0x22,0x40,0x6d,0x7e,0xea,0xea,0xea});patch(0x2045,new byte[]{0x22,0,0x6d,0x7e,0xea});c.Emit(0xab,0x7a,0xfa,0x68,0x28,0x60);c.Finish();Bin.Require(c.Bytes.Count<=size-bootstrap,"Native look bootstrap exceeds its ROM slot.");Buffer.BlockCopy(c.Bytes.ToArray(),0,bytes,bootstrap,c.Bytes.Count);return bytes;
  }
 }
}
