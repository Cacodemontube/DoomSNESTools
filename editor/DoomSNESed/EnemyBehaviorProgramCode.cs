using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Routing shared by the registered paired behavior formats and private tests.
 // Near bank0 keeps the ledge prefix; far bank5E/5F owns classification.
 public static class EnemyBehaviorProgramCode {
  public const int Size=1024,Entry=96,NearAddress=0x9b8f+Entry,SleepEntry=6;
  static void Check(int p,int ledges,int docile,int friends){Bin.Require(((p>>16)==30||(p>>16)==31)&&(p&65535)>=16&&ledges>=0&&ledges<=511&&docile>=0&&docile<=511&&friends>=0&&friends<=511&&(docile&friends)==0,"Invalid combined enemy behavior layout or overlapping modes.");}
  public static byte[] Hook(bool sleep){int a=NearAddress+(sleep?SleepEntry:0);return new byte[]{0xff,(byte)a,(byte)(a>>8),1};}
  public static byte[] LedgePrefix(int mask){
   Bin.Require(mask>=0&&mask<=511,"Invalid combined ledge mask.");var c=new System.Collections.Generic.List<byte>{0x3d,0xa0,0x8e,0x3e,0x55,0x11,0x3d,0x40};var branches=new System.Collections.Generic.List<int>();
   // R14 is the current line's saved flags pointer, consumed on BLOCKED paths.
   // Keep type in scratch R1 and compare against scratch R0, preserving R14.
   for(int i=0;i<9;i++)if((mask&(1<<i))!=0){c.AddRange(new byte[]{0xa0,(byte)(6+i),0xb1,0x3f,0x60,9,0,1});branches.Add(c.Count-2);}
   c.AddRange(new byte[]{0xd2,0xd2,0x42,0xff,0xac,0xa7,0xb4});int allowed=c.Count;c.AddRange(new byte[]{0xff,0xb1,0xa7,1});foreach(int at in branches)c[at]=(byte)(allowed-at-1);Bin.Require(c.Count<=Entry,"Combined ledge code overlaps router.");while(c.Count<Entry)c.Add(1);return c.ToArray();
  }
  public static byte[] Near(int p,int ledges,int docile,int friends,out int continuation){
   Check(p,ledges,docile,friends);var b=EnemyLedges.Code(ledges);Buffer.BlockCopy(LedgePrefix(ledges),0,b,0,Entry);Bin.Require(b.Skip(Entry).Take(144).All(v=>v==1),"Combined router overlaps ledge prefix.");
   var c=new AutomapSectorPolygonCode.Code(NearAddress);c.Emit(0xa3,0);c.Jump("enter");c.Emit(0xa3,1);c.Jump("enter");c.Mark("enter");
   c.Emit(0xa1,36,0x21,0x5c,0x12,0x41,0xb8,0x31);c.Word(0,p);c.Emit(0xa8,(byte)(0x40+(p>>16)),0x3d,0x98,1);
   continuation=NearAddress+c.Bytes.Count;
   c.Emit(0xa1,36,0x21,0x5c,0x18,0x41,0xb3,0x31,0x22,0xb2);c.If(9,"empty");
   // GSU JMP only accepts R8..R13. Keep those caller registers intact and
   // dispatch the three fixed native continuations with immediate PC loads.
   c.Word(1,0x8f46);c.Emit(0xb2,0x3f,0x61);c.If(9,"sleep");c.Word(1,0x8f50);c.Emit(0xb2,0x3f,0x61);c.If(9,"wake");
   c.Emit(EnemyDocileCode.Native);c.Word(15,0x8f14);c.Emit(1);
   c.Mark("sleep");c.Emit(EnemyDocileCode.Native);c.Word(15,0x8f46);c.Emit(1);
   c.Mark("wake");c.Emit(EnemyDocileCode.Native);c.Word(15,0x8f50);c.Emit(1);
   c.Mark("empty");c.Emit(0xa0,1,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=144,"Combined near router overlaps metadata.");Buffer.BlockCopy(c.Bytes.ToArray(),0,b,Entry,c.Bytes.Count);
   Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAI003"),0,b,240,8);Bin.W16(b,248,ledges);Bin.W16(b,250,docile);Bin.W16(b,252,friends);Bin.W16(b,254,p);return b;
  }
  public static byte[] Far(int p,int ledges,int docile,int friends,int continuation){
   return FarCore(p,ledges,docile,friends,continuation,false,null,false);
  }
  public static byte[] FarCompact(int p,int ledges,int docile,int friends,int continuation){return FarCore(p,ledges,docile,friends,continuation,true,null,false);}
  // Private species-targeting foundation; not an owned export format yet.
  public static byte[] FarTargets(int p,int ledges,int docile,int friends,int continuation,int[] targets){Bin.Require(targets!=null,"Expected enemy target masks.");return FarCore(p,ledges,docile,friends,continuation,false,targets,false);}
  public static byte[] FarTargetsCompact(int p,int ledges,int docile,int friends,int continuation,int[] targets){Bin.Require(targets!=null,"Expected enemy target masks.");return FarCore(p,ledges,docile,friends,continuation,false,targets,true);}
  static byte[] FarCore(int p,int ledges,int docile,int friends,int continuation,bool compact,int[] targets,bool compactCursor){
   Bin.Require(targets==null||!compact&&targets.Length==9&&targets.All(v=>v>=0&&v<=511),"Expected nine valid enemy target masks.");
   Check(p,ledges,docile,friends);int offset=compact?288:512,settings=compact?272:496,size=compact?544:compactCursor?768:1024;Bin.Require((p&65535)+size<=65536&&continuation>=NearAddress&&continuation<0x9b8f+240,"Invalid combined continuation.");var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Emit(0xa0,5,0x5c,0x3d,0x40);
   for(int i=0;i<9;i++)if(((docile|friends)&(1<<i))!=0){c.Emit(0xa1,(byte)(i+6),0xb0,0x3f,0x61);c.If(9,(docile&(1<<i))!=0?"docile":"friend");}
   c.Emit(0x23,0xb3);c.If(8,"nativeSleep");c.Emit(0x23,0xb2);c.Word(2,0x8f14);c.Jump("return");
   c.Mark("nativeSleep");c.Emit(0x23,0xb2);c.Word(2,0x8f46);c.Jump("return");
   c.Mark("docile");c.Emit(0x23,0xb3);c.If(8,"wake");c.Emit(0xa1,34,0x21,0x5c,0xa0,0,0x31);c.Word(3,32767);c.Word(2,0);c.Jump("return");
   c.Mark("friend");c.Emit(0x23,0xb3);c.If(8,"wake");
   c.Emit(0xa1,34,0x21,0x5c,0x41,0x20,0xb0);c.If(8,"preferred");c.Emit(0xa1,38,0x22,0x51);c.Jump("save");c.Mark("preferred");c.Emit(0x22,0xb0);
   c.Mark("save");c.Emit(0xa1,34,0x21,0x5c,0xbb,0x31);
   if(targets==null)c.Word(3,511&~friends);
   else{
    c.Emit(0xa0,5,0x5c,0x3d,0x40);
    for(int i=0;i<9;i++)if((friends&(1<<i))!=0){c.Emit(0xa1,(byte)(i+6),0xb0,0x3f,0x61);c.If(9,"target"+i);}
    c.Word(3,0);c.Jump("choose");
    for(int i=0;i<9;i++)if((friends&(1<<i))!=0){c.Mark("target"+i);c.Word(3,targets[i]);c.Jump("choose");}
    c.Mark("choose");
   }
   c.Call("selector","selected");
   c.Emit(0x23,0xb0,0xa1,34,0x21,0x5c,0x1b,0x41,0xb3,0x31,0x23,0xb3);c.If(9,"none");c.Word(2,0x8f14);c.Jump("return");c.Mark("none");c.Word(3,32767);c.Word(2,0);c.Jump("return");
   c.Mark("wake");c.Emit(0x23,0xb2);c.Word(2,0x8f50);
   c.Mark("return");c.Word(0,continuation);c.Emit(0xa8,0,0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=(targets==null?settings:464),"Combined far router overlaps metadata.");while(c.Bytes.Count<offset)c.Emit(1);c.Mark("selector");c.Emit(compact||compactCursor?EnemyTargetCursorCode.BuildCompact(p+offset):EnemyTargetCursorCode.Build(p+offset));c.Finish();var b=c.Bytes.ToArray();Buffer.BlockCopy(Encoding.ASCII.GetBytes(targets!=null?"DSTAIR06":compact?"DSTAIR05":"DSTAIF03"),0,b,settings,8);Bin.W16(b,settings+8,ledges);Bin.W16(b,settings+10,docile);Bin.W16(b,settings+12,friends);Bin.W16(b,settings+14,continuation);if(targets!=null)for(int i=0;i<9;i++)Bin.W16(b,464+i*2,targets[i]);return b;
  }
  public static void VerifyPayload(byte[] near,byte[] far,int p){Bin.Require(near!=null&&near.Length==256&&far!=null&&far.Length==Size,"Invalid combined behavior pair length.");int continuation;var expected=Near(p,Bin.U16(near,248),Bin.U16(near,250),Bin.U16(near,252),out continuation);Bin.Require(near.SequenceEqual(expected)&&far.SequenceEqual(Far(p,Bin.U16(near,248),Bin.U16(near,250),Bin.U16(near,252),continuation)),"Combined behavior pair differs from exact format.");}
  public static byte[] InstallPrivate(byte[] source,int p,int ledges,int docile,int friends){
   Check(p,ledges,docile,friends);PickupMagnetPoolCode.ValidateLayout(source);EnemyLedges.Verify(source);
   Bin.Require(source[EnemyEngine.MovementBankOperand]==0x5f&&EngineStorage.Owned(source).Any(b=>b.Kind==EngineStorage.MovementKind&&b.Pointers.Length==9),"Combined prototype requires relocated movement tables.");
   Bin.Require(source.Skip(p).Take(Size).Count()==Size&&source.Skip(p).Take(Size).All(v=>v==255),"Private combined destination is occupied.");
   int continuation;byte[] near=Near(p,ledges,docile,friends,out continuation),far=Far(p,ledges,docile,friends,continuation),result=(byte[])source.Clone();VerifyPayload(near,far,p);
   Buffer.BlockCopy(near,0,result,EnemyLedges.Start,near.Length);Buffer.BlockCopy(far,0,result,p,far.Length);
   Buffer.BlockCopy(Hook(false),0,result,EnemyDocileCode.TargetHook,4);Buffer.BlockCopy(Hook(true),0,result,EnemyDocileCode.SleepHook,4);Buffer.BlockCopy(new byte[]{0xff,0x8f,0x9b,1},0,result,EnemyLedges.Hook,4);WadConverter.Checksum(result);return result;
  }
 }
}
