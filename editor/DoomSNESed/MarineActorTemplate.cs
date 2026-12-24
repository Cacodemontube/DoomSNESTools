using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Development Marine visual/state template. Uses a new movable definition;
 // no original species or sprite is replaced. Public authoring/weapon/friendly
 // dispatch and owned-module integration are not implemented by this builder.
 public sealed class MarineActorProgram {
  public int Address,OldScripts,NewScripts,ScriptLength,InternalPointers;public int SoundCount=107;
  public byte[] Bytes;
  public int[] Relocations;
  public MarineActorProgram Relocate(int address){return Relocate(address,SoundCount);}
  internal MarineActorProgram Relocate(int address,int soundCount){Bin.Require(soundCount>=107&&soundCount<=120,"Invalid actor program sound context.");
   Bin.Require(Bytes!=null&&Relocations!=null&&ScriptLength>0&&Bytes.Length==25+ScriptLength&&NewScripts==Address+25,"Incomplete actor program relocation metadata.");
   Bin.Require(address>=0x1f0000&&address<=0x200000-Bytes.Length,"Actor program relocation exceeds bank5F.");
   var occupied=new HashSet<int>();var copy=(byte[])Bytes.Clone();
   foreach(int offset in Relocations){
    Bin.Require(offset>=0&&offset+1<Bytes.Length&&occupied.Add(offset)&&occupied.Add(offset+1),"Overlapping actor program relocation fields.");
    int target=0x1f0000+Bin.U16(Bytes,offset);
    Bin.Require(target>=NewScripts&&target<NewScripts+ScriptLength,"Actor program link leaves its owned scripts.");
    Bin.W16(copy,offset,address+target-Address);
   }
   Bin.Require(Relocations.Length==InternalPointers+3&&new[]{4,6,9}.All(p=>Relocations.Contains(p)),"Actor program relocation manifest is incomplete.");
   foreach(int field in new[]{15,17,19,21,23}){int voice=Bin.U16(Bytes,field);Bin.Require(voice==(int)ActorVoice.None||voice<0xfe00||voice>=0xff00||voice<0xfe00+soundCount,"Actor direct sound exceeds its context.");}ActorWeaponProfile.Read(this);ActorFollowupProfile.Read(this,soundCount);ActorMovementProfile.LedgeDrop(this);
   return new MarineActorProgram{SoundCount=soundCount,Address=address,OldScripts=OldScripts,NewScripts=address+25,ScriptLength=ScriptLength,InternalPointers=InternalPointers,Bytes=copy,Relocations=(int[])Relocations.Clone()};
  }
 }
 public static class MarineActorTemplate {
  public static int Frame(int soldier){int[] frames={0,3,6,9,12,15,18,21,22,23,24,25};Bin.Require(soldier>=26&&soldier<38,"Marine template references an unsupported Soldier frame.");return frames[soldier-26];}
  public static MarineActorProgram Build(byte[] source,int address){
   EnemyEngine.Verify(source);var soldier=EnemyEngine.Enemies[0];var frameLists=Enum.GetValues(typeof(EnemyPose)).Cast<EnemyPose>().SelectMany(p=>EnemyAnimation.Read(source,soldier,p)).GroupBy(f=>f.Address).Select(g=>g.First()).ToArray();int oldStart=0x1f0000+Bin.U16(source,soldier.Address+4)-6,oldEnd=EnemyAnimation.Read(source,soldier,EnemyPose.Death).Last().Address+2;
   Bin.Require(oldStart>=0x1fd000&&oldEnd>oldStart&&oldEnd-oldStart<512&&frameLists.All(f=>f.Address>=oldStart&&f.Address+2<=oldEnd),"Soldier state/animation layout differs.");int length=oldEnd-oldStart,newScripts=address+25;Bin.Require(address>=0x1f0000&&(address&65535)+25+length<=65536,"Marine state data exceeds bank5F.");byte[] data=new byte[25+length];Buffer.BlockCopy(source,soldier.Address,data,0,25);Buffer.BlockCopy(source,oldStart,data,25,length);int internalPointers=0;var occupied=new HashSet<int>();
   var relocations=new List<int>{4,6,9};
   for(int p=oldStart;p+1<oldEnd;p++){int target=0x1f0000+Bin.U16(source,p);if(target<oldStart||target>=oldEnd)continue;Bin.Require(!occupied.Contains(p)&&!occupied.Contains(p+1),"Overlapping state pointers in Marine template.");occupied.Add(p);occupied.Add(p+1);relocations.Add(25+p-oldStart);Bin.W16(data,25+p-oldStart,newScripts+target-oldStart);internalPointers++;}
   foreach(int offset in new[]{4,6,9}){int target=0x1f0000+Bin.U16(source,soldier.Address+offset);Bin.Require(target>=oldStart&&target<oldEnd,"Soldier movable data references an external state.");Bin.W16(data,offset,newScripts+target-oldStart);}
   foreach(var frame in frameLists){Bin.Require(!occupied.Contains(frame.Address)&&!occupied.Contains(frame.Address+1),"Animation pixels overlap a state pointer.");data[25+frame.Address-oldStart+1]=(byte)Frame(frame.Sprite);}
   Bin.W16(data,0,100);Bin.W16(data,17,0xfe14);Bin.W16(data,15,(int)ActorVoice.Noway);Bin.W16(data,21,(int)ActorVoice.PlayerPain);Bin.W16(data,23,(int)ActorVoice.PlayerDeath);return ActorDeathSafety.Safe(source,new MarineActorProgram{Address=address,OldScripts=oldStart,NewScripts=newScripts,ScriptLength=length,InternalPointers=internalPointers,Bytes=data,Relocations=relocations.ToArray()});
  }
 }
}



