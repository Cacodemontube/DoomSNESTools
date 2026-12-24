using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
    [TypeConverter(typeof(EnemyAttackConverter))]public enum EnemyAttack {NotAvailable=-1,Melee=0x99a2,Hitscan=0x99cd,Rocket=0x99f5,BaronFireball=0x99fe,CacodemonFireball=0x9a04,ImpFireball=0x9a0a,Plasma=0x10000,BFG=0x10001}
    public sealed class EnemyAttackCall {public int Primary,Secondary;}
    public static class EnemyAttacks {
        public static List<EnemyAttackCall> Calls(byte[] rom,EnemyDefinition enemy){
            int p=EnemyAnimation.Start(rom,enemy,EnemyPose.Attack);var calls=new List<EnemyAttackCall>();
            for(int guard=0;guard<128;guard++){
                Bin.Require(p>=0x1fd000&&p+8<0x1ff000,"Attack animation exceeds the mapped script region.");int op=rom[p++];if(op==0x80){Bin.Require(calls.Count>0,"Attack animation has no queued attack.");return calls;}
                if(op<128){Bin.Require(op>0,"Invalid attack frame delay.");p++;continue;}
                Bin.Require(op==0x81,"Unknown attack script control.");int action=Bin.U16(rom,p);p+=2;Bin.Require(action==0x9092||action==0x90a5,"Unknown native attack queue function.");
                var call=new EnemyAttackCall{Primary=p,Secondary=action==0x90a5?p+2:-1};Validate(Bin.U16(rom,p));p+=2;if(call.Secondary>=0){Validate(Bin.U16(rom,p));p+=2;}calls.Add(call);
            }
            throw new System.IO.InvalidDataException("Attack script exceeds the bounded parser.");
        }
        public static void Validate(int value){Bin.Require(value>=0&&Enum.IsDefined(typeof(EnemyAttack),value),"Choose a supported enemy attack behavior.");}
        internal static readonly int[] CarrierActions={(int)EnemyAttack.ImpFireball,(int)EnemyAttack.CacodemonFireball,(int)EnemyAttack.BaronFireball,(int)EnemyAttack.Rocket};
        public static int Definition(int action){if(action==(int)EnemyAttack.BFG)return 0xdb92;if(action==(int)EnemyAttack.Plasma)return 0xdbad;int carrier=Array.IndexOf(CarrierActions,action);return carrier<0?0:EnemyProjectileQueueCode.Carriers[carrier];}
        public static int Read(byte[] rom,EnemyDefinition enemy,bool secondary){var call=Calls(rom,enemy)[0];int raw=secondary?(call.Secondary<0?-1:Bin.U16(rom,call.Secondary)):Bin.U16(rom,call.Primary);int carrier=Array.IndexOf(CarrierActions,raw);if(carrier<0||Bin.Matches(rom,EnemyProjectileQueueCode.Hook,EnemyProjectileQueueCode.Native))return raw;int definition=EnemyProjectileQueueSettings.Original(rom)[enemy.Index,carrier];if(definition==0)return raw;if(definition==0xdbad)return (int)EnemyAttack.Plasma;if(definition==0xdb92){var support=EnemyBlastAllocation.Find(rom);Bin.Require(support!=null&&(support.Policy!=null||support.ActorPolicy!=null),"Enemy BFG attack requires verified blast support.");return (int)EnemyAttack.BFG;}int index=Array.IndexOf(EnemyProjectileQueueCode.Carriers,definition);Bin.Require(index>=0,"This enemy projectile has no verified friendly attack option yet.");return CarrierActions[index];}
        public static void Apply(Rom rom,byte[] target,List<Section> free){
            var settings=rom.Project.Engine;bool changed=EnemyEngine.Enemies.Any(e=>settings.Values.ContainsKey(EnemyEngine.Key(e,"primaryAttack"))||settings.Values.ContainsKey(EnemyEngine.Key(e,"secondaryAttack")));if(!changed){EnemyProjectileQueueSettings.Apply(rom,target,free);return;}
            var original=EnemyProjectileQueueSettings.Original(rom.Bytes);var choices=(int[,])original.Clone();
            for(int e=0;e<9;e++)for(int c=0;c<4;c++){int value;if(settings.Values.TryGetValue(EnemyProjectileQueueSettings.Key(e,c),out value))choices[e,c]=value;}
            foreach(var enemy in EnemyEngine.Enemies){
             bool primary=settings.Values.ContainsKey(EnemyEngine.Key(enemy,"primaryAttack")),secondaryChange=settings.Values.ContainsKey(EnemyEngine.Key(enemy,"secondaryAttack"));if(!primary&&!secondaryChange)continue;
             bool internalRow=Enumerable.Range(0,4).Any(c=>settings.Values.ContainsKey(EnemyProjectileQueueSettings.Key(enemy.Index,c)));
             var calls=Calls(rom.Bytes,enemy);bool split=calls[0].Secondary>=0;Bin.Require(split||!secondaryChange,"This enemy uses one attack action. Change Primary attack instead.");
             int[] desired={EnemyEngine.Get(settings,rom.Bytes,enemy,"primaryAttack"),split?EnemyEngine.Get(settings,rom.Bytes,enemy,"secondaryAttack"):-1};
             Bin.Require(!internalRow||!desired.Any(a=>a==(int)EnemyAttack.Plasma||a==(int)EnemyAttack.BFG),"Choose either Plasma/BFG attacks or internal projectile carriers for the same enemy.");
             var assigned=new Dictionary<int,int>();var used=new HashSet<int>();
             foreach(int action in desired.Where(v=>v>=0).Distinct()){Validate(action);int definition=Definition(action),carrier=Array.IndexOf(EnemyProjectileQueueCode.Carriers,definition);if(carrier>=0){assigned[definition]=carrier;used.Add(carrier);}}
             foreach(int special in desired.Where(a=>a==(int)EnemyAttack.Plasma||a==(int)EnemyAttack.BFG).Distinct()){
              int specialDefinition=Definition(special);
              int carrier=Enumerable.Range(0,4).Where(c=>!used.Contains(c)&&original[enemy.Index,c]==specialDefinition).DefaultIfEmpty(-1).First();if(carrier<0)carrier=Enumerable.Range(0,4).First(c=>!used.Contains(c));assigned[specialDefinition]=carrier;used.Add(carrier);
             }
             if(!internalRow){for(int c=0;c<4;c++)choices[enemy.Index,c]=0;foreach(var pair in assigned)if(pair.Key!=EnemyProjectileQueueCode.Carriers[pair.Value])choices[enemy.Index,pair.Value]=pair.Key;}
             foreach(bool secondary in new[]{false,true}){if(secondary&&!split)continue;int value=desired[secondary?1:0],definition=Definition(value),native=internalRow||definition==0?value:CarrierActions[assigned[definition]];foreach(var call in calls){int p=secondary?call.Secondary:call.Primary;Write(rom,target,p,native);}
                // Previously unused fields are not safe sound-program pointers.
                // Supply the matching native default only when the new action
                // reads a field that the original attack never used.
                int sound=value==(int)EnemyAttack.Melee?17:value==(int)EnemyAttack.Hitscan?19:-1;
                if(sound>=0&&(secondary?secondaryChange:primary)&&!EnemySounds.IsProgram(Bin.U16(target,enemy.Address+sound))&&!ActorSounds.Direct(Bin.U16(target,enemy.Address+sound),120))Write(rom,target,enemy.Address+sound,sound==17?(int)EnemySound.ClawAttack:(int)EnemySound.Pistol);
             }
            }
            if(!choices.Cast<int>().SequenceEqual(original.Cast<int>()))EnemyProjectileQueueSettings.ApplyChoices(rom,target,free,choices);
        }
        static void Write(Rom rom,byte[] target,int p,int value){for(int i=0;i<2;i++)if(target[p+i]!=(byte)(value>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,p,value);}
    }
}
