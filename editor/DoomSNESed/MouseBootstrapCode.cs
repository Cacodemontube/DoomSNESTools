using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // CPU helpers copied before gameplay. The owned loader validates its outer
 // controller/HUD chain; inactive mode leaves the predecessor hooks intact.
 public static class MouseBootstrapCode {
  public const int Bootstrap=512,Size=768;
  public sealed class Part {public int Offset,Wram;public byte[] Bytes;}
  public static Part[] Parts(byte[] rom,bool mapped,bool hud,int[] actions=null){
   int offset=0;var parts=new List<Part>();Action<int,byte[]> add=(w,b)=>{parts.Add(new Part{Offset=offset,Wram=w,Bytes=b});offset+=(b.Length+1)&~1;};
   add(MousePortReaderCode.Wram,MousePortReaderCode.Build(rom,2));add(MouseMotionCode.Wram,MouseActionCode.Build(rom,actions??MouseActionCode.Default));add(DualDeviceCpuCode.ConvertWram,DualDeviceCpuCode.Convert(rom,actions!=null&&actions.Any(v=>v>=9)));add(DualDeviceCpuCode.PollWram,DualDeviceCpuCode.Poll(mapped));add(MouseYawCode.MirrorWram,MouseYawCode.Mirror(hud));add(MouseYawCode.InitWram,MouseYawCode.Initialize());add(MouseYawCode.ResetWram,MouseYawCode.Reset(hud));Bin.Require(offset<=Bootstrap,"Mouse CPU helpers overlap their ROM bootstrap.");return parts.ToArray();
  }
  public static byte[] Build(byte[] rom,int payload,int previousBootstrap,bool mapped,bool hud,bool enabled=true,int[] actions=null){
   Bin.Require((payload>>16)==31&&(payload&65535)+Size<=65536,"Mouse bootstrap must fit bank5F.");Bin.Require(previousBootstrap==0||previousBootstrap>=0x1f0000&&previousBootstrap<0x200000,"Mouse bootstrap has an invalid predecessor.");Bin.Require(previousBootstrap!=0||!mapped&&!hud,"Mouse bootstrap needs the existing controller/HUD loader.");Bin.Require(previousBootstrap==0||previousBootstrap<payload||previousBootstrap>=payload+Size,"Mouse bootstrap cannot call itself.");
   var bytes=Enumerable.Repeat((byte)0xea,Size).ToArray();var parts=Parts(rom,mapped,hud,actions);foreach(var part in parts)Buffer.BlockCopy(part.Bytes,0,bytes,part.Offset,part.Bytes.Length);
   var c=new TitleMenuInputCode.Code((payload+Bootstrap)&65535);if(previousBootstrap==0)c.Emit(GameplayHudLayout.LoaderNative.Take(14).ToArray());else c.Word(0x20,previousBootstrap);
   c.Emit(0x08,0x48,0xda,0x5a,0x8b);
   foreach(var part in parts){c.Word(0xa2,payload+part.Offset);c.Word(0xa0,part.Wram);c.Word(0xa9,part.Bytes.Length-1);c.Emit(0x54,0x7e,0x5f);}
   c.Emit(0x22,0x00,0x69,0x7e);
   Action<int,byte[]> patch=(address,code)=>{for(int i=0;i<code.Length;i+=2){int high=i+1<code.Length?code[i+1]:rom[0x1c0000+address-0x2000+i+1];c.Word(0xa9,code[i]|high<<8);c.Emit(0x8f,(byte)((address+i)&255),(byte)((address+i)>>8),0x7e);}};
   if(enabled){patch(0x286a,DualDeviceCpuCode.PollBridge());patch(0x2914,DualDeviceCpuCode.ConvertBridge());patch(0x27d6,new byte[]{0x22,0,0x68,0x7e,0xea,0xea,0xea});patch(0x2045,new byte[]{0x22,0x40,0x69,0x7e,0xea});}
   c.Emit(0xab,0x7a,0xfa,0x68,0x28,0x60);c.Finish();Bin.Require(c.Bytes.Count<=Size-Bootstrap,"Mouse bootstrap exceeds its ROM slot.");Buffer.BlockCopy(c.Bytes.ToArray(),0,bytes,Bootstrap,c.Bytes.Count);return bytes;
  }
 }
}
