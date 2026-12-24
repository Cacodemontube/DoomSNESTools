using System;using System.Linq;
namespace DoomSNESed {
 // Native Soldier/Sergeant corpses are pickups indexed by their original type.
 // Added types have no entry in that fixed table. Keep their ordinary corpse
 // finalization, without entering the native ammunition-drop pickup path.
 internal static class ActorDeathSafety {
  internal static int CallbackOffset(MarineActorProgram program){
   var b=program.Bytes;int state=0x1f0000+Bin.U16(b,9)-program.Address;Bin.Require(state>=25&&state<=b.Length-6,"Added actor damage state exceeds its program.");int p=0x1f0000+Bin.U16(b,state+4)-program.Address,callback=-1;
   for(int guard=0;guard<256;guard++){Bin.Require(p>=25&&p<b.Length,"Added actor death animation exceeds its program.");int op=b[p++];if(op==0x81){Bin.Require(callback<0&&p<=b.Length-2,"Unknown added actor death callback sequence.");callback=p;p+=2;continue;}Bin.Require(op>0&&op<128&&p<b.Length,"Unknown added actor death animation.");p++;if(callback>=0){Bin.Require(!program.Relocations.Any(field=>field==callback||field==callback-1||field==callback+1),"Added actor death callback overlaps an internal state link.");return callback;}}
   throw new System.IO.InvalidDataException("Added actor death animation did not terminate.");
  }
  static int Native(byte[] source,EnemyDefinition enemy){int last=EnemyAnimation.Read(source,enemy,EnemyPose.Death).Last().Address;Bin.Require(source[last-3]==0x81,"Native enemy death callback layout differs.");return Bin.U16(source,last-2);}
  internal static int[] Actions(byte[] source){NativeActorDeathCallbacks.Verify(source);return new[]{NativeActorDeathCallbacks.Pickup,NativeActorDeathCallbacks.Get(source,ActorDeathBehavior.OrdinaryCorpse)};}
  internal static MarineActorProgram Safe(MarineActorProgram program,int[] actions){int field=CallbackOffset(program);if(Bin.U16(program.Bytes,field)!=actions[0])return program;var next=program.Relocate(program.Address);Bin.W16(next.Bytes,field,actions[1]);return next;}
  internal static MarineActorProgram Safe(byte[] source,MarineActorProgram program){return Safe(program,Actions(source));}
  internal static int Normalize(Rom rom){
   var draft=rom.Project.ActorDraft;if(draft==null||draft.Actors.Count==0)return 0;
   var actions=Actions(rom.Bytes);
   // Validate every actor before committing replacements. An invalid later
   // program must not leave an otherwise failed export with a partly edited draft.
   var programs=draft.Actors.Select((entry,index)=>{
    var program=Safe(entry.Program,actions);
    // Older converter versions gave barrels an inert, silent death copied
    // from the blank-actor template. Upgrade only that recognizable default;
    // authored death artwork, sounds and callbacks remain user choices.
    if(draft.SceneryActors!=null&&draft.SceneryActors[49]==70+index&&Bin.U16(program.Bytes,23)==(int)ActorVoice.None&&Bin.U16(program.Bytes,CallbackOffset(program))==actions[1]){
     int sprite=rom.Bytes[ActorObjectTables.DefinitionAddress(rom.Bytes,49)+4];
     if(ActorSpriteFrames.Frames(rom.Bytes,program,EnemyPose.Death).All(frame=>frame.Sprite==sprite)){
      var replacement=program.Relocate(program.Address);ActorDeathBehaviors.Set(rom.Bytes,replacement,ActorDeathBehavior.BarrelExplosion);program=replacement;
     }
    }
    return program;
   }).ToArray();
   int changed=0;for(int i=0;i<programs.Length;i++)if(!Object.ReferenceEquals(programs[i],draft.Actors[i].Program)){draft.Actors[i].Program=programs[i];changed++;}
   return changed;
  }
 }
}

