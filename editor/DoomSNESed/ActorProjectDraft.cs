using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Address-independent editing snapshot. Native programs carry a relocation
 // manifest; movement vectors are copied separately so source-species edits
 // cannot change the draft. The authoring UI/export adapter uses this model.
 public sealed class ActorDraftEntry {
  public string Name;public byte[] Definition,Movement;public MarineActorProgram Program;
 }
 public sealed class ActorProjectDraft {
  public int Version=1;public int SpriteCount;public List<ActorDraftEntry> Actors=new List<ActorDraftEntry>();public int[] SourceTypes;public int[] SceneryActors;public ActorBehaviorState Behavior;public int[] Projectiles;
  static byte[] Copy(byte[] data){return data==null?null:(byte[])data.Clone();}
  public int[] EnsureProjectiles(byte[] source){if(Projectiles==null)Projectiles=ActorProjectileState.FromSource(source);ActorProjectileState.Validate(Projectiles);return Projectiles;}
  public ActorBehaviorState EnsureBehavior(byte[] source){if(Behavior==null)Behavior=ActorBehaviorState.FromSource(source);Behavior.Validate();return Behavior;}
  public static ActorProjectDraft Import(byte[] source) {
   var result=new ActorProjectDraft();if(ActorProjectileOwnedFormat.Find(source)!=null)result.Projectiles=ActorProjectileState.FromSource(source);var behavior=ActorBehaviorOwnedFormat.Find(source);if(behavior!=null)result.Behavior=ActorBehaviorOwnedFormat.Read(Bin.Slice(source,EnemyLedges.Start,256),behavior.Data,behavior.InitialAddress+16);var module=ActorModule.Find(source);if(module==null)return result;
   byte[][] movement=ActorMovementAllocation.Capture(source);
   for(int i=0;i<module.Actors.Length;i++){var actor=module.Actors[i];result.Actors.Add(new ActorDraftEntry{Name=actor.Name,Definition=Copy(actor.Definition),Movement=Copy(movement[i]),Program=actor.Program.Relocate(actor.Program.Address)});if(actor.ScenerySource!=0){if(result.SceneryActors==null)result.SceneryActors=new int[70];result.SceneryActors[actor.ScenerySource]=70+i;}}return result;
  }
  public AdditionalActorDefinition[] Definitions() {
   Bin.Require(Version==1&&Actors!=null&&Actors.Count<=186,"Unsupported actor draft version/count.");
   return Actors.Select((a,index)=>{Bin.Require(a!=null&&a.Program!=null&&a.Movement!=null&&a.Movement.Length==64,"Incomplete actor draft.");int origin=SceneryActors==null?-1:Array.FindIndex(SceneryActors,type=>type==70+index);return new AdditionalActorDefinition{Name=a.Name,ScenerySource=origin<0?0:origin,Definition=Copy(a.Definition),Program=a.Program.Relocate(a.Program.Address)};}).ToArray();
  }
  public void Validate(byte[] source) {Validate(source,ActorSoundContext.Declared(source));}
  internal void Validate(byte[] source,int soundCount) {
   Bin.Require(SpriteCount==0||SpriteCount>=232&&SpriteCount<=256,"Invalid actor sprite context.");
   if(Behavior!=null)Behavior.Validate();if(Projectiles!=null){ActorProjectileState.Validate(Projectiles);if(Projectiles.Contains(ActorBarrelBlast.Definition))ActorBarrelBlast.Verify(source);}
   var definitions=Definitions();var sourceModule=ActorModule.Find(source);int pickupCount=sourceModule==null?0:sourceModule.Pickups.Length;Bin.Require(definitions.Length+pickupCount<=186,"Additional actors and weapon pickups exceed the 256 object types.");if(definitions.Length>0)ActorModule.Build(source,0x1f0000,definitions,SpriteCount,soundCount);
   foreach(var actor in Actors)for(int mode=0;mode<2;mode++){
    int speed=actor.Movement[mode*32];Bin.Require(speed<=127&&actor.Movement.Skip(mode*32).Take(32).SequenceEqual(EnemyEngine.Velocities(speed)),"Actor draft movement vectors differ from the native format.");
   }
   Bin.Require(SceneryActors==null||SceneryActors.Length==70&&SceneryActors.Select((v,i)=>v==0||i>=49&&i<=63&&v>=70&&v<70+Actors.Count).All(v=>v),"Scenery conversion references a missing actor or unsupported object.");
   int original=SourceCount(source);Bin.Require(SourceTypes==null||SourceTypes.Length==original&&SourceTypes.All(t=>t==0||t>=5&&t<64||t>=70&&t<70+Actors.Count),"Actor source-placement mapping differs from the draft.");
  }
  static int SourceCount(byte[] source){var original=ActorModule.Find(source);return original==null?0:original.Actors.Length;}
  public void ApplySourceMaps(byte[] source,IEnumerable<Map> maps){ApplySourceMaps(source,maps,ActorSoundContext.Declared(source));}
  internal void ApplySourceMaps(byte[] source,IEnumerable<Map> maps,int soundCount){Validate(source,soundCount);var sourceModule=ActorModule.Find(source);int oldActorCount=sourceModule==null?0:sourceModule.ActorCount,pickupCount=sourceModule==null?0:sourceModule.Pickups.Length;foreach(var map in maps)foreach(var thing in map.Things){int original=thing.Type,type=original;bool pickup=original>=70+oldActorCount&&original<70+oldActorCount+pickupCount;if(pickup)type=original+Actors.Count-oldActorCount;else if(original>=49&&original<=63&&SceneryActors!=null&&SceneryActors[original]!=0)type=SceneryActors[original];else if(SourceTypes!=null&&original>=70&&original<70+SourceTypes.Length)type=SourceTypes[original-70];if(type!=original){thing.Type=type;thing.Flags=(pickup?0x88:type<=14||type>=70?0xe8:type==49?0xa8:0x80)|(thing.Flags&7);if(type==0)thing.Flags|=7;}}}
  internal void ApplySceneryMaps(byte[] source,IEnumerable<Map> maps,int soundCount){Validate(source,soundCount);if(SceneryActors==null)return;foreach(var map in maps)foreach(var thing in map.Things)if(thing.Type>=49&&thing.Type<=63&&SceneryActors[thing.Type]!=0){thing.Type=SceneryActors[thing.Type];thing.Flags=0xe8|(thing.Flags&7);}}
  public int ConvertScenery(byte[] source,int objectType,string name){return ConvertScenery(source,objectType,name,ActorSoundContext.Declared(source));}
  internal int ConvertScenery(byte[] source,int objectType,string name,int soundCount){
   Validate(source,soundCount);Bin.Require(objectType>=49&&objectType<=63,"Choose a barrel or scenery object (49..63).");Bin.Require(SceneryActors==null||SceneryActors[objectType]==0,"This scenery type is already converted. Edit its added actor instead.");int address=ActorObjectTables.DefinitionAddress(source,objectType),sprite=source[address+4],count=SpriteCount==0?(SpriteCatalogHooks.FindDirectory(source)==null?232:SpriteCatalogHooks.FindDirectory(source).Count):SpriteCount;Bin.Require(sprite<count,"This object's artwork is outside the sprite catalog.");var priorBehavior=Behavior;var priorMap=SceneryActors;var priorProjectiles=Projectiles;int actorType=AddBlank(source,name,soundCount);
   try{var actor=Actors[actorType-70];actor.Program=ActorSpriteFrames.Remap(source,actor.Program,id=>sprite,count);actor.Definition=Bin.Slice(source,address,5);Bin.W16(actor.Definition,0,0x0402|(Bin.U16(actor.Definition,0)&0x1800));var mapping=SceneryActors==null?new int[70]:(int[])SceneryActors.Clone();mapping[objectType]=actorType;SceneryActors=mapping;
    if(objectType==49){ActorAttackProgram.SetCloseMelee(source,actor.Program,true);ActorAttackChoices.Set(source,this,actorType-70,true,ActorNativeAttack.BarrelExplosion);ActorAttackChoices.Set(source,this,actorType-70,false,ActorNativeAttack.BarrelExplosion);ActorDeathBehaviors.Set(source,Actors[actorType-70].Program,ActorDeathBehavior.BarrelExplosion);}
    Validate(source,soundCount);return actorType;}catch{Actors.RemoveAt(Actors.Count-1);Behavior=priorBehavior;SceneryActors=priorMap;Projectiles=priorProjectiles;throw;}
  }
  public int AddMarine(byte[] source,string name) {return AddMarine(source,name,ActorSoundContext.Declared(source));}
  internal int AddMarine(byte[] source,string name,int soundCount) {
   Validate(source,soundCount);Bin.Require(Actors.Count<186,"Native actor IDs are full (maximum256 total types).");
   var program=MarineActorTemplate.Build(source,0x1f5000);int address=EnemyEngine.MovementTable(source,Bin.U16(program.Bytes,2));
   var candidate=new ActorDraftEntry{Name=name,Definition=Bin.Slice(source,ActorObjectTables.DefinitionBase(source)+6*5,5),Movement=Bin.Slice(source,address,64),Program=program};
   Actors.Add(candidate);try{Validate(source,soundCount);}catch{Actors.RemoveAt(Actors.Count-1);throw;}return 69+Actors.Count;
  }
  // A native state graph is retained so every pose/attack remains authorable.
  // One health point keeps a live object; zero speed/damage and Docile mode
  // provide an inert starting point without unsafe null callback pointers.
  public int AddBlank(byte[] source,string name){return AddBlank(source,name,ActorSoundContext.Declared(source));}
  internal int AddBlank(byte[] source,string name,int soundCount){
   Validate(source,soundCount);Bin.Require(Actors.Count<186,"Native actor IDs are full (maximum256 total types).");var program=NativeActorTemplate.Build(source,EnemyEngine.Enemies[0],0x1f5000);
   Bin.W16(program.Bytes,0,1);program.Bytes[8]=0;Bin.W16(program.Bytes,11,0);Bin.W16(program.Bytes,13,0);foreach(int field in new[]{15,17,19,21,23})Bin.W16(program.Bytes,field,(int)ActorVoice.None);
   program=ActorSpriteFrames.Remap(source,program,id=>0,SpriteCount==0?232:SpriteCount);var candidate=new ActorDraftEntry{Name=name,Definition=Bin.Slice(source,ActorObjectTables.DefinitionBase(source)+6*5,5),Movement=new byte[64],Program=program};var prior=Behavior;var behavior=(Behavior??ActorBehaviorState.FromSource(source)).Clone();behavior.Modes[70+Actors.Count]=(byte)EnemyBehaviorMode.Docile;Array.Clear(behavior.Targets[70+Actors.Count],0,32);Actors.Add(candidate);Behavior=behavior;
   try{Validate(source,soundCount);}catch{Actors.RemoveAt(Actors.Count-1);Behavior=prior;throw;}return 69+Actors.Count;
  }
  public int AddEnemy(byte[] source,EnemyDefinition enemy,string name){return AddEnemy(source,enemy,name,ActorSoundContext.Declared(source));}
  internal int AddEnemy(byte[] source,EnemyDefinition enemy,string name,int soundCount){
   Validate(source,soundCount);Bin.Require(Actors.Count<186,"Native actor IDs are full (maximum256 total types).");var program=NativeActorTemplate.Build(source,enemy,0x1f5000);
   var candidate=new ActorDraftEntry{Name=name,Definition=Bin.Slice(source,ActorObjectTables.DefinitionBase(source)+(enemy.Index+6)*5,5),Movement=Bin.Slice(source,EnemyEngine.MovementTable(source,Bin.U16(program.Bytes,2)),64),Program=program};
   Actors.Add(candidate);try{Validate(source,soundCount);}catch{Actors.RemoveAt(Actors.Count-1);throw;}return 69+Actors.Count;
  }
  public int Usage(int type,IEnumerable<Map> maps) {return maps.Sum(m=>m.Things.Count(t=>t.Type==type));}
  public void Remove(byte[] source,int type,IList<Map> maps,int? replacement) {Remove(source,type,maps,replacement,ActorSoundContext.Declared(source));}
  internal void Remove(byte[] source,int type,IList<Map> maps,int? replacement,int soundCount) {
   Validate(source,soundCount);int index=type-70;Bin.Require(index>=0&&index<Actors.Count,"Choose an added actor to remove.");
   Bin.Require(maps!=null&&maps.All(m=>m!=null&&m.Things!=null),"Actor removal needs the complete project map list.");
   if(replacement.HasValue)Bin.Require(replacement.Value!=type&&(replacement.Value==0||replacement.Value>=5&&replacement.Value<64||replacement.Value>=70&&replacement.Value<70+Actors.Count),"Choose a surviving placeable replacement type.");
   Bin.Require(replacement.HasValue||Usage(type,maps)==0,"This actor is still placed in maps. Choose a replacement before removing it.");
   // All validation precedes mutation. IDs above the removed row follow the
   // compact native table and their map instances are remapped together.
   var behavior=Behavior==null?null:Behavior.RemoveAddedType(type,replacement);var projectiles=Projectiles==null?null:ActorProjectileState.Remove(Projectiles,type);
   int flags=0;if(replacement.HasValue){int value=replacement.Value;var template=maps.SelectMany(m=>m.Things).FirstOrDefault(t=>t.Type==value);flags=template==null?(value<=14||value>=70?0xe8:value==49?0xa8:0x80):template.Flags&0xe8;}
   foreach(var map in maps)foreach(var thing in map.Things){int value=thing.Type;if(value==type){value=replacement.Value;thing.Flags=flags|(thing.Flags&7);if(value==0)thing.Flags|=7;}if(value>type&&value>=70)value--;thing.Type=value;}
   Actors.RemoveAt(index);Behavior=behavior;Projectiles=projectiles;if(SceneryActors!=null)SceneryActors=SceneryActors.Select(value=>value==type?0:value>type?value-1:value).ToArray();
   SourceTypes=(SourceTypes??Enumerable.Range(70,SourceCount(source)).ToArray()).Select(value=>{if(value==type)value=replacement.GetValueOrDefault(6);return value>type&&value>=70?value-1:value;}).ToArray();
  }
  public int ModuleBytes(byte[] source){return ModuleBytes(source,ActorSoundContext.Declared(source));}
  internal int ModuleBytes(byte[] source,int soundCount){Validate(source,soundCount);return Actors.Count==0?0:ActorModule.Build(source,0x1f0000,Definitions(),SpriteCount,soundCount).Length;}
  public int IndependentMovementBytes {get{return Actors==null||Actors.Count==0?0:48+Actors.Count*64;}}
 }
}



