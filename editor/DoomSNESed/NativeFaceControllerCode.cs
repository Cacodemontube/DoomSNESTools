using System;
namespace DoomSNESed {
 // Event arbitration derived from PC Doom's status logic, using SNES art and
 // native lists. Runs in the GSU face-update phase, never in the render pass.
 // Caller ABI: R0/R1/R14/flags scratch; R2..R10/R12/R13 unchanged. R11 is
 // restored by a six-byte bank0 return relay. One separately signed, inactive
 // movable record retains history and expiry; native map reset invalidates it.
 // This generator is tested independently before owned compiler installation.
 public static class NativeFaceControllerCode {
  public const int Hook=0x6889,Relay=0x1387,Size=2048;
  public static readonly byte[] Native={0x3d,0xa1,0xf7,0x3d,0xa0,0x1d,0x61,0xe0,0x0b,0x03};
  public static readonly byte[] ReturnRelay={0x2b,0xb1,0x21,0xb0,0x9b,1};
  public static readonly int[] Signature={0x5344,0x4146,0x3030,0x2131};
  public static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Status face controller must fit native bank5e.");return new byte[]{0x21,0xbb,0xf0,(byte)address,(byte)(address>>8),0xab,0x5e,0x3d,0x9b,1};}
  // Immediate address arithmetic does not consume R0 or R14, allowing both
  // values to survive reads/writes. LDW/STW address registers stop at R11.
  static void Shift(AutomapSectorPolygonCode.Code c,int offset,bool subtract){while(offset>0){int part=Math.Min(15,offset);c.Emit(0x2b,0x3e,(byte)((subtract?0x60:0x50)+part));offset-=part;}}
  static void Read(AutomapSectorPolygonCode.Code c,int offset,int register=0){Shift(c,offset,false);c.Emit((byte)(0x10+register),0x4b);Shift(c,offset,true);}
  static void Write(AutomapSectorPolygonCode.Code c,int offset,int register=0){Shift(c,offset,false);c.Emit((byte)(0xb0+register),0x3b);Shift(c,offset,true);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int value){c.Word(0,value);Write(c,offset);}
  static void Compare(AutomapSectorPolygonCode.Code c,int value){c.Word(14,value);c.Emit(0xb0,0x3f,0x6e);}
  static void Health(AutomapSectorPolygonCode.Code c){c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MPPlayerObject"));c.Word(14,32);c.Emit(0x20,0x5e,0x40);}
  static void Arms(AutomapSectorPolygonCode.Code c){c.Word(0,EngineRamLayout.Retail.Address("PlayerArms"));c.Emit(0x3d,0x40);}
  static void Advance(AutomapSectorPolygonCode.Code c,string loop){c.Word(14,38);c.Emit(0x2b,0x5e);c.Word(14,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbb,0x3f,0x6e);c.If(12,loop);}
  static void Event(AutomapSectorPolygonCode.Code c,string name,int priority,int table,string continuation="syncArms"){
   c.Mark(name);Store(c,12,priority);Health(c);int[] thresholds={81,61,41,21};for(int band=0;band<4;band++){Compare(c,thresholds[band]);c.If(13,name+"band"+band);}c.Jump(name+"band4");
   for(int band=0;band<5;band++){c.Mark(name+"band"+band);Store(c,22,table+band*3);c.Jump(name+"ready");}c.Mark(name+"ready");Store(c,10,0);c.Jump(continuation);
  }
  public static byte[] Build(int address,bool enabled=true){Bridge(address);var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);if(!enabled)c.Jump("native");
   // Find our existing record before considering a free one. No state in the
   // short page, renderer overlays, task list or linked sector objects.
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));Compare(c,1);c.If(12,"native");Compare(c,100);c.If(13,"native");c.Word(11,PickupMagnetPoolCode.MovableStart+38);
   c.Mark("find");Read(c,0);c.Emit(0x20,0xb0);c.If(8,"next");Read(c,4);Compare(c,0x40);c.If(8,"next");for(int i=0;i<4;i++){Read(c,14+2*i);Compare(c,Signature[i]);c.If(8,"next");}c.Jump("found");c.Mark("next");Advance(c,"find");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));Compare(c,100);c.If(13,"native");c.If(9,"native");c.Word(11,PickupMagnetPoolCode.MovableStart+38);
   c.Mark("free");Read(c,0);c.Emit(0xd0);c.If(9,"create");Advance(c,"free");c.Jump("native");
   c.Mark("create");c.Word(0,0);for(int i=0;i<19;i++)c.Emit(0xb0,0x3b,0xdb,0xdb);Shift(c,38,true);Store(c,4,0x40);for(int i=0;i<4;i++)Store(c,14+i*2,Signature[i]);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));c.Emit(0xd0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"RLNumMObjs"));Health(c);Write(c,6);Arms(c);Write(c,8);c.Jump("native");
   c.Mark("found");
   // Native PlayerJoy already contains the logical fire input after controls
   // and mouse mapping. Retail fire is bit4000; bit8000 is Run. Word26 was unused state.
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerJoy"));c.Word(14,0x4000);c.Emit(0x20,0x7e);c.If(9,"fireReleased");Read(c,26);Compare(c,120);c.If(13,"fireReady");c.Emit(EngineRamLayout.Retail.WordInstruction(false,14,"FPSCount"));c.Emit(0x20,0x5e);Compare(c,120);c.If(12,"fireStore");c.Word(0,120);c.Mark("fireStore");Write(c,26);c.Jump("fireReady");c.Mark("fireReleased");Store(c,26,0);c.Mark("fireReady");Health(c);c.Emit(0x20,0xb0);c.If(9,"dead");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"InvulnerableCount"));c.Emit(0xe0);c.If(10,"god");
   // New bits, not merely a different selected weapon. Starting inventory is
   // captured during creation and never produces a false pickup grin.
   Read(c,8);c.Emit(0x4f,0x2e,0xb0);Arms(c);c.Emit(0x20,0x7e);c.If(8,"grin");
   Health(c);Read(c,6,14);c.Emit(0x2e,0x60);Write(c,6);Write(c,24,14);Read(c,12);Compare(c,3);c.If(9,"syncArms");Read(c,24);c.Emit(0x20,0xb0);c.If(11,"syncArms");c.If(9,"syncArms");Compare(c,21);c.If(13,"ouch");Read(c,12);Compare(c,2);c.If(9,"syncArms");c.Jump("pain");
   Event(c,"grin",3,0xe8ca);Event(c,"ouch",2,0xe8d9);Event(c,"pain",1,0xe8bb);Event(c,"rampage",4,0xe8bb,"playEvent");
   c.Mark("dead");Store(c,26,0);Store(c,12,0);Health(c);Write(c,6);c.Word(0,0xe9ae);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceAnim0"));c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceAnim"));c.Word(0,0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceCount"));c.Jump("syncArms");
   c.Mark("god");Store(c,26,0);Store(c,12,0);Health(c);Write(c,6);c.Jump("syncArms");
   c.Mark("syncArms");Health(c);Write(c,6);Arms(c);Write(c,8);Read(c,12);Compare(c,4);c.If(9,"checkRampage");c.Emit(0x20,0xb0);c.If(8,"playEvent");
   c.Mark("checkRampage");Read(c,26);Compare(c,120);c.If(13,"rampage");Read(c,12);Compare(c,4);c.If(8,"native");Store(c,12,0);Store(c,10,0);c.Word(0,0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceCount"));c.Jump("native");
   c.Mark("playEvent");Read(c,10);c.Emit(EngineRamLayout.Retail.WordInstruction(false,14,"FPSCount"));c.Emit(0x20,0x6e);c.If(11,"eventFrame");c.If(9,"eventFrame");Write(c,10);c.Jump("return");
   c.Mark("eventFrame");c.Word(0,0);c.Emit(0x3f,0xdf);Read(c,22,14);c.Emit(0xef,0x95);c.If(11,"eventEnd");c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFace"));c.Emit(0xde,0xef);Write(c,10);c.Emit(0xde);Write(c,22,14);c.Jump("return");
   c.Mark("eventEnd");Store(c,12,0);Store(c,10,0);c.Word(0,0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceCount"));
   // Native idle/dead/god consumer, with R1 reserved for the caller's R11.
   c.Mark("native");c.Emit(EngineRamLayout.Retail.WordInstruction(false,11,"FPSCount"));c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerFaceCount"));c.Emit(0x20,0x6b,0xe0);c.If(11,"nativeFrame");c.Emit(0xd0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceCount"));c.Jump("return");
   c.Mark("nativeFrame");c.Word(0,0);c.Emit(0x3f,0xdf);c.Emit(EngineRamLayout.Retail.WordInstruction(false,14,"PlayerFaceAnim"));c.Emit(0xef,0xde,0x95);c.If(10,"nativeImage");c.Emit(EngineRamLayout.Retail.WordInstruction(false,14,"PlayerFaceAnim0"));c.Emit(EngineRamLayout.Retail.WordInstruction(true,14,"PlayerFaceAnim"));c.Emit(0xef,0xde);
   c.Mark("nativeImage");c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFace"));c.Emit(0xef);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerFaceCount"));c.Emit(0xde);c.Emit(EngineRamLayout.Retail.WordInstruction(true,14,"PlayerFaceAnim"));
   c.Mark("return");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"FPSCount"));c.Word(14,0x8000+Relay);c.Emit(0xab,0,0xbe,0x3d,0x9b,1);
   Func<int,int> map;byte[] result=c.FinishCompacted(out map);int used=result.Length;Bin.Require(used<=Size,"Status face controller exceeds its reserved code size ("+used+").");Array.Resize(ref result,Size);for(int i=used;i<Size;i++)result[i]=1;return result;
  }
 }
}
