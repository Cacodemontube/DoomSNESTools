using System;
using System.Collections.Generic;
namespace DoomSNESed {
    public enum EnemyPose {Idle,Walk,Attack,Pain,Death}
    public sealed class EnemyAnimationFrame {public int Sprite,Ticks,Address;}
    public static class EnemyAnimation {
        const int Bank=0x1f0000;
        static int Pointer(byte[] rom,int p){int address=Bank+Bin.U16(rom,p);Bin.Require(address>=0x1fd000&&address<0x1ff000,"Enemy animation pointer exceeds the verified script region.");return address;}
        static int AttackStart(byte[] rom,EnemyDefinition enemy){
            // objdata3.a: Sleep0 points back to [EnemySleep, MoveAnim, Awake].
            int soldierSleep=Pointer(rom,EnemyEngine.Table+4),soldierAwake=Pointer(rom,soldierSleep-2);
            int demonSleep=Pointer(rom,EnemyEngine.Table+3*25+4),demonAwake=Pointer(rom,demonSleep-2),closeRoutine=Bin.U16(rom,demonAwake+2);
            int moveRoutine=Bin.U16(rom,soldierAwake+6),sleep=Pointer(rom,enemy.Address+4),awake=Pointer(rom,sleep-2);
            for(int i=0;i<40;i+=2)if(Bin.U16(rom,awake+i)==moveRoutine||Bin.U16(rom,awake+i)==closeRoutine)return Pointer(rom,awake+i+2);
            throw new System.IO.InvalidDataException("Enemy movement state's attack script was not found: "+enemy.Name);
        }
        public static int Start(byte[] rom,EnemyDefinition enemy,EnemyPose pose){
            EnemyEngine.Verify(rom);
            if(pose==EnemyPose.Idle)return Pointer(rom,enemy.Address+6);
            if(pose==EnemyPose.Walk){int sleep=Pointer(rom,enemy.Address+4);return Pointer(rom,sleep-4);}
            if(pose==EnemyPose.Attack)return AttackStart(rom,enemy);
            int damage=Pointer(rom,enemy.Address+9);return Pointer(rom,damage+(pose==EnemyPose.Pain?2:4));
        }
        static int AttackCall(byte[] rom,EnemyDefinition enemy){int p=AttackStart(rom,enemy);for(int guard=0;guard<24;guard++){int op=rom[p++];if(op==0x81)return Bin.U16(rom,p);Bin.Require(op>0&&op<128,"Unexpected native attack animation prologue.");p++;}throw new System.IO.InvalidDataException("Attack animation has no action.");}
        public static List<EnemyAnimationFrame> Read(byte[] rom,EnemyDefinition enemy,EnemyPose pose){
            int p=Start(rom,enemy,pose),simple=AttackCall(rom,EnemyEngine.Enemies[0]),distance=AttackCall(rom,EnemyEngine.Enemies[4]);
            var frames=new List<EnemyAnimationFrame>();bool deathAction=false;
            for(int guard=0;guard<256;guard++){
                Bin.Require(p>=Bank&&p+8<Bank+65536,"Animation exceeds its bank.");int op=rom[p++];
                if(op==0x80){Pointer(rom,p);Bin.Require(frames.Count>0,"Animation jump precedes all frames.");return frames;}
                if(op==0x81){int action=Bin.U16(rom,p);p+=2;if(pose==EnemyPose.Death){deathAction=true;continue;}if(action==simple)p+=2;else if(action==distance)p+=4;else throw new System.IO.InvalidDataException("Unmapped enemy animation action "+action.ToString("x4"));continue;}
                Bin.Require(op>0&&op<128,"Unsupported enemy animation command.");int sprite=rom[p++];
                int end=enemy.FirstFrame+enemy.WalkFrames+enemy.AttackFrames+enemy.PainFrames+enemy.DeathFrames;
                Bin.Require(sprite>=enemy.FirstFrame&&sprite<end,"Animation references another actor's sprite.");
                frames.Add(new EnemyAnimationFrame{Sprite=sprite,Ticks=op,Address=p-2});
                if(deathAction)return frames;
            }
            throw new System.IO.InvalidDataException("Enemy animation does not terminate within the preview bound.");
        }
    }
}
