using System;
namespace DoomSNESed {
    public enum EnvironmentScenario {DoorOpenClose,DoorCloseOpen,Lift,MovingFloor,FloorRise,FloorLower,Stairs,CeilingLower,Crusher,FastStrobe,SlowStrobe,Glow}
    // Source-backed sample task state machines. Geometry, actor lists and
    // general game AI are deliberately outside this reference-room model.
    public sealed class EnvironmentSimulation {
        readonly EnvironmentProperties properties;readonly byte[] bytes;int state,counter;bool down;
        public readonly int DoorOpening,FloorTravel,CeilingHeight;
        public readonly EnvironmentScenario Scenario;public int Floor{get;private set;}public int Ceiling{get;private set;}public int Darkness{get;private set;}public int Health{get;private set;}public int Cycles{get;private set;}public int Updates{get;private set;}public int ElapsedTicks{get;private set;}public int DamageFlash{get;private set;}public bool Completed{get;private set;}public bool PlayerPresent;
        public string Phase{get;private set;}public double Seconds{get{return ElapsedTicks/60.0;}}
        public EnvironmentSimulation(EnvironmentProperties properties,byte[] bytes,EnvironmentScenario scenario):this(properties,bytes,scenario,124,96,128){}
        public EnvironmentSimulation(EnvironmentProperties properties,byte[] bytes,EnvironmentScenario scenario,int doorOpening,int floorTravel,int ceilingHeight){Bin.Require(doorOpening>=56&&doorOpening<=192&&floorTravel>0&&floorTravel<=ceilingHeight&&ceilingHeight>=56&&ceilingHeight<=192,"Invalid reference room targets.");this.properties=properties;this.bytes=bytes;Scenario=scenario;DoorOpening=doorOpening;FloorTravel=floorTravel;CeilingHeight=ceilingHeight;Reset();}
        public void Reset(){state=counter=0;down=true;Floor=0;Ceiling=192;Darkness=32;Health=100;Cycles=Updates=ElapsedTicks=DamageFlash=0;Completed=false;Phase="Ready";if(Scenario==EnvironmentScenario.DoorOpenClose)Ceiling=0;if(Scenario==EnvironmentScenario.DoorCloseOpen)Ceiling=DoorOpening;if(Scenario==EnvironmentScenario.Lift||Scenario==EnvironmentScenario.FloorLower||Scenario==EnvironmentScenario.MovingFloor)Floor=FloorTravel;if(Scenario==EnvironmentScenario.Crusher||Scenario==EnvironmentScenario.CeilingLower)Ceiling=CeilingHeight;if(Scenario==EnvironmentScenario.FastStrobe||Scenario==EnvironmentScenario.SlowStrobe)counter=1;}
        int Value(string name){return properties.Native(name);}
        public int Movement(string name,int fpsCount){Bin.Require(fpsCount>=1&&fpsCount<40,"Reference update must contain1..39 native ticks.");return (Value(name)*Bin.U16(bytes,0x558e+fpsCount*2))>>8;}
        void Wait(int ticks,int next){counter=Math.Max(0,counter-ticks);if(counter==0)state=next;}
        public void Step(int ticks){if(Completed)return;Bin.Require(ticks>=1&&ticks<40,"Reference update must contain1..39 native ticks.");Updates++;ElapsedTicks+=ticks;DamageFlash=Math.Max(0,DamageFlash-ticks);
            switch(Scenario){
                case EnvironmentScenario.DoorOpenClose:Door(ticks,false);break;case EnvironmentScenario.DoorCloseOpen:Door(ticks,true);break;
                case EnvironmentScenario.Lift:Lift(ticks);break;
                case EnvironmentScenario.MovingFloor:Phase=down?"Lowering":"Rising";Floor=down?Math.Max(0,Floor-Movement("movingFloor.downStep",ticks)):Math.Min(FloorTravel,Floor+Movement("movingFloor.upStep",ticks));if(down&&Floor==0)down=false;else if(!down&&Floor==FloorTravel){down=true;Cycles++;}break;
                case EnvironmentScenario.FloorRise:MoveFloor(ticks,"floor.riseStep",FloorTravel);break;case EnvironmentScenario.FloorLower:MoveFloor(ticks,"floor.lowerStep",0);break;case EnvironmentScenario.Stairs:MoveFloor(ticks,"floor.stairStep",Math.Min(64,FloorTravel));break;
                case EnvironmentScenario.CeilingLower:Phase="Lowering";if(state==1){Completed=true;Phase="Finished";break;}Ceiling=Math.Max(32,Ceiling-Movement("ceiling.lowerStep",ticks));if(Ceiling==32)state=1;break;
                case EnvironmentScenario.Crusher:Crush(ticks);break;
                case EnvironmentScenario.FastStrobe:case EnvironmentScenario.SlowStrobe:counter-=ticks;if(counter<0){if(Darkness==32){Darkness=192;counter=Value(Scenario==EnvironmentScenario.FastStrobe?"light.fastTicks":"light.slowTicks");}else{Darkness=32;counter=1;Cycles++;}}Phase=Darkness==32?"Bright pulse":"Dark interval";break;
                case EnvironmentScenario.Glow:int step=Movement("light.glowStep",ticks);Darkness=down?Math.Min(192,Darkness+step):Math.Max(32,Darkness-step);if(down&&Darkness==192)down=false;else if(!down&&Darkness==32){down=true;Cycles++;}Phase=down?"Darkening":"Brightening";break;
            }
        }
        void Door(int ticks,bool closeFirst){if(closeFirst){switch(state){case 0:Phase="Start closing";state=1;break;case 1:Phase="Closing";if(PlayerPresent&&Ceiling-Movement("door.closeStep",ticks)<56){Phase="Blocked (close-only phase)";return;}Ceiling=Math.Max(0,Ceiling-Movement("door.closeStep",ticks));if(Ceiling==0)state=2;break;case 2:Phase="Closed";state=3;break;case 3:counter=Value("door.closedHoldTicks");Phase="Waiting closed";state=4;break;case 4:Phase="Waiting closed";Wait(ticks,5);break;case 5:Phase="Start opening";state=6;break;case 6:Phase="Opening";Ceiling=Math.Min(DoorOpening,Ceiling+Movement("door.openStep",ticks));if(Ceiling==DoorOpening)state=7;break;default:Completed=true;Phase="Finished";break;}return;}
            switch(state){case 0:Phase="Start opening";state=1;break;case 1:Phase="Opening";Ceiling=Math.Min(DoorOpening,Ceiling+Movement("door.openStep",ticks));if(Ceiling==DoorOpening)state=2;break;case 2:counter=Value("door.holdTicks");Phase="Holding open";state=3;break;case 3:Phase="Holding open";Wait(ticks,4);break;case 4:Phase="Start closing";state=5;break;case 5:Phase="Closing";if(PlayerPresent&&Ceiling-Movement("door.closeStep",ticks)<56){state=0;Phase="Blocked; reopening";return;}Ceiling=Math.Max(0,Ceiling-Movement("door.closeStep",ticks));if(Ceiling==0)state=6;break;case 6:Phase="Closed";state=7;break;default:Completed=true;Phase="Finished";break;}
        }
        void Lift(int ticks){switch(state){case 0:Phase="Start lowering";state=1;break;case 1:Phase="Lowering";Floor=Math.Max(0,Floor-Movement("lift.downStep",ticks));if(Floor==0)state=2;break;case 2:Phase="Stopped at bottom";state=3;break;case 3:counter=Value("lift.holdTicks");Phase="Holding at bottom";state=4;break;case 4:Phase="Holding at bottom";Wait(ticks,5);break;case 5:Phase="Start rising";state=6;break;case 6:Phase="Rising";Floor=Math.Min(FloorTravel,Floor+Movement("lift.upStep",ticks));if(Floor==FloorTravel)state=7;break;case 7:Phase="Stopped at top";state=8;break;default:Completed=true;Phase="Finished";break;}}
        void MoveFloor(int ticks,string key,int target){if(state==1){Completed=true;Phase="Finished";return;}Phase=Floor<target?"Rising":"Lowering";Floor=Floor<target?Math.Min(target,Floor+Movement(key,ticks)):Math.Max(target,Floor-Movement(key,ticks));if(Floor==target)state=1;}
        void Crush(int ticks){if(!down){Ceiling=Math.Min(CeilingHeight,Ceiling+Movement("crusher.upStep",ticks));Phase="Rising";if(Ceiling==CeilingHeight){down=true;Cycles++;}return;}
            int next=Ceiling-Movement("crusher.downStep",ticks);if(PlayerPresent&&next<56&&Health>0){Health=Math.Max(0,Health-Value("crusher.damage"));DamageFlash=9;Phase=Health==0?"Player killed (sample ends)":"Blocked; crushing";if(Health==0)Completed=true;return;}Ceiling=Math.Max(8,next);Phase="Lowering";if(Ceiling==8)down=false;
        }
    }
}

