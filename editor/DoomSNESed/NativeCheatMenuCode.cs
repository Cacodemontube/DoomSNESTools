using System;using System.Linq;
namespace DoomSNESed {
 // rlmenus.a _RLM2200, the pad-only pause-menu read. Cartridge RAM is only
 // accessed after checking the GSU stopped bit; mouse menus stay native.
 // Shared ReadJOY has already applied controller mapping in menu IRQs too.
 // MenuJoyOld's otherwise unused identification bit tracks swallowed input
 // until all buttons are released. No extra WRAM, SRAM or object slot.
 public static class NativeCheatMenuCode {
  public const int Hook=0x1fa5cc,Size=1536;
  public static readonly byte[] Native={0xad,0xb1,6};
  public static readonly int[] Chords={0x0830,0x00b0,0x0230,0x0430,0x08b0,0x0270,0x4030,0x0470,0x0130,0x8030,0x0070};
  static readonly EngineRamLayout Ram=EngineRamLayout.Retail;
  static void Long(TitleMenuInputCode.Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
  static void Read(TitleMenuInputCode.Code c,int address){Long(c,0xaf,address);}
  static void Store(TitleMenuInputCode.Code c,int address,int value){c.Word(0xa9,value);Long(c,0x8f,address);}
  static void Word(TitleMenuInputCode.Code c,string name,int value){Store(c,0x700000+Ram.Address(name),value);}
  // _RLM9100 restores the selected weapon from its native CPU mirror.
  // Updating only GSU WeaponNext would be overwritten when leaving pause.
  static void SelectWeapon(TitleMenuInputCode.Code c,int value){Word(c,"WeaponNext",value);Store(c,0x7e0712,value);}
  static void Byte(TitleMenuInputCode.Code c,string name,int value){c.Emit(0xe2,0x20,0xa9,(byte)value);Long(c,0x8f,0x700000+Ram.Address(name));c.Emit(0xc2,0x20);}
  static void Heal(TitleMenuInputCode.Code c,string done){Long(c,0xbf,0x700020);c.Word(0xc9,100);c.If(0xb0,done);c.Word(0xa9,100);Long(c,0x9f,0x700020);c.Mark(done);}
  static void Ammo(TitleMenuInputCode.Code c,int scale){Word(c,"WeaponBullets",200*scale);Word(c,"WeaponShells",50*scale);Word(c,"WeaponRockets",50*scale);Word(c,"WeaponCells",300*scale);}
  public static byte[] Bridge(int address){return new byte[]{0x20,(byte)address,(byte)(address>>8)};}
  public static byte[] Build(int address,bool enabled,int ticks){
   Bin.Require(address>=0x1f0000&&address+Size<=0x200000&&ticks>=1&&ticks<=32767,"Pause cheat helper must fit bank5f; powerups use1..32767 ticks.");
   var c=new TitleMenuInputCode.Code(address&65535);
   c.Emit(0x08,0xc2,0x30,0xda,0x5a);
   if(enabled){
    // Read only SFR low: reading3031 would acknowledge a pending GSU IRQ.
    c.Emit(0xe2,0x20);Read(c,0x003030);c.Emit(0x89,0x20,0xc2,0x20);c.If(0xd0,"native");
    Read(c,0x7e06b3);c.Word(0x29,255);c.If(0xd0,"native");
    Read(c,0x7e06b1);c.Word(0x29,0x30);c.Word(0xc9,0x30);c.If(0xd0,"release");
    Read(c,0x7e06b1);Long(c,0x4f,0x7e0088);c.Word(0x29,0xfff0);c.If(0xf0,"swallow");
    Read(c,0x7e06b1);c.Word(0x29,0xfff0);c.Word(0x09,1);Long(c,0x8f,0x7e0088);
    Read(c,0x70002c);c.If(0xd0,"old");Read(c,0x70018c);c.Word(0xc9,0x5a8e);c.If(0x90,"old");c.Word(0xc9,0xffda);c.If(0xb0,"old");c.Word(0x89,1);c.If(0xd0,"old");c.Emit(0xaa);
    Long(c,0xbf,0x700020);c.If(0xf0,"old");c.If(0x30,"old");
    Read(c,0x7e06b1);c.Word(0x29,0xfff0);for(int i=0;i<Chords.Length;i++){c.Word(0xc9,Chords[i]);c.If(0xf0,"action"+(i+1));}c.Jump("old");
    for(int action=1;action<=11;action++){
     c.Mark("action"+action);
     if(action<=2){Read(c,0x700047);c.Word(0x29,255);c.If(0xf0,"ammo"+action);Ammo(c,2);c.Jump("equipment"+action);c.Mark("ammo"+action);Ammo(c,1);c.Mark("equipment"+action);Word(c,"PlayerArmor",200);Byte(c,"PlayerArms",255);if(action==2)Byte(c,"PlayerKeys",63);}
     else if(action==3){Read(c,0x7001d9);c.Word(0x29,255);c.Word(0x09,8);c.Emit(0xe2,0x20);Long(c,0x8f,0x7001d9);c.Emit(0xc2,0x20);SelectWeapon(c,6);}
     else if(action==4)Byte(c,"ComputerMap",1);
     else if(action==10)Heal(c,"healthy10");
     else if(action==11)Word(c,"PlayerArmor",200);
     else{string timer=action==5?"RadCount":action==6?"InvisibleCount":action==7?"InvulnerableCount":action==8?"LightGoggles":"BerserkCount";Word(c,timer,ticks);if(action==5)Word(c,"RLRGB",2);if(action==7){Word(c,"PlayerFaceAnim0",0xe8b8);Word(c,"PlayerFaceAnim",0xe8b8);Word(c,"PlayerFaceCount",1);}if(action==9){Word(c,"Berserk",ticks);Heal(c,"healthy9");SelectWeapon(c,0);Word(c,"RLRGB",4);}}
     c.Jump("old");
    }
    c.Mark("release");Read(c,0x7e0088);c.Word(0x89,1);c.If(0xf0,"native");Read(c,0x7e06b1);c.Word(0x29,0xfff0);c.If(0xf0,"cleared");c.Word(0x09,1);c.Mark("cleared");Long(c,0x8f,0x7e0088);c.Jump("old");
    c.Mark("swallow");Read(c,0x7e06b1);c.Word(0x29,0xfff0);c.Word(0x09,1);Long(c,0x8f,0x7e0088);
    c.Mark("old");c.Emit(0x7a,0xfa,0x28);Read(c,0x7e0088);c.Emit(0x60);
   }
   c.Mark("native");c.Emit(0x7a,0xfa,0x28);Read(c,0x7e06b1);c.Emit(0x60);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Pause cheat helper exceeds its reservation.");var result=Enumerable.Repeat((byte)0xea,Size).ToArray();Buffer.BlockCopy(c.Bytes.ToArray(),0,result,0,c.Bytes.Count);return result;
  }
 }
}
