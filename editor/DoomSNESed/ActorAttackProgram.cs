using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 [System.ComponentModel.TypeConverter(typeof(ActorNativeAttackConverter))]
 public enum ActorNativeAttack {BarrelExplosion=-4,BFG=-3,Plasma=-2,NotAvailable=-1,Melee=0x99a2,Hitscan=0x99cd,SoundOnly=0x99f0,Rocket=0x99f5,BaronFireball=0x99fe,CacodemonFireball=0x9a04,ImpFireball=0x9a0a}
 public static class ActorAttackProgram {
  static int Offset(MarineActorProgram program,int pointer,int length){int offset=0x1f0000+pointer-program.Address;Bin.Require(offset>=25&&offset<=program.Bytes.Length-length,"Actor attack pointer escapes its independent program.");return offset;}
  internal static int Start(byte[] source,MarineActorProgram program){
   program.Relocate(program.Address);EnemyEngine.Verify(source);
   int soldierSleep=0x1f0000+Bin.U16(source,EnemyEngine.Enemies[0].Address+4),soldierAwake=0x1f0000+Bin.U16(source,soldierSleep-2),demonSleep=0x1f0000+Bin.U16(source,EnemyEngine.Enemies[3].Address+4),demonAwake=0x1f0000+Bin.U16(source,demonSleep-2);
   int move=Bin.U16(source,soldierAwake+6),close=Bin.U16(source,demonAwake+2),sleep=Offset(program,Bin.U16(program.Bytes,4),2);Bin.Require(sleep>=31,"Actor sleep state lacks its awake pointer.");int awake=Offset(program,Bin.U16(program.Bytes,sleep-2),2),start=-1;
   for(int i=0;i<40&&awake+i+4<=program.Bytes.Length;i+=2){int op=Bin.U16(program.Bytes,awake+i);if(op==move||op==close){start=Offset(program,Bin.U16(program.Bytes,awake+i+2),1);break;}}
   Bin.Require(start>=25,"Actor attack animation was not found.");return start;
  }
  public static List<EnemyAttackCall> Calls(byte[] source,MarineActorProgram program){
   return Parse(source,program,false,null);
  }
  public static List<EnemyAttackCall> Events(byte[] source,MarineActorProgram program){return Parse(source,program,true,null);}
  public static List<int> RefireOperands(byte[] source,MarineActorProgram program){var fields=new List<int>();Parse(source,program,false,fields);return fields;}
  static List<EnemyAttackCall> Parse(byte[] source,MarineActorProgram program,bool includeSounds,List<int> refires){
   var calls=new List<EnemyAttackCall>();int p=Start(source,program);
   for(int guard=0;guard<256;guard++){
    Bin.Require(p>=25&&p<program.Bytes.Length,"Actor attack animation exceeds its program.");int op=program.Bytes[p++];
    if(op==0x80){Bin.Require(p+2<=program.Bytes.Length&&calls.Count>0,"Attack jump is truncated or has no queued action.");Offset(program,Bin.U16(program.Bytes,p),1);return calls;}
    if(op>0&&op<128){Bin.Require(p<program.Bytes.Length,"Truncated attack frame.");p++;continue;}
    Bin.Require(op==0x81&&p+2<=program.Bytes.Length,"Unknown actor attack animation command.");int queue=Bin.U16(program.Bytes,p);p+=2;if(queue==ActorRefireCallbackCode.NearAddress){Bin.Require(p<=program.Bytes.Length-2&&program.Relocations.Contains(p),"Refire callback operand lacks relocation ownership.");Offset(program,Bin.U16(program.Bytes,p),1);if(refires!=null)refires.Add(p);p+=2;continue;}Bin.Require(queue==0x9092||queue==0x90a5,"Unknown actor attack queue.");var call=new EnemyAttackCall{Primary=p,Secondary=queue==0x90a5?p+2:-1};int bytes=queue==0x9092?2:4;Bin.Require(p<=program.Bytes.Length-bytes,"Truncated queued attack.");bool independent=Bin.U16(program.Bytes,p)==ActorFollowupSoundCode.NearAddress;Bin.Require(!independent||call.Secondary<0&&ActorFollowupProfile.Read(program)>=0,"Independent follow-up action lacks owned sound metadata.");if(!independent)Validate(Bin.U16(program.Bytes,p));if(call.Secondary>=0)Validate(Bin.U16(program.Bytes,p+2));bool sound=independent||Bin.U16(program.Bytes,p)==(int)ActorNativeAttack.SoundOnly&&call.Secondary<0;if(sound&&!independent)Bin.Require(Bin.Matches(source,0x19f0,new byte[]{0xa1,0x13,0xff,0x6d,0x99,0xf0}),"Unsupported native actor sound-only entry.");if(includeSounds||!sound)calls.Add(call);p+=bytes;
   }
   throw new System.IO.InvalidDataException("Actor attack animation did not terminate.");
  }
  static void Validate(int value){Bin.Require(value>=0&&Enum.IsDefined(typeof(ActorNativeAttack),value),"Choose a supported native actor attack.");}
  static void Splice(MarineActorProgram program,int at,int remove,byte[] insert){
   int add=insert==null?0:insert.Length,delta=add-remove;byte[] before=program.Bytes;
   Bin.Require(at>=25&&remove>=0&&at<=before.Length-remove&&program.Address+before.Length+delta<=0x200000,"Actor attack resize exceeds its native program bank.");
   foreach(int field in program.Relocations){int target=0x1f0000+Bin.U16(before,field)-program.Address;Bin.Require(field+1<at||field>=at+remove,"Removed attack bytes overlap a state pointer.");Bin.Require(target<at||target>=at+remove,"State pointer targets a removed attack operand.");}
   var bytes=new byte[before.Length+delta];Buffer.BlockCopy(before,0,bytes,0,at);if(add>0)Buffer.BlockCopy(insert,0,bytes,at,add);Buffer.BlockCopy(before,at+remove,bytes,at+add,before.Length-at-remove);
   var fields=new int[program.Relocations.Length];for(int i=0;i<fields.Length;i++){int field=program.Relocations[i],target=0x1f0000+Bin.U16(before,field)-program.Address;fields[i]=field>=at+remove?field+delta:field;if(target>=at+remove)target+=delta;Bin.W16(bytes,fields[i],program.Address+target);}
   program.Bytes=bytes;program.Relocations=fields;program.ScriptLength+=delta;program.Relocate(program.Address);
  }
  public static bool CloseMelee(byte[] source,MarineActorProgram program){var calls=Calls(source,program);return calls.Count>0&&calls.All(c=>c.Secondary>=0);}
  public static void SetCloseMelee(byte[] source,MarineActorProgram program,bool enabled){
   var work=program.Relocate(program.Address);var calls=Calls(source,work);
   foreach(var call in calls.OrderByDescending(c=>c.Primary)){
    if(enabled&&call.Secondary<0){byte[] far=Bin.Slice(work.Bytes,call.Primary,2);Splice(work,call.Primary+2,0,far);Bin.W16(work.Bytes,call.Primary-2,0x90a5);}
    else if(!enabled&&call.Secondary>=0){int far=Bin.U16(work.Bytes,call.Secondary);Bin.W16(work.Bytes,call.Primary,far);Bin.W16(work.Bytes,call.Primary-2,0x9092);Splice(work,call.Secondary,2,null);}
   }
   if(enabled)Set(source,work,false,ActorNativeAttack.Melee);Calls(source,work);work.Relocate(work.Address);
   program.Bytes=work.Bytes;program.Relocations=work.Relocations;program.ScriptLength=work.ScriptLength;
  }
  public static ActorNativeAttack Get(byte[] source,MarineActorProgram program,bool secondary){var call=Calls(source,program)[0];int offset=secondary?call.Secondary:call.Primary;return offset<0?ActorNativeAttack.NotAvailable:(ActorNativeAttack)Bin.U16(program.Bytes,offset);}
  public static void Set(byte[] source,MarineActorProgram program,bool secondary,ActorNativeAttack attack){
   Validate((int)attack);Bin.Require(attack!=ActorNativeAttack.SoundOnly,"Sound-only is an internal weapon callback.");var calls=Calls(source,program);Bin.Require(!secondary||calls.All(c=>c.Secondary>=0),"This actor has one attack action.");var changed=(byte[])program.Bytes.Clone();
   foreach(var call in calls){int p=secondary?call.Secondary:call.Primary;Bin.Require(!program.Relocations.Any(r=>r<=p+1&&r+1>=p),"Attack operand overlaps a script relocation.");Bin.W16(changed,p,(int)attack);}
   int sound=attack==ActorNativeAttack.Melee?17:attack==ActorNativeAttack.Hitscan?19:-1;
   int damage=attack==ActorNativeAttack.Melee?11:attack==ActorNativeAttack.Hitscan?13:-1;
   if(damage>=0&&Bin.U16(changed,damage)==0)Bin.W16(changed,damage,WeaponDamage.Get(new EngineSettings(),source,attack==ActorNativeAttack.Melee?0:1,false));
   if(sound>=0&&!EnemySounds.IsProgram(Bin.U16(changed,sound))&&!ActorSounds.Direct(Bin.U16(changed,sound)))Bin.W16(changed,sound,attack==ActorNativeAttack.Melee?(int)EnemySound.ClawAttack:(int)EnemySound.Pistol);
   program.Bytes=changed;
  }
 }
}


