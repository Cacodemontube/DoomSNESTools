using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class ActorSpriteFrames {
  static int Offset(MarineActorProgram program,int field){Bin.Require(field>=0&&field<=program.Bytes.Length-2,"Actor frame pointer field exceeds its program.");int offset=0x1f0000+Bin.U16(program.Bytes,field)-program.Address;Bin.Require(offset>=25&&offset<program.Bytes.Length,"Actor frame pointer escapes its program.");return offset;}
  public static List<EnemyAnimationFrame> Frames(byte[] source,MarineActorProgram program,EnemyPose pose){
   Bin.Require(Enum.IsDefined(typeof(EnemyPose),pose),"Choose an actor animation pose.");program.Relocate(program.Address);if(pose==EnemyPose.Attack)return ActorAttackTiming.Frames(source,program);
   int p;if(pose==EnemyPose.Idle)p=Offset(program,6);else if(pose==EnemyPose.Walk){int sleep=Offset(program,4);Bin.Require(sleep>=29,"Actor walk state is truncated.");p=Offset(program,sleep-4);}else{int damage=Offset(program,9);p=Offset(program,damage+(pose==EnemyPose.Pain?2:4));}
   bool death=false;var frames=new List<EnemyAnimationFrame>();for(int guard=0;guard<256;guard++){
    Bin.Require(p>=25&&p<program.Bytes.Length,"Actor animation exceeds its program.");int op=program.Bytes[p++];
    if(op==0x80){Bin.Require(frames.Count>0&&program.Relocations.Contains(p),"Actor animation jump lacks frames or relocation ownership.");Offset(program,p);return frames;}
    if(op==0x81){Bin.Require(p<=program.Bytes.Length-2,"Actor animation callback is truncated.");int action=Bin.U16(program.Bytes,p);p+=2;if(pose==EnemyPose.Death){Bin.Require(!death,"Actor death has multiple callbacks.");death=true;continue;}Bin.Require(action==0x9092||action==0x90a5,"Unknown actor pose callback.");p+=action==0x9092?2:4;continue;}
    Bin.Require(op>0&&op<128&&p<program.Bytes.Length,"Unknown actor animation frame.");frames.Add(new EnemyAnimationFrame{Address=p-1,Ticks=op,Sprite=program.Bytes[p++]});if(death)return frames;
   }
   throw new System.IO.InvalidDataException("Actor animation did not terminate.");
  }
  public static void Validate(byte[] source,MarineActorProgram program){var directory=SpriteCatalogHooks.FindDirectory(source);Validate(source,program,directory==null?232:directory.Count);}
  public static void Validate(byte[] source,MarineActorProgram program,int count){Bin.Require(count>=232&&count<=256,"Sprite frame context must contain232..256 frames.");foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose)))foreach(var frame in Frames(source,program,pose))Bin.Require(frame.Sprite<count,"Actor animation references an unavailable sprite frame.");}
  public static MarineActorProgram Remap(byte[] source,MarineActorProgram program,Func<int,int> map,int count){
   Bin.Require(map!=null,"Missing sprite remapping.");var next=program.Relocate(program.Address);var fields=Enum.GetValues(typeof(EnemyPose)).Cast<EnemyPose>().SelectMany(p=>Frames(source,next,p)).Select(f=>f.Address+1).Distinct().ToArray();
   foreach(int field in fields){int sprite=map(next.Bytes[field]);Bin.Require(sprite>=0&&sprite<count&&!next.Relocations.Any(p=>p<=field&&p+1>=field),"Sprite remapping is invalid or overlaps a state link.");next.Bytes[field]=(byte)sprite;}Validate(source,next,count);return next;
  }
  public static void Set(byte[] source,MarineActorProgram program,EnemyPose pose,int index,int sprite){
   var directory=SpriteCatalogHooks.FindDirectory(source);Set(source,program,pose,index,sprite,directory==null?232:directory.Count);
  }
  public static void Set(byte[] source,MarineActorProgram program,EnemyPose pose,int index,int sprite,int count){
   Bin.Require(count>=232&&count<=256&&sprite>=0&&sprite<count,"Choose a sprite frame present in this project.");var next=program.Relocate(program.Address);var frames=Frames(source,next,pose);Bin.Require(index>=0&&index<frames.Count,"Choose an actor animation frame.");int field=frames[index].Address+1;Bin.Require(!next.Relocations.Any(p=>p<=field&&p+1>=field),"Sprite frame overlaps a state link.");next.Bytes[field]=(byte)sprite;Validate(source,next,count);program.Bytes=next.Bytes;
  }
 }
}

