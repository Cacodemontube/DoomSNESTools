using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
namespace DoomSNESed {
    public static class EnemyLedges {
        public const int Start=0x1b8f,Length=256,Header=0x1c7f,Hook=0x27a8;
        static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTLDG01"),docileMagic=Encoding.ASCII.GetBytes("DSTAI002");
        public static bool Installed(byte[] rom){return EnemyBehaviorSettings.Installed(rom)||Bin.Matches(rom,Header,magic)||Bin.Matches(rom,Header,docileMagic);}
        public static int Mask(byte[] rom){if(EnemyBehaviorSettings.Installed(rom))return EnemyBehaviorSettings.Original(rom)[0];if(!Installed(rom))return 0;int value=Bin.U16(rom,Header+8),docile=Bin.Matches(rom,Header,docileMagic)?Bin.U16(rom,Header+10):0;Bin.Require(value<=511&&docile<=511&&(!Bin.Matches(rom,Header,docileMagic)||docile>0)&&rom.Skip(Start).Take(Length).SequenceEqual(Code(value,docile)),"Enemy behavior hook differs from the owned format.");EnemyDocileCode.VerifyHooks(rom,docile);return value;}
        public static int DocileMask(byte[] rom){if(EnemyBehaviorSettings.Installed(rom))return EnemyBehaviorSettings.Original(rom)[1];Mask(rom);return Bin.Matches(rom,Header,docileMagic)?Bin.U16(rom,Header+10):0;}
        public static bool Any(EngineSettings settings){return settings.Values.Keys.Any(k=>k.EndsWith(".ledgeDrop")||k.EndsWith(".docile")||k.EndsWith(".friendly")||k.EndsWith(".targetMask"));}
        public static byte[] Code(int mask,int docile){var data=Code(mask);if(docile==0)return data;Bin.Require(docile>0&&docile<=511,"Invalid docile species mask.");Bin.Require(data.Skip(EnemyDocileCode.Offset).Take(EnemyDocileCode.Size).All(v=>v==1),"Docile router overlaps ledge code.");Buffer.BlockCopy(EnemyDocileCode.Build(docile),0,data,EnemyDocileCode.Offset,EnemyDocileCode.Size);Buffer.BlockCopy(docileMagic,0,data,Length-16,8);Bin.W16(data,250,docile);data[252]=1;data[253]=data[254]=data[255]=0;return data;}
        public static byte[] Code(int mask){
            Bin.Require(mask>=0&&mask<=511,"Invalid enemy ledge permissions.");var code=new List<byte>{0x3d,0xa0,0x8e,0x3e,0x55,0x1e,0x3d,0x40};var branches=new List<int>();
            // MVRObj at $011c, object type at +5. R1 and R14 are scratch here;
            // the original cliff path recomputes R0 and preserves R2/R4/R6.
            for(int e=0;e<9;e++)if((mask&(1<<e))!=0){code.AddRange(new byte[]{0xa1,(byte)(e+6),0xbe,0x61,0x09,0,0x01});branches.Add(code.Count-2);}
            // Original LowFloor load; return to SUB R0 with FROM R4 in the
            // IWT delay slot. Allowed actors resume at the original next-line
            // jump, retaining that jump's ALT1 delay-slot behavior.
            code.AddRange(new byte[]{0xd2,0xd2,0x42,0xff,0xac,0xa7,0xb4});int allowed=code.Count;code.AddRange(new byte[]{0xff,0xb1,0xa7,0x01});foreach(int p in branches)code[p]=(byte)(allowed-p-1);
            Bin.Require(code.Count<=Length-16,"Enemy ledge trampoline exceeds its owned space.");while(code.Count<Length-16)code.Add(1);code.AddRange(magic);code.Add((byte)mask);code.Add((byte)(mask>>8));code.AddRange(new byte[]{1,0,0,0,0,0});return code.ToArray();
        }
        public static void Verify(byte[] rom){
            if(EnemyBehaviorSettings.Installed(rom)){EnemyBehaviorSettings.Original(rom);return;}
            byte[] expected={0xd2,0xd2,0x42,0xb4,0x60,0x66,0x06,0x04,0x01,0xff,0x21,0xa7};
            EnemyDocileCode.VerifyHooks(rom,Installed(rom)?DocileMask(rom):0);if(Installed(rom)){Mask(rom);expected[0]=0xff;expected[1]=0x8f;expected[2]=0x9b;expected[3]=1;Bin.Require(rom[EnemyEngine.MovementBankOperand]==0x5f&&EngineStorage.Owned(rom).Any(b=>b.Pointers.Length==9),"Ledge hook has no relocated movement tables.");}
            else{int p=Start;foreach(int speed in new[]{8,16,10,20,16,32,20,40}){Bin.Require(rom.Skip(p).Take(32).SequenceEqual(EnemyEngine.Velocities(speed)),"Original movement-table space is not available for an engine hook.");p+=32;}}
            Bin.Require(rom.Skip(Hook).Take(expected.Length).SequenceEqual(expected)&&rom.Skip(0x26d0).Take(3).SequenceEqual(new byte[]{0x3d,0xac,0x8e}),"Enemy cliff/object-pointer signature differs from the mapped source.");
        }
        public static void Apply(Rom rom,byte[] target){
            if(!Any(rom.Project.Engine)&&!Installed(rom.Bytes))return;Verify(rom.Bytes);int mask=Mask(rom.Bytes),docile=DocileMask(rom.Bytes);
            foreach(var e in EnemyEngine.Enemies){int value;if(rom.Project.Engine.Values.TryGetValue(EnemyEngine.Key(e,"ledgeDrop"),out value)){Bin.Require(value==0||value==1,"Ledge permission must be on or off.");mask=value==0?mask&~(1<<e.Index):mask|(1<<e.Index);}}
            foreach(var e in EnemyEngine.Enemies){int value;if(rom.Project.Engine.Values.TryGetValue(EnemyEngine.Key(e,"docile"),out value)){Bin.Require(value==0||value==1,"Docile behavior must be on or off.");docile=value==0?docile&~(1<<e.Index):docile|(1<<e.Index);}}
            Bin.Require(target[EnemyEngine.MovementBankOperand]==0x5f,"Move velocity tables before installing an enemy hook.");Write(rom,target,Start,Code(mask,docile));Write(rom,target,EnemyDocileCode.TargetHook,docile!=0?EnemyDocileCode.Bridge(false):EnemyDocileCode.Native);Write(rom,target,EnemyDocileCode.SleepHook,docile!=0?EnemyDocileCode.Bridge(true):EnemyDocileCode.Native);Write(rom,target,Hook,new byte[]{0xff,0x8f,0x9b,1});
        }
        static void Write(Rom rom,byte[] target,int p,byte[] data){for(int i=0;i<data.Length;i++){if(target[p+i]!=data[i])rom.Budget.EnginePatched++;target[p+i]=data[i];}}
    }
}
