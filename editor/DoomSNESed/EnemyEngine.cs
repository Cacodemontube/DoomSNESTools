using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
    public sealed class EnemyDefinition {
        public int Index,FirstFrame,WalkFrames,AttackFrames,PainFrames,DeathFrames;public string Key,Name;
        public int Address {get{return EnemyEngine.Table+Index*25;}}
        public override string ToString(){return Name;}
    }
    public enum DamageRolls {One=0,Two=1,Four=3,Eight=7,Sixteen=15,ThirtyTwo=31,SixtyFour=63,OneHundredTwentyEight=127,TwoHundredFiftySix=255}
    public enum EnemyMovement {Custom=-1,Slow=0x9b8f,Medium=0x9bcf,Demon=0x9c0f,Fast=0x9c4f}
    public static class EnemyEngine {
        public const int Table=0x1fda45,MovementBankOperand=0x1265;
        public static int MovementTable(byte[] rom,int pointer){int bank=rom[MovementBankOperand];Bin.Require(bank==0||bank==0x5f,"Unmapped GSU movement bank.");return bank==0?(pointer&0x7fff):0x1f0000+pointer;}
        public static readonly EnemyDefinition[] Enemies={
            new EnemyDefinition{Index=0,Key="soldier",Name="Soldier",FirstFrame=26,WalkFrames=4,AttackFrames=2,PainFrames=1,DeathFrames=5},
            new EnemyDefinition{Index=1,Key="sergeant",Name="Sergeant",FirstFrame=39,WalkFrames=4,AttackFrames=2,PainFrames=1,DeathFrames=5},
            new EnemyDefinition{Index=2,Key="trooper",Name="Imp (Trooper)",FirstFrame=51,WalkFrames=4,AttackFrames=3,PainFrames=1,DeathFrames=5},
            new EnemyDefinition{Index=3,Key="demon",Name="Demon",FirstFrame=65,WalkFrames=4,AttackFrames=3,PainFrames=1,DeathFrames=4},
            new EnemyDefinition{Index=4,Key="cacodemon",Name="Cacodemon",FirstFrame=77,WalkFrames=1,AttackFrames=3,PainFrames=2,DeathFrames=4},
            new EnemyDefinition{Index=5,Key="lostsoul",Name="Lost Soul",FirstFrame=87,WalkFrames=2,AttackFrames=2,PainFrames=1,DeathFrames=3},
            new EnemyDefinition{Index=6,Key="baron",Name="Baron of Hell",FirstFrame=95,WalkFrames=4,AttackFrames=3,PainFrames=1,DeathFrames=5},
            new EnemyDefinition{Index=7,Key="cyberdemon",Name="Cyberdemon",FirstFrame=108,WalkFrames=4,AttackFrames=2,PainFrames=1,DeathFrames=5},
            new EnemyDefinition{Index=8,Key="spiderdemon",Name="Spider Mastermind",FirstFrame=120,WalkFrames=3,AttackFrames=2,PainFrames=1,DeathFrames=4}
        };
        static readonly string[] fields={"health","painChance","closeDamage","farDamage","movementProfile","speed","nightmareSpeed","wakeSound","closeSound","farSound","painSound","deathSound","primaryAttack","secondaryAttack","ledgeDrop","docile","friendly","targetMask"};
        static readonly int[] offsets={0,8,11,13,2,-1,-1,15,17,19,21,23};
        public static string Key(EnemyDefinition enemy,string field){return "enemy."+enemy.Key+"."+field;}
        public static bool Resolve(string key,out EnemyDefinition enemy,out int field){enemy=null;field=-1;string[] parts=(key??"").Split('.');if(parts.Length!=3||parts[0]!="enemy")return false;enemy=Enemies.FirstOrDefault(e=>e.Key==parts[1]);field=Array.IndexOf(fields,parts[2]);return enemy!=null&&field>=0;}
        public static void Verify(byte[] rom){
            Bin.Require(!RomLayout.SourceBuilt(rom),"Enemy data for this relocated source engine is not mapped yet.");
            foreach(var enemy in Enemies){int anim=0x1f0000+Bin.U16(rom,enemy.Address+6);Bin.Require(anim>=0x1fd000&&anim+2<0x1ff000&&rom[anim]>0&&rom[anim]<128&&rom[anim+1]==enemy.FirstFrame,"Enemy animation/table signature differs for "+enemy.Name+".");}
        }
        public static void VerifyMovementBank(byte[] rom){byte[] signature={0xa0,0,0x3f,0xdf,0x3d,0xa0,0,0x3e,0x74,0x3f,0x88,0x1e,0x52};for(int i=0;i<signature.Length;i++)if(i!=1)Bin.Require(rom[MovementBankOperand-1+i]==signature[i],"GSU movement bank instruction differs from the mapped source.");MovementTable(rom,0x9b8f);}
        public static byte[] Profile(int pointer){int[] speeds=pointer==0x9b8f?new[]{8,16}:pointer==0x9bcf?new[]{10,20}:pointer==0x9c0f?new[]{16,32}:pointer==0x9c4f?new[]{20,40}:null;Bin.Require(speeds!=null,"Unknown movement preset.");return Velocities(speeds[0]).Concat(Velocities(speeds[1])).ToArray();}
        public static byte[] Velocities(int speed){
            Bin.Require(speed>=0&&speed<=127,"Enemy movement speed is 0..127.");
            int[] sin={0,3827,7071,9239,10000,9239,7071,3827,0,-3827,-7071,-9239,-10000,-9239,-7071,-3827};
            int[] cos={10000,9239,7071,3827,0,-3827,-7071,-9239,-10000,-9239,-7071,-3827,0,3827,7071,9239};
            var bytes=new byte[32];for(int i=0;i<16;i++){bytes[i*2]=unchecked((byte)(speed*cos[i]/10000));bytes[i*2+1]=unchecked((byte)(speed*sin[i]/10000));}return bytes;
        }
        static int Original(byte[] rom,EnemyDefinition enemy,int field){if(field==17)return EnemyBehaviorSettings.TargetMasks(rom)[enemy.Index];if(field==16)return (EnemyBehaviorSettings.Original(rom)[2]&(1<<enemy.Index))!=0?1:0;if(field==15)return (EnemyLedges.DocileMask(rom)&(1<<enemy.Index))!=0?1:0;if(field==14)return (EnemyLedges.Mask(rom)&(1<<enemy.Index))!=0?1:0;if(field>=12)return EnemyAttacks.Read(rom,enemy,field==13);if(field<5||field>=7)return field==1?rom[enemy.Address+8]:Bin.U16(rom,enemy.Address+offsets[field]);int table=MovementTable(rom,Bin.U16(rom,enemy.Address+2));Bin.Require(table>=0&&table+64<=rom.Length,"Invalid enemy movement table.");int start=table+(field==6?32:0),speed=rom[start];Bin.Require(speed<=127&&rom.Skip(start).Take(32).SequenceEqual(Velocities(speed)),"Enemy movement vectors do not match the source format.");return speed;}
        public static int Get(EngineSettings settings,byte[] rom,EnemyDefinition enemy,string field){Verify(rom);int id=Array.IndexOf(fields,field);Bin.Require(id>=0,"Unknown enemy field.");int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key(enemy,field),out value))return value;if((id==5||id==6)&&settings.Values!=null&&settings.Values.TryGetValue(Key(enemy,"movementProfile"),out value))return Profile(value)[id==6?32:0];return Original(rom,enemy,id);}
        static void Validate(int field,int value,int soundCount=107){if(field==17){Bin.Require(value>=0&&value<=511,"Enemy target mask must fit nine species.");return;}if(field==14||field==15||field==16)Bin.Require(value==0||value==1,"Enemy behavior permission must be on or off.");else if(field>=12)EnemyAttacks.Validate(value);else if(field>=7)Bin.Require(EnemySounds.IsProgram(value)||ActorSounds.Direct(value,soundCount),"Choose a sound included in this ROM; unused/special fields cannot be used as a mute option.");else if(field>=5)Bin.Require(value>=0&&value<=127,"Enemy movement speed is 0..127.");else if(field==0)Bin.Require(value>=0&&value<=32767,"Enemy health is 0..32767.");else if(field==1)Bin.Require(value>=0&&value<=255,"Pain chance is 0..255.");else if(field==4)Bin.Require(value>=0&&Enum.IsDefined(typeof(EnemyMovement),value),"Choose a native enemy movement profile.");else{Bin.Require(value>=0&&value<=32767,"Enemy damage must fit a nonnegative native word.");int mask=value&255;Bin.Require((mask&(mask+1))==0,"Damage roll count must be a power of two.");}}
        public static void Set(EngineSettings settings,byte[] rom,EnemyDefinition enemy,string field,int value,int soundCount=107){Verify(rom);int id=Array.IndexOf(fields,field);Bin.Require(id>=0,"Unknown enemy field.");if(id==17){Validate(id,value);EnemyLedges.Verify(rom);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(EnemyBehaviorFormat.InstalledSize(rom)==EnemySpeciesBehaviorFormat.Size&&value==Original(rom,enemy,id))settings.Values.Remove(Key(enemy,field));else settings.Values[Key(enemy,field)]=value;return;}if(id>=7&&value==Original(rom,enemy,id)){if(settings.Values==null)settings.Values=new Dictionary<string,int>();settings.Values.Remove(Key(enemy,field));return;}Validate(id,value,soundCount);if(id==13)Bin.Require(EnemyAttacks.Read(rom,enemy,true)>=0,"This enemy uses one attack action. Change Primary attack instead.");if(id==14||id==15||id==16||id==17)EnemyLedges.Verify(rom);if(id>=7&&id<12&&EnemySounds.IsProgram(value))EnemySounds.Effect(rom,value,255);if(settings.Values==null)settings.Values=new Dictionary<string,int>();int original=Original(rom,enemy,id);string key=Key(enemy,field);if((id==5||id==6)&&settings.Values.ContainsKey(Key(enemy,"movementProfile")))settings.Values[key]=value;else if(value==original)settings.Values.Remove(key);else settings.Values[key]=value;if(id==4){settings.Values.Remove(Key(enemy,"speed"));settings.Values.Remove(Key(enemy,"nightmareSpeed"));}}
        public static void Apply(Rom rom,byte[] target,List<Section> free){var settings=rom.Project.Engine;if(settings==null||!settings.Any||!settings.Values.Keys.Any(k=>k.StartsWith("enemy.")))return;bool custom=settings.Values.Keys.Any(k=>k.StartsWith("enemy.")&&(k.EndsWith(".speed")||k.EndsWith(".nightmareSpeed")))||EnemyLedges.Any(settings)||EnemyLedges.Installed(rom.Bytes);bool relocate=custom||rom.Bytes[MovementBankOperand]!=0;foreach(var change in settings.Values){EnemyDefinition enemy;int field;if(!Resolve(change.Key,out enemy,out field))continue;Verify(rom.Bytes);var soundCatalog=AddedSoundCatalog.Find(target);Validate(field,change.Value,soundCatalog==null?107:107+soundCatalog.Sounds.Length);if(field>=12||field==5||field==6||field==4&&relocate)continue;if(field>=7&&EnemySounds.IsProgram(change.Value))EnemySounds.Effect(rom.Bytes,change.Value,255);int p=enemy.Address+offsets[field],length=field==1?1:2;for(int i=0;i<length;i++){byte value=(byte)(change.Value>>(i*8));if(target[p+i]!=value)rom.Budget.EnginePatched++;target[p+i]=value;}}
            EnemyAttacks.Apply(rom,target,free);if(ActorBehaviorOwnedFormat.Find(rom.Bytes)!=null&&!settings.Values.Keys.Any(k=>k.StartsWith("enemy.")&&(k.EndsWith(".movementProfile")||k.EndsWith(".speed")||k.EndsWith(".nightmareSpeed"))))return;if(!custom&&rom.Bytes[MovementBankOperand]==0)return;
            VerifyMovementBank(rom.Bytes);var tables=new byte[576];
            foreach(var enemy in Enemies){int profile;byte[] original=settings.Values.TryGetValue(Key(enemy,"movementProfile"),out profile)?Profile(profile):rom.Bytes.Skip(MovementTable(rom.Bytes,Bin.U16(rom.Bytes,enemy.Address+2))).Take(64).ToArray();Buffer.BlockCopy(original,0,tables,enemy.Index*64,64);int speed;if(settings.Values.TryGetValue(Key(enemy,"speed"),out speed))Buffer.BlockCopy(Velocities(speed),0,tables,enemy.Index*64,32);if(settings.Values.TryGetValue(Key(enemy,"nightmareSpeed"),out speed))Buffer.BlockCopy(Velocities(speed),0,tables,enemy.Index*64+32,32);}
            bool species=EnemyBehaviorFormat.InstalledSize(rom.Bytes)==EnemySpeciesBehaviorFormat.Size||settings.Values.Keys.Any(k=>k.EndsWith(".targetMask"));byte[] shared=species||SteppedEnemySettings.Rules(settings,rom.Bytes).Length>0?EnemySharedMovementFormat.Build(tables):null;bool useShared=shared!=null&&EnemySharedMovementFormat.SavesSpace(shared);EngineStorage.Allocate(rom,target,free,useShared?shared:tables,useShared?EngineStorage.SharedMovementKind:EngineStorage.MovementKind,31,Enemies.Select(e=>e.Address+2).ToArray());EnemyBehaviorSettings.Apply(rom,target,free);ActorMovementAllocation.Apply(rom,target,free);
        }
    }
    public sealed class EnemyProperties:ICustomTypeDescriptor,ISoundChoiceContext {
        readonly SoundChoiceCatalog soundChoices;SoundChoiceCatalog ISoundChoiceContext.SoundChoices{get{return soundChoices;}}
        readonly EngineSettings settings;readonly byte[] rom;readonly EnemyDefinition enemy;readonly bool hasSecondary;
        public EnemyProperties(EngineSettings settings,byte[] rom,EnemyDefinition enemy,AddedSoundProject added=null){soundChoices=SoundChoiceCatalog.For(rom,added);this.settings=settings;this.rom=rom;this.enemy=enemy;EnemyEngine.Verify(rom);hasSecondary=EnemyAttacks.Calls(rom,enemy)[0].Secondary>=0;}
        public PropertyDescriptorCollection GetProperties(){return GetProperties(null);}
        public PropertyDescriptorCollection GetProperties(Attribute[] attributes){return new PropertyDescriptorCollection(TypeDescriptor.GetProperties(typeof(EnemyProperties),attributes??new Attribute[0]).Cast<PropertyDescriptor>().Select(p=>p.Name=="SecondaryAttack"&&!hasSecondary?TypeDescriptor.CreateProperty(typeof(EnemyProperties),p,ReadOnlyAttribute.Yes,new DescriptionAttribute("This enemy's native script has one attack action. Choose Primary attack; no secondary action is present.")):p).ToArray(),true);}
        public AttributeCollection GetAttributes(){return AttributeCollection.Empty;}public string GetClassName(){return enemy.Name;}public string GetComponentName(){return enemy.Name;}public TypeConverter GetConverter(){return new TypeConverter();}public EventDescriptor GetDefaultEvent(){return null;}public PropertyDescriptor GetDefaultProperty(){return null;}public object GetEditor(Type type){return null;}public EventDescriptorCollection GetEvents(){return EventDescriptorCollection.Empty;}public EventDescriptorCollection GetEvents(Attribute[] attributes){return GetEvents();}public object GetPropertyOwner(PropertyDescriptor property){return this;}
        int Get(string field){return EnemyEngine.Get(settings,rom,enemy,field);}void Set(string field,int value){EnemyEngine.Set(settings,rom,enemy,field,value,soundChoices.Count);}
        [Category("Collision bounds"),DisplayName("Collision diameter"),Description("Physical width in native map units, even2..192. Changes wall and actor clearance, not artwork scale. A larger actor may not fit narrow passages.")]
        public int CollisionDiameter{get{return ActorCollisionSettings.Get(settings,rom,6+enemy.Index,false);}set{ActorCollisionSettings.Set(settings,rom,6+enemy.Index,false,value);}}
        [Category("Collision bounds"),DisplayName("Collision height"),Description("Physical height in native map units,1..128. Used by spawning, openings, floors, ceilings and hovering. Does not resize the sprite; ensure enough map clearance.")]
        public int CollisionHeight{get{return ActorCollisionSettings.Get(settings,rom,6+enemy.Index,true);}set{ActorCollisionSettings.Set(settings,rom,6+enemy.Index,true,value);}}
        [Category("Player damage response"),DisplayName("Contact instantly kills player"),Description("Physical contact with this live, solid enemy instantly kills the player. Walls, closed portals, separated heights, corpses and native invulnerability prevent the contact death. Uses native ROM space. Does not change normal attack damage.")]
        public bool ContactKillsPlayer{get{return EnemyContactSettings.Get(settings,rom,6+enemy.Index);}set{EnemyContactSettings.Set(settings,rom,6+enemy.Index,value);}}
        [Category("Player damage response"),DisplayName("Player knockback"),Description("Push on this enemy's direct attacks and tracked projectile hits. Strength0..127;0 disables it. Projectile-specific responses take precedence. Tracking uses one fixed ownership record per live shot. Uses native ROM space and shares one inactive movable state slot with stamina.")]
        public int PlayerKnockback{get{return PlayerDamageEffectsSettings.Get(settings,rom,6+enemy.Index,false);}set{PlayerDamageEffectsSettings.Set(settings,rom,6+enemy.Index,false,value);}}
        [Category("Player damage response"),DisplayName("Player movement stun (seconds)"),Description("How long a hit prevents walking/running.0 disables it; up to300seconds. Turning, firing and Use remain available. A shorter new hit does not cancel a longer active stun.")]
        public double PlayerMovementStun{get{return PlayerDamageEffectsSettings.Seconds(settings,rom,6+enemy.Index);}set{PlayerDamageEffectsSettings.SetSeconds(settings,rom,6+enemy.Index,value);}}
        [Category("Enemy"),DisplayName("Health")]
        public int Health{get{return Get("health");}set{Set("health",value);}}
        [Category("Flinching"),DisplayName("Pain chance (%)"),Description("Chance that damage interrupts the current state. Native 8-bit probability, shown as a percentage.")]
        public int PainChance{get{return (int)Math.Round(Get("painChance")*100/256.0);}set{Bin.Require(value>=0&&value<=100,"Pain chance is 0..100 percent.");Set("painChance",Math.Min(255,value*256/100));}}
        [Category("Appearance"),DisplayName("Sprite lighting"),Description("Native sprite shading: follow sector light, pulse with the engine glow cycle, or remain fully bright. Does not illuminate surrounding walls or floors; sprite colors are unchanged.")]
  public ActorSpriteLight SpriteLighting{get{return ActorSpriteLighting.Get(settings,rom,6+enemy.Index);}set{ActorSpriteLighting.Set(settings,rom,6+enemy.Index,value);}}
  [Category("Movement"),DisplayName("Flying / hovering"),RefreshProperties(RefreshProperties.All),Description("Use the native Cacodemon floating flag, including32-unit spawn height, target-altitude movement and opening checks. Ordinary death callbacks automatically become fall-to-floor; existing special boss/disappearance callbacks stay unchanged. Uses existing native bytes.")]
        public bool Flying{get{return OriginalActorFlight.Get(settings,rom,enemy,"enabled");}set{OriginalActorFlight.Set(settings,rom,enemy,"enabled",value);}}
        [Category("Movement"),DisplayName("Fall to floor when killed"),Description("Use the Cacodemon falling corpse callback. Enabling this replaces this species' ordinary ammo drop or special boss/disappearance callback. Turning it off restores the original species callback, or an ordinary grounded corpse for the Cacodemon.")]
        public bool FallWhenKilled{get{return OriginalActorFlight.Get(settings,rom,enemy,"fall");}set{OriginalActorFlight.Set(settings,rom,enemy,"fall",value);}}
        [Category("Movement"),DisplayName("Movement profile"),Description("Native movement values: Slow 8/16, Medium 10/20, Demon 16/32, Fast 20/40 (normal/Nightmare). Selecting a profile changes only this enemy's pointer, not the shared table. Normal and Nightmare speed fields allow independent overrides.")]
        public EnemyMovement Movement{get{if(settings.Values.ContainsKey(EnemyEngine.Key(enemy,"speed"))||settings.Values.ContainsKey(EnemyEngine.Key(enemy,"nightmareSpeed")))return EnemyMovement.Custom;int profile=Get("movementProfile");return Enum.IsDefined(typeof(EnemyMovement),profile)?(EnemyMovement)profile:EnemyMovement.Custom;}set{if(value!=EnemyMovement.Custom)Set("movementProfile",(int)value);}}
        [Category("Movement"),DisplayName("Normal speed"),Description("Native movement speed (0..127). Copies this enemy's movement table without changing other species. Selecting a movement profile resets both speed overrides.")]
        public int Speed{get{return Get("speed");}set{Set("speed",value);}}
        [Category("Stepped pursuit"),DisplayName("Enable stepped movement"),Description("Stand still between short movement bursts while retaining native attacks, collision and gravity. Shared native code uses about 1.6 KiB plus four bytes per configured type; sound may add a 144-byte dispatcher. Phase storage uses up to five inactive movable-object slots per level."),RefreshProperties(RefreshProperties.All)]
        public bool SteppedMovement {get{return SteppedEnemySettings.Get(settings,rom,6+enemy.Index,"enabled")!=0;}set{SteppedEnemySettings.Set(settings,rom,6+enemy.Index,"enabled",value?1:0);}}
        [Category("Stepped pursuit"),DisplayName("Pause (ticks)"),Description("Time spent standing still per cycle, 1..127 native ticks; 60 ticks is one second.")]
        public int StepPause {get{return SteppedEnemySettings.Get(settings,rom,6+enemy.Index,"pause");}set{SteppedEnemySettings.Set(settings,rom,6+enemy.Index,"pause",value);}}
        [Category("Stepped pursuit"),DisplayName("Movement burst (ticks)"),Description("Time spent moving per cycle, 1..127 native ticks. Normal and Nightmare speed still control movement speed. Short pauses/bursts share the engine's update resolution.")]
        public int StepBurst {get{return SteppedEnemySettings.Get(settings,rom,6+enemy.Index,"move");}set{SteppedEnemySettings.Set(settings,rom,6+enemy.Index,"move",value);}}
        [Category("Stepped pursuit"),DisplayName("Movement-start sound"),Description("Play this positional sound when a movement burst starts. Choose None for silence. Multiple burst starts inside one game update share one sound request.")]
        public SteppedSound StepSound {get{return (SteppedSound)SteppedEnemySettings.Get(settings,rom,6+enemy.Index,"sound");}set{SteppedEnemySettings.Set(settings,rom,6+enemy.Index,"sound",(int)value,soundChoices.Count);}}
        [Category("Movement"),DisplayName("Nightmare speed"),Description("Independent native movement speed on Nightmare (0..127).")]
        public int NightmareSpeed{get{return Get("nightmareSpeed");}set{Set("nightmareSpeed",value);}}
        [Category("Movement"),DisplayName("Allow walking off ledges"),Description("Allows this species to cross cliffs. Keeps normal wall, step-up and ceiling collision checks. Ground actors fall through the native vertical movement code; floating actors keep their normal flight behavior.")]
        public bool LedgeDrop{get{return Get("ledgeDrop")!=0;}set{Set("ledgeDrop",value?1:0);}}
        [EnglishCategory("Behavior"),DisplayName("Behavior mode"),RefreshProperties(RefreshProperties.All),Description("Normal: native enemy behavior. Docile: wake and wander without attacking. Friendly: target the selected enemy species instead of the player. Docile/Friendly mode edits use a shared 1,360-byte behavior and movement reservation (up to 1,584 bytes with specific targets, reduced by shared movement profiles); existing reservations are reused. Analyze checks whether the required ROM banks have enough space.")]
        public EnemyBehaviorMode Behavior{get{return EnemyBehaviorSettings.GetMode(settings,rom,enemy);}set{EnemyBehaviorSettings.SetMode(settings,rom,enemy,value);}}
        [EnglishCategory("Behavior"),DisplayName("Enemy target species"),RefreshProperties(RefreshProperties.All),Description("Used in Friendly mode. Choose one enemy species, all species or no enemies. Current non-friendly species uses the current group; custom masks are stored in the ROM. The player and this actor itself are excluded. Specific targets reserve up to 1,584 total bytes including movement tables; identical movement profiles share storage; Analyze checks ROM bank capacity.")]
        public EnemyTargetSelection TargetSpecies{get{return EnemyTargetSettings.Get(settings,rom,enemy);}set{EnemyTargetSettings.Set(settings,rom,enemy,value);}}
        [Browsable(false)]
        public bool Docile{get{return Get("docile")!=0;}set{Set("docile",value?1:0);}}
        [Category("Attack behavior"),DisplayName("Primary attack"),Description("Choose melee, hitscan, native fireballs, rockets, Plasma or BFG. Plasma/BFG share a 1,040-byte projectile selector. BFG also reserves 3,664 bytes for blast ownership and friendly target rules. Analyze checks native ROM-bank capacity. Preserves this enemy's frames/timing. For distance-split attacks this is the close-range action. Melee/hitscan damage uses the enemy parameters; projectile damage belongs to the projectile.")]
        [RefreshProperties(RefreshProperties.All)]
        public EnemyAttack PrimaryAttack{get{return (EnemyAttack)Get("primaryAttack");}set{Set("primaryAttack",(int)value);}}
        [Category("Attack behavior"),DisplayName("Secondary attack"),Description("Far-range action for distance-split attacks. This field is read-only when the enemy script uses only Primary attack. Every repeated action in the attack cycle is changed.")]
        [RefreshProperties(RefreshProperties.All)]
        public EnemyAttack SecondaryAttack{get{return (EnemyAttack)Get("secondaryAttack");}set{Set("secondaryAttack",(int)value);}}
        [Category("Attack behavior"),DisplayName("Damage guidance"),Description("Melee reads Close attack damage; hitscan reads Ranged attack damage, even when assigned as the primary action. Projectile attacks read their projectile's damage. Zero damage is allowed and is never changed automatically.")]
        public string DamageGuidance{get{
            bool melee=PrimaryAttack==EnemyAttack.Melee||(hasSecondary&&SecondaryAttack==EnemyAttack.Melee);
            bool hitscan=PrimaryAttack==EnemyAttack.Hitscan||(hasSecondary&&SecondaryAttack==EnemyAttack.Hitscan);
            if(melee&&CloseDamage==0&&hitscan&&FarDamage==0)return "Melee and hitscan damage are zero; edit Close attack and Ranged attack.";
            if(melee&&CloseDamage==0)return "Melee damage is zero; edit Close attack > Base damage.";
            if(hitscan&&FarDamage==0)return "Hitscan damage is zero; edit Ranged attack > Base damage.";
            return melee||hitscan?"Uses the Close attack / Ranged attack damage below.":"Uses projectile damage; edit Objects > Projectiles.";
        }}
        [Category("Sounds"),DisplayName("Alert / wake sound"),Description("Native distance-based sound program played when this enemy wakes. Includes the current ROM's replacement samples.")]
        public EnemySound WakeSound{get{return (EnemySound)Get("wakeSound");}set{Set("wakeSound",(int)value);}}
        [Category("Sounds"),DisplayName("Close attack sound"),Description("Used when the native close-attack code triggers this field. Unused is an original slot state, not a safe mute command.")]
        public EnemySound CloseSound{get{return (EnemySound)Get("closeSound");}set{Set("closeSound",(int)value);}}
        [Category("Sounds"),DisplayName("Ranged attack sound"),Description("Used by direct-shot attacks. Projectile launch/explosion sounds belong to the projectile; a projectile attack may not read this slot.")]
        public EnemySound FarSound{get{return (EnemySound)Get("farSound");}set{Set("farSound",(int)value);}}
        [Category("Sounds"),DisplayName("Pain sound")]
        public EnemySound PainSound{get{return (EnemySound)Get("painSound");}set{Set("painSound",(int)value);}}
        [Category("Sounds"),DisplayName("Death sound")]
        public EnemySound DeathSound{get{return (EnemySound)Get("deathSound");}set{Set("deathSound",(int)value);}}
        [Category("Close attack"),DisplayName("Base damage"),Description("Base damage multiplied by a random roll. Attack scripts decide whether this damage field is used.")]
        [RefreshProperties(RefreshProperties.All)]
        public int CloseDamage{get{return Get("closeDamage")>>8;}set{Bin.Require(value>=0&&value<=127,"Base damage is 0..127.");Set("closeDamage",(Get("closeDamage")&255)|(value<<8));}}
        [Category("Close attack"),DisplayName("Random rolls")]
        public DamageRolls CloseRolls{get{return (DamageRolls)(Get("closeDamage")&255);}set{Set("closeDamage",(Get("closeDamage")&0xff00)|(int)value);}}
        [Category("Ranged attack"),DisplayName("Base damage"),Description("Direct-shot damage parameter. Projectile attacks use their projectile's damage; this field does not change attack type.")]
        [RefreshProperties(RefreshProperties.All)]
        public int FarDamage{get{return Get("farDamage")>>8;}set{Bin.Require(value>=0&&value<=127,"Base damage is 0..127.");Set("farDamage",(Get("farDamage")&255)|(value<<8));}}
        [Category("Ranged attack"),DisplayName("Random rolls")]
        public DamageRolls FarRolls{get{return (DamageRolls)(Get("farDamage")&255);}set{Set("farDamage",(Get("farDamage")&0xff00)|(int)value);}}
    }
}





