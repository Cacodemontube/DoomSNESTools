using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Private predicate for an animation callback. R12=actor,R11=return.
 // R0=eligible(1/0);R1..R3 scratch;R4..R14/banks/RAM preserved.
 // Eligibility is necessary, not sufficient: native LOS/AI trigger follows.
 public static class ActorRefireEligibilityCode {
  public static byte[] Build(int address,ActorBehaviorState state){
   state.Validate();Bin.Require(address>=0&&address<65536,"Refire predicate address exceeds bank.");var c=new AutomapSectorPolygonCode.Code(address);
   Action<int,int,bool> read=(register,offset,one)=>{c.Emit(0xa0,(byte)offset,(byte)(0x50+register));if(one)c.Emit(0x3d);c.Emit(0x40);};
   Action<int,int,string> aligned=(register,first,label)=>{c.Word(3,first);c.Emit((byte)(0xb0+register),0x10,0x63);c.If(12,"no");c.Word(3,PickupMagnetPoolCode.MovableEnd);c.Emit((byte)(0xb0+register),0x3f,0x63);c.If(13,"no");c.Word(3,38);c.Mark(label);c.Emit(0x20,0xb0);c.If(9,label+"ok");c.Emit(0x20,0x63);c.If(12,"no");c.Jump(label);c.Mark(label+"ok");};
   Action<int> live=register=>{read(register,0,false);c.Emit(0xd0);c.If(9,"no");read(register,4,true);c.Word(3,0xe0);c.Emit(0x20,0x73,0x3f,0x63);c.If(8,"no");read(register,32,false);c.Emit(0x20,0xb0);c.If(9,"no");c.If(11,"no");};
   aligned(12,PickupMagnetPoolCode.MovableStart+38,"sourceAlign");live(12);read(12,5,true);c.Emit(0x20,0x11);c.Word(3,6);c.Emit(0xb1,0x3f,0x63);c.If(12,"no");c.Word(3,15);c.Emit(0xb1,0x3f,0x63);c.If(12,"sourceType");c.Word(3,70);c.Emit(0xb1,0x3f,0x63);c.If(12,"no");c.Mark("sourceType");
   read(12,34,false);c.Emit(0x20,0x12,0xb2,0x3f,0x6c);c.If(9,"no");aligned(2,PickupMagnetPoolCode.MovableStart,"targetAlign");live(2);read(2,5,true);c.Emit(0x20,0x13);
   c.Word(0,PickupMagnetPoolCode.MovableStart);c.Emit(0xb2,0x3f,0x60);c.If(9,"player");c.Word(0,6);c.Emit(0xb3,0x3f,0x60);c.If(12,"no");c.Word(0,15);c.Emit(0xb3,0x3f,0x60);c.If(12,"policy");c.Word(0,70);c.Emit(0xb3,0x3f,0x60);c.If(12,"no");c.Jump("policy");c.Mark("player");c.Emit(0x23,0xb3);c.If(8,"no");
   c.Mark("policy");var groups=new List<byte[]>();for(int type=6;type<256;type++){if(type>=15&&type<70||state.Modes[type]==0)continue;c.Word(0,type);c.Emit(0xb1,0x3f,0x60);if(state.Modes[type]==1)c.If(9,"no");else{int group=groups.FindIndex(b=>b.SequenceEqual(state.Targets[type]));if(group<0){group=groups.Count;groups.Add(state.Targets[type]);}c.If(9,"group"+group);}}
   c.Jump("yes");for(int group=0;group<groups.Count;group++){c.Mark("group"+group);c.Word(0,PickupMagnetPoolCode.MovableStart);c.Emit(0xb2,0x3f,0x60);c.If(9,"no");for(int type=6;type<256;type++)if((type<15||type>=70)&&(groups[group][type/8]&(1<<(type&7)))!=0){c.Word(0,type);c.Emit(0xb3,0x3f,0x60);c.If(9,"yes");}c.Jump("no");}
   c.Mark("yes");c.Word(0,1);c.Jump("return");c.Mark("no");c.Word(0,0);c.Mark("return");c.Emit(0x9b,1);Bin.Require(address+c.Bytes.Count<=65536,"Refire eligibility code exceeds bank.");c.Finish();return c.Bytes.ToArray();
  }
 }
}
