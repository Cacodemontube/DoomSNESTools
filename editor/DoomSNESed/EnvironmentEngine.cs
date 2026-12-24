using System;using System.Collections.Generic;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
    public enum WorldEnvironmentGroup {Doors,Lifts,Floors,Ceilings,Lighting}
    public sealed class EnvironmentField {
        public readonly string Name,Key;public readonly int Address,Width,Minimum,Maximum,Window;public readonly byte[] Signature;
        public EnvironmentField(string name,int address,int width,int minimum,int maximum,int window,string signature){Name=name;Key="environment."+name;Address=address;Width=width;Minimum=minimum;Maximum=maximum;Window=window;Signature=signature.Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();}
        public int Read(byte[] bytes){EnvironmentEngine.VerifyClock(bytes);Bin.Require(!RomLayout.SourceBuilt(bytes),"Environmental engine mappings for this relocated DoomFX build are not verified.");Bin.Require(bytes.Length>Window+Signature.Length,"Incomplete environmental engine code.");for(int i=0;i<Signature.Length;i++){int p=Window+i;if(EnvironmentEngine.Fields.Any(f=>p>=f.Address&&p<f.Address+f.Width))continue;Bin.Require(bytes[p]==Signature[i],"Unsupported native environmental code: "+Name+".");}int value=Width==1?bytes[Address]:Bin.U16(bytes,Address);Validate(value);return value;}
        public void Validate(int value){Bin.Require(Name!="player.useReachTwice"||(value&1)==0,"Use reach must use whole native map units.");Bin.Require(value>=Minimum&&value<=Maximum,"Environmental value "+Name+" must be "+Minimum+".."+Maximum+".");}
    }
    public static class EnvironmentEngine {
        public static readonly EnvironmentField[] Fields={
            new EnvironmentField("player.useReachTwice",0x3458,1,2,126,0x3453,"d1 e4 1e 54 ad 60 bd 9f b1 13 50 3e a3 ad 20"),
            // Verified retail operands; DoomFX rle.i, rldoors/rllifts/rlfloors/
            // rlceilings/rllights.a. All edits retain native state/control flow.
            new EnvironmentField("door.openStep",0x5bd5,1,1,32,0x5bd2,"3e 54 a6 06 b5 3d 9f 22 3d ef 9e 4d 24 c0 11 c4"),
            new EnvironmentField("door.closeStep",0x5c17,1,1,32,0x5c14,"12 41 a6 06 b5 3d 9f 9e 4d 24 c0 c4 d1 d1 13 41"),
            new EnvironmentField("door.holdTicks",0x5c73,2,0,18000,0x5c70,"04 01 f0 f0 00 b8 11 3e 52 20 12 9b 31 b8 11 3e 52"),
            new EnvironmentField("door.closedHoldTicks",0x5c6d,2,0,18000,0x5c6a,"9b 01 f0 08 07 05 04 01 f0 f0 00 b8 11 3e 52 20 12"),
            new EnvironmentField("floor.riseStep",0x5cd9,1,1,32,0x5cd6,"3e 52 a6 03 b5 3d 9f 9e 4d 24 c0 11 c4 49 13 51"),
            new EnvironmentField("floor.lowerStep",0x5db3,1,1,32,0x5db0,"3e 52 a6 03 b5 3d 9f 9e 4d 24 c0 11 c4 49 13 61"),
            new EnvironmentField("floor.stairStep",0x5de9,1,1,32,0x5de6,"3e 52 a6 02 b5 3d 9f 9e 4d 24 c0 11 c4 49 13 51"),
            new EnvironmentField("ceiling.lowerStep",0x5f05,1,1,32,0x5f02,"3e 54 a6 02 b5 3d 9f 9e 4d 24 c0 11 c4 49 61 3f"),
            new EnvironmentField("crusher.downStep",0x5f23,1,1,32,0x5f20,"19 40 a6 02 b5 3d 9f 9e 4d 24 c0 11 c4 b9 3e 52"),
            new EnvironmentField("crusher.upStep",0x5f68,1,1,32,0x5f65,"3e 54 a6 02 b5 3d 9f 9e 4d 24 c0 11 c4 49 51 3f"),
            new EnvironmentField("crusher.damage",0x5e8f,1,0,127,0x5e8c,"24 1c a4 0a 93 ff eb 91 2c 14 27 1d 26 1b f1 6b"),
            new EnvironmentField("lift.downStep",0x60cb,1,1,32,0x60c8,"03 01 a6 06 b8 3e 54 11 40 b1 1e 3e 51 d0 d0 19"),
            new EnvironmentField("lift.upStep",0x6103,1,1,32,0x6100,"03 01 a6 06 b8 3e 54 11 40 b1 1e 3e 53 d0 d0 19"),
            new EnvironmentField("movingFloor.downStep",0x60c6,1,1,32,0x60c3,"da 01 a6 02 05 03 01 a6 06 b8 3e 54 11 40 b1 1e"),
            new EnvironmentField("movingFloor.upStep",0x60fe,1,1,32,0x60fb,"da 39 a6 02 05 03 01 a6 06 b8 3e 54 11 40 b1 1e"),
            new EnvironmentField("lift.holdTicks",0x6136,2,0,18000,0x6133,"da 39 f0 b4 00 b8 11 3e 52 20 12 9b 31 b8 11 3e 52"),
            new EnvironmentField("light.slowTicks",0x58ef,1,1,127,0x58ec,"2c 1b a3 3c 05 0a 2b 1c 93 ff 7a d8 2c 1b a3 1e"),
            new EnvironmentField("light.fastTicks",0x58fb,1,1,127,0x58f8,"2c 1b a3 1e 28 3e 56 12 3d 48 22 67 0a 24 3d 49"),
            new EnvironmentField("light.glowStep",0x593c,1,1,64,0x5939,"13 ef a6 10 b5 3d 9f 9e 4d 24 c0 11 c4 3d 49 3e"),

            new EnvironmentField("sector.damageHigh",0x56bc,1,0,127,0x56bb,"a4 14 05 08 01 a4 0a 05 03 01 a4 05"),
            new EnvironmentField("sector.damageMedium",0x56c1,1,0,127,0x56bb,"a4 14 05 08 01 a4 0a 05 03 01 a4 05"),
            new EnvironmentField("sector.damageLow",0x56c6,1,0,127,0x56bb,"a4 14 05 08 01 a4 0a 05 03 01 a4 05"),
        };
        public static void VerifyClock(byte[] bytes){Bin.Require(bytes!=null&&bytes.Length>0x55de&&!RomLayout.SourceBuilt(bytes),"Environmental settings require the verified retail engine timing layout.");for(int i=0;i<40;i++)Bin.Require(Bin.U16(bytes,0x558e+i*2)==i*20*256/60,"Unsupported environmental FPS compensation table.");}
        public static bool Resolve(string key){return Fields.Any(f=>f.Key==key);}
        public static int Get(EngineSettings settings,byte[] bytes,string name){var field=Fields.Single(f=>f.Name==name);int original=field.Read(bytes),value;if(settings.Values!=null&&settings.Values.TryGetValue(field.Key,out value)){field.Validate(value);return value;}return original;}
        public static void Set(EngineSettings settings,byte[] bytes,string name,int value){var field=Fields.Single(f=>f.Name==name);int original=field.Read(bytes);field.Validate(value);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(field.Key);else settings.Values[field.Key]=value;}
        public static void Apply(Rom rom,byte[] target){if(rom.Project.Engine==null||rom.Project.Engine.Values==null)return;var changes=Fields.Where(f=>rom.Project.Engine.Values.ContainsKey(f.Key)).ToArray();foreach(var field in changes){field.Read(rom.Bytes);field.Read(target);field.Validate(rom.Project.Engine.Values[field.Key]);}foreach(var field in changes){int value=rom.Project.Engine.Values[field.Key];for(int i=0;i<field.Width;i++){byte next=(byte)(value>>(8*i));if(target[field.Address+i]!=next)rom.Budget.EnginePatched++;target[field.Address+i]=next;}}}
        public static EnvironmentProperties Properties(WorldEnvironmentGroup group,EngineSettings settings,byte[] bytes){foreach(var field in Fields.Where(f=>group==WorldEnvironmentGroup.Doors?f.Name.StartsWith("door."):group==WorldEnvironmentGroup.Lifts?f.Name.StartsWith("lift.")||f.Name.StartsWith("movingFloor."):group==WorldEnvironmentGroup.Floors?f.Name.StartsWith("floor."):group==WorldEnvironmentGroup.Ceilings?f.Name.StartsWith("ceiling.")||f.Name.StartsWith("crusher."):f.Name.StartsWith("light.")))field.Read(bytes);switch(group){case WorldEnvironmentGroup.Doors:return new DoorEnvironmentProperties(settings,bytes);case WorldEnvironmentGroup.Lifts:return new LiftEnvironmentProperties(settings,bytes);case WorldEnvironmentGroup.Floors:return new FloorEnvironmentProperties(settings,bytes);case WorldEnvironmentGroup.Ceilings:return new CeilingEnvironmentProperties(settings,bytes);default:return new LightEnvironmentProperties(settings,bytes);}}
    }
    public abstract class EnvironmentProperties {
        public override string ToString(){return Group+" settings (shared)";}
        protected readonly EngineSettings Settings;protected readonly byte[] Bytes;
        [Browsable(false)]public abstract WorldEnvironmentGroup Group{get;}
        protected EnvironmentProperties(EngineSettings settings,byte[] bytes){Settings=settings;Bytes=bytes;}
        public int Native(string name){return EnvironmentEngine.Get(Settings,Bytes,name);}
        protected void Put(string name,int value){EnvironmentEngine.Set(Settings,Bytes,name,value);}
        protected int Speed(string name){return Native(name)*20;}
        protected void Speed(string name,int units){Bin.Require(units>=20&&units<=640,"Speed must be 20..640 nominal map units/second; rounded to native 20-unit steps.");Put(name,(units+10)/20);}
        protected double Seconds(string name){return Math.Round(Native(name)/60.0,3);}
        protected void Seconds(string name,double seconds){Bin.Require(!double.IsNaN(seconds)&&!double.IsInfinity(seconds)&&seconds>=0&&seconds<=300,"Wait must be 0..300 seconds.");Put(name,(int)Math.Round(seconds*60,MidpointRounding.AwayFromZero));}
    }
    public sealed class DoorEnvironmentProperties:EnvironmentProperties {
        public DoorEnvironmentProperties(EngineSettings s,byte[] b):base(s,b){} public override WorldEnvironmentGroup Group{get{return WorldEnvironmentGroup.Doors;}}
        [Category("Movement"),DisplayName("Opening speed (units/s)"),Description("Nominal speed at the engine's 20-update base rate, rounded to 20-unit steps. Native frame compensation, door targets and collision reversal remain active.")]
        public int OpenSpeed{get{return Speed("door.openStep");}set{Speed("door.openStep",value);}}
        [Category("Movement"),DisplayName("Closing speed (units/s)")]
        public int CloseSpeed{get{return Speed("door.closeStep");}set{Speed("door.closeStep",value);}}
        [Category("Waiting"),DisplayName("Open hold (seconds)"),Description("Open/close doors: native hold counter, default4seconds. State transitions still consume native updates, even for zero wait.")]
        public double Hold{get{return Seconds("door.holdTicks");}set{Seconds("door.holdTicks",value);}}
        [Category("Waiting"),DisplayName("Closed hold before reopening (seconds)"),Description("Close-then-open door actions, default30seconds. Does not change ordinary open/close doors.")]
        public double ClosedHold{get{return Seconds("door.closedHoldTicks");}set{Seconds("door.closedHoldTicks",value);}}
    }
    public sealed class LiftEnvironmentProperties:EnvironmentProperties {
        public LiftEnvironmentProperties(EngineSettings s,byte[] b):base(s,b){} public override WorldEnvironmentGroup Group{get{return WorldEnvironmentGroup.Lifts;}}
        [Category("Lifts"),DisplayName("Lowering speed (units/s)")]public int Down{get{return Speed("lift.downStep");}set{Speed("lift.downStep",value);}}
        [Category("Lifts"),DisplayName("Rising speed (units/s)")]public int Up{get{return Speed("lift.upStep");}set{Speed("lift.upStep",value);}}
        [Category("Lifts"),DisplayName("Bottom hold (seconds)")]public double Hold{get{return Seconds("lift.holdTicks");}set{Seconds("lift.holdTicks",value);}}
        [Category("Repeating moving floors"),DisplayName("Lowering speed (units/s)")]public int MovingDown{get{return Speed("movingFloor.downStep");}set{Speed("movingFloor.downStep",value);}}
        [Category("Repeating moving floors"),DisplayName("Rising speed (units/s)")]public int MovingUp{get{return Speed("movingFloor.upStep");}set{Speed("movingFloor.upStep",value);}}
    }
    public sealed class FloorEnvironmentProperties:EnvironmentProperties {
        public FloorEnvironmentProperties(EngineSettings s,byte[] b):base(s,b){} public override WorldEnvironmentGroup Group{get{return WorldEnvironmentGroup.Floors;}}
        [Category("Floors"),DisplayName("Rising speed (units/s)")]public int Up{get{return Speed("floor.riseStep");}set{Speed("floor.riseStep",value);}}
        [Category("Floors"),DisplayName("Lowering speed (units/s)")]public int Down{get{return Speed("floor.lowerStep");}set{Speed("floor.lowerStep",value);}}
        [Category("Stairs"),DisplayName("Rising speed (units/s)"),Description("Controls the native stair movement rate. Step heights and destination groups are defined by the map.")]public int Stairs{get{return Speed("floor.stairStep");}set{Speed("floor.stairStep",value);}}
    }
    public sealed class CeilingEnvironmentProperties:EnvironmentProperties {
        public CeilingEnvironmentProperties(EngineSettings s,byte[] b):base(s,b){} public override WorldEnvironmentGroup Group{get{return WorldEnvironmentGroup.Ceilings;}}
        [Category("Ceilings"),DisplayName("Lowering speed (units/s)")]public int Down{get{return Speed("ceiling.lowerStep");}set{Speed("ceiling.lowerStep",value);}}
        [Category("Crushers"),DisplayName("Lowering speed (units/s)")]public int CrushDown{get{return Speed("crusher.downStep");}set{Speed("crusher.downStep",value);}}
        [Category("Crushers"),DisplayName("Rising speed (units/s)")]public int CrushUp{get{return Speed("crusher.upStep");}set{Speed("crusher.upStep",value);}}
        [Category("Crushers"),DisplayName("Damage per crush update"),Description("Native crush damage argument, 0..127. Blocked crushers hold and repeat damage at the game's update rate; this is not damage per second.")]
        public int Damage{get{return Native("crusher.damage");}set{Put("crusher.damage",value);}}
    }
    public sealed class LightEnvironmentProperties:EnvironmentProperties {
        public LightEnvironmentProperties(EngineSettings s,byte[] b):base(s,b){} public override WorldEnvironmentGroup Group{get{return WorldEnvironmentGroup.Lighting;}}
        [Category("Strobes"),DisplayName("Fast off interval (ticks)"),Description("1..127 of the native60Hz wait counter; retail30. Visible pulses still advance at the actual game update rate.")]
        public int Fast{get{return Native("light.fastTicks");}set{Put("light.fastTicks",value);}}
        [Category("Strobes"),DisplayName("Slow off interval (ticks)")]public int Slow{get{return Native("light.slowTicks");}set{Put("light.slowTicks",value);}}
        [Category("Glowing lights"),DisplayName("Darkness step"),Description("Native glow increment1..64, scaled by the frame ratio. Bright/dark limits remain the map's own sector and neighbour light levels.")]
        public int Glow{get{return Native("light.glowStep");}set{Put("light.glowStep",value);}}
    }
}
