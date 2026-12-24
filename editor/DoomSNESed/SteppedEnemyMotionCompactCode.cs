using System;using System.Linq;
namespace DoomSNESed {
 // Owned movement adapter. Native collision/gravity continue at927E.
 // Native movement-start effects return through the existing entry bridge.
 // Ownership/settings/UI are integrated. Complex-world and audible/hardware
 // validation remain separate from the flat-room native gameplay fixture.
 public static class SteppedEnemyMotionCompactCode {
  public const int SoundEntry=1488;
  public const int Hook=0x125c,State=384,Timing=960,ScaleX=1104,ScaleY=1296,Rules=1600,Size=3072;
  public static readonly byte[] Native={0xc0,3,3,3,0x3f,0x71,0x22,0x50};
  static void Word(AutomapSectorPolygonCode.Code c,bool store,int register,string name){c.Emit(EngineRamLayout.Retail.WordInstruction(store,register,name));}
  static void Pad(AutomapSectorPolygonCode.Code c,int at){Bin.Require(c.Bytes.Count<=at,"Stepped motion landing overlaps the next entry.");while(c.Bytes.Count<at)c.Emit(1);}
  static void Tail(AutomapSectorPolygonCode.Code c,int target){c.Word(0,target);c.Emit(0xa8,0,0x3d,0x98,1);}
  static void Cursor(AutomapSectorPolygonCode.Code c,int address,int count,string label){c.Emit(0xa0,5,0x5c,0x3d,0x40,0x21,0xb0);c.Word(14,address+Rules);c.Word(6,count);if(count>0){c.Mark(label+"scan");c.Emit(0xef,0x3f,0x61);c.If(9,label+"found");c.Emit(0xde,0xde,0xde,0xde,0xe6);c.If(8,label+"scan");c.Mark(label+"found");}c.Emit(0xde);}
  public static byte[] Bridge(int payload){Bin.Require(payload>=0x1e0010&&(payload&65535)>=16&&payload+8<=((payload&0xff0000)+65536)&&payload+8<=0x200000,"Stepped enemy motion must fit a native helper bank.");return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xa8,(byte)(0x40+(payload>>16)),0x3d,0x98,1};}
  public static byte[] Build(byte[] source,int payload,SteppedEnemyRule[] rules){return Generate(source,payload,rules,true);}
  internal static byte[] Regenerate(byte[] source,int payload,SteppedEnemyRule[] rules){return Generate(source,payload,rules,false);}
  static byte[] Generate(byte[] source,int payload,SteppedEnemyRule[] rules,bool checkSound){
   Bridge(payload);Bin.Require(Bin.Matches(source,0x1988,new byte[]{0x94,0xff})&&source[0x198c]==0xe3,"Native sound dispatch differs.");int sound=Bin.U16(source,0x198a);Bin.Require(sound>=0x8000,"Native sound entry is outside GSU bank0.");Bin.Require(rules!=null&&rules.All(r=>r!=null)&&rules.Select(r=>r.Type).Distinct().Count()==rules.Length&&rules.All(r=>r!=null&&(r.Type>=6&&r.Type<=14||r.Type>=70&&r.Type<=255)&&r.PauseTicks>=1&&r.PauseTicks<=127&&r.MovingTicks>=1&&r.MovingTicks<=127&&r.Sound>=-1&&r.Sound<120),"Invalid stepped enemy rules.");Bin.Require(!RomLayout.SourceBuilt(source)&&Bin.Matches(source,Hook,Native),"Native enemy movement entry differs.");if(checkSound){var voice=ActorSoundCode.Find(source);Bin.Require(!rules.Any(r=>r.Sound>=0)||voice!=null&&rules.All(r=>r.Sound<ActorSoundCode.Count(voice.Data,16)),"Install the owned direct-effect dispatcher before adding movement sounds.");}int address=payload&65535,bank=0x40+(payload>>16);var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0xa0,(byte)bank,0x3f,0xdf);c.Word(1,0x8000+Hook);c.Emit(0xbb,0x3f,0x61);c.If(9,"afterSound");Cursor(c,address,rules.Length,"entry");c.Emit(0xef,0x20,0xb0);c.If(9,"ordinary");Word(c,true,4,"MVRX");Word(c,true,2,"MVRY");Word(c,true,11,"MOReturnAddress");c.Word(7,1);c.Word(15,address+State);c.Emit(1);
   int parameters=address+c.Bytes.Count;c.Mark("parameters");c.Emit(0x28,0xb8);c.If(9,"restore");Cursor(c,address,rules.Length,"params");c.Emit(0xef,0x21,0xb0,0xde,0xef,0x22,0xb0,0x3d,0x48);Word(c,false,3,"FPSCount");c.Emit(0xb1,0x16,0x52,0xb0,0x3f,0x66);c.If(12,"phase");c.Word(0,0);c.Mark("phase");c.Word(15,address+Timing);c.Emit(1);
   int timed=address+c.Bytes.Count;c.Mark("timed");c.Emit(0x3d,0x38);Word(c,true,4,"MVCount");Word(c,true,5,"MVVZ");c.Emit(0x25,0xb5);c.If(9,"afterSound");c.Word(15,address+SoundEntry);c.Emit(1);c.Mark("afterSound");Word(c,false,4,"MVRX");Word(c,false,2,"MVRY");c.Emit(0xb4);c.Emit(Native);byte[] decode=Bin.Slice(source,0x1264,0x127e-0x1264);decode[1]=source[EnemyEngine.MovementBankOperand];c.Emit(decode);c.Emit(0xa0,(byte)bank,0x3f,0xdf);Word(c,false,2,"MVCount");Word(c,false,3,"FPSCount");c.Emit(0xa8,16,0x28,0x5c,0x48);c.Word(15,address+ScaleX);c.Emit(1);
   int scaledX=address+c.Bytes.Count;c.Mark("scaledX");c.Emit(0x38,0xd8,0xd8,0x48);c.Word(15,address+ScaleY);c.Emit(1);int scaledY=address+c.Bytes.Count;c.Mark("scaledY");c.Emit(0x38);Word(c,false,11,"MOReturnAddress");Tail(c,0x927e);
   c.Mark("restore");Word(c,false,4,"MVRX");Word(c,false,2,"MVRY");Word(c,false,11,"MOReturnAddress");c.Mark("ordinary");c.Emit(0xb4);c.Emit(Native);Tail(c,0x9264);c.Finish();Pad(c,State);c.Emit(SteppedMovementStateCode.BuildCompact(address+State,parameters));Pad(c,Timing);c.Emit(SteppedMovementTimingCode.Build(address+Timing,timed));Pad(c,ScaleX);c.Emit(SteppedMovementScaleCode.BuildCompact(address+ScaleX,scaledX));Pad(c,ScaleY);c.Emit(SteppedMovementScaleCode.BuildCompact(address+ScaleY,scaledY));Pad(c,SoundEntry);Cursor(c,address,rules.Length,"sound");c.Emit(0xde,0xde,0xef);c.Word(1,255);c.Emit(0xb0,0x3f,0x61);
   c.If(9,"muted");c.Word(3,0xfe00);c.Emit(0x20,0x53,0x23,0xb0,0xe3,0xa0,8,0x5c,0x40,0x20,0x14,0xa0,12,0x5c,0x40,0x20,0x16);c.Word(11,0x8000+Hook);Tail(c,sound);c.Mark("muted");c.Jump("afterSound");c.Finish();Pad(c,Rules);foreach(var r in rules.OrderBy(v=>v.Type))c.Emit((byte)r.Type,(byte)r.PauseTicks,(byte)r.MovingTicks,(byte)(r.Sound<0?255:r.Sound));c.Emit(0,0,0,255);Bin.Require((payload&65535)+c.Bytes.Count<=65536,"Stepped movement body exceeds its bank.");return c.Bytes.ToArray();
  }
 }
}

