using System;using System.Linq;
namespace DoomSNESed {
 // Common ReadJOY store-tail mapper. ControllerPollAllocation installs the call
 // in the gameplay IRQ RAM image after loading this helper. The early startup
 // ROM polling path remains native and never calls uninitialized WRAM.
 public static class ControllerPollCode {
  public const int Wram=0x6200,Size=512,Table=488;
  public static readonly byte[] Native={0x8d,0xb3,0x06,0x8e,0xb1,0x06};
  public static byte[] Bridge(){return new byte[]{0x22,0x00,0x62,0x7e,0xea,0xea};}
  public static byte[] Build(int[] map,bool weaponChord=false,bool legacy=false){ControllerMapCode.Validate(map);var c=new TitleMenuInputCode.Code(Wram);
   // Entry is A8/X16. Preserve the status byte (including hidden B), caller Y,
   // and processor width. Only valid joypads have their raw X buttons remapped.
   c.Emit(0x08,0xc2,0x30,0x48,0x5a);c.Word(0x29,255);c.If(0xd0,"store");c.Word(0xa0,0);
   for(int i=0;i<12;i++){if(map[i]==0)continue;c.Emit(0x8a);c.Word(0x89,ControllerMapCode.Masks[map[i]-1]);c.If(0xf0,"next"+i);c.Emit(0x98);c.Word(0x09,ControllerMapCode.Masks[i]);c.Emit(0xa8);c.Mark("next"+i);}
   c.Emit(0xbb);c.Mark("store");
   if(weaponChord&&!legacy)WeaponChordLatch.Poll(c);
   else if(weaponChord){
    // The native ConvertJOY strips D-pad directions from PlayerJoy. Keep
    // Up/Down only while the mapped L+R modifier is held, so native Select
    // and ordinary walking retain their original button-word semantics.
    // This operand is in the existing IRQ WRAM copy, never GSU-owned ROM.
    c.Emit(0xa3,3);c.Word(0x29,255);c.If(0xd0,"chordOff");c.Emit(0x8a);c.Word(0x29,0x30);c.Word(0xc9,0x30);c.If(0xd0,"chordOff");
    c.Emit(0xaf,0x20,0x29,0x7e);c.Word(0x09,0x0c00);c.Jump("chordMask");c.Mark("chordOff");c.Emit(0xaf,0x20,0x29,0x7e);c.Word(0x29,0xf3ff);c.Mark("chordMask");c.Emit(0x8f,0x20,0x29,0x7e);
   }
   c.Emit(0x7a,0x68,0x28);c.Emit(Native);c.Emit(0x6b);if(weaponChord&&!legacy)WeaponChordLatch.Append(c);c.Finish();Bin.Require(c.Bytes.Count<=Table,"Controller poll mapper exceeds allocation.");while(c.Bytes.Count<Table)c.Emit(0xea);c.Bytes.AddRange(map.Select(v=>(byte)v));while(c.Bytes.Count<Size)c.Emit(0xea);return c.Bytes.ToArray();
  }
 }
}
