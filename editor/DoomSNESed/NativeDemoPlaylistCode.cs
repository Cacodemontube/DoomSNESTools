using System;
using Code=DoomSNESed.TitleMenuInputCode.Code;

namespace DoomSNESed {
    // All selection and ROM access run on the 65C816 while the GSU is stopped.
    // The title and normal input hooks still use the original ten state bytes.
    // Only the chosen stream is present in WRAM during play.
    internal static class NativeDemoPlaylistCode {
        internal const int RecordBytes=8;
        internal const int LimitOffset=10,IndexOffset=12;
        const int State=0x7e0000+NativeDemoWorkspace.State;
        const int Cookie=14,Seed=16,Remaining=18,Low=20,High=22,Bit=24;
        internal sealed class Program {
            internal byte[] Bytes;
            internal int Choose,Load;
        }

        static void Long(Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
        static void Read(Code c,int offset){Long(c,0xaf,State+offset);}
        static void Write(Code c,int offset){Long(c,0x8f,State+offset);}
        static void Store(Code c,int offset,int value){c.Word(0xa9,value);Write(c,offset);}
        static void Active(Code c,string done){
            Read(c,8);c.Word(0xc9,NativeDemoControlCode.Magic);c.If(0xd0,done);
            Read(c,6);c.Word(0xc9,1);c.If(0xd0,done);
        }

        // A 32-bit bag of unplayed entries fits inside the original reservation.
        // Pick a rank amongst the remaining set bits. Avoid an immediate repeat
        // across the boundary between two rounds. The stock game RNG is untouched.
        static void Shuffle(Code c,int count){
            Read(c,Remaining);c.ShortIf(0xf0,"refill");
            c.Word(0xc9,count+1);c.ShortIf(0x90,"draw");
            c.Mark("refill");
            Store(c,Remaining,count);
            Store(c,Low,(1<<Math.Min(count,16))-1);
            Store(c,High,(1<<Math.Max(count-16,0))-1);
            c.Mark("draw");
            Read(c,Seed);c.ShortIf(0xd0,"seeded");c.Word(0xa9,0x7af1);
            c.Mark("seeded");
            c.Word(0xa2,8);
            c.Mark("shift");c.Emit(0x4a);c.ShortIf(0x90,"advance");c.Word(0x49,0xb400);
            c.Mark("advance");c.Emit(0xca);c.ShortIf(0xd0,"shift");
            Write(c,Seed);c.Word(0x29,255);
            c.Mark("mod");Long(c,0xcf,State+Remaining);c.ShortIf(0x90,"reduced");
            Long(c,0xef,State+Remaining);c.Jump("mod"); // CMP set carry
            c.Mark("reduced");c.Emit(0xa8);
            Read(c,Remaining);c.Word(0xc9,count);c.ShortIf(0xd0,"scan");
            c.Emit(0x98,0x0a,0x0a,0x0a);Long(c,0xcf,State+IndexOffset);c.ShortIf(0xd0,"scan");
            c.Emit(0xc8);c.Word(0xc0,count);c.ShortIf(0x90,"scan");c.Word(0xa0,0);
            c.Mark("scan");c.Word(0xa2,0);Store(c,Bit,1);
            c.Mark("test");
            if(count>16){
                c.Word(0xe0,16*RecordBytes);c.ShortIf(0x90,"lower");
                Read(c,High);c.Jump("available");c.Mark("lower");
            }
            Read(c,Low);c.Mark("available");Long(c,0x2f,State+Bit);
            c.ShortIf(0xf0,"next");c.Word(0xc0,0);c.ShortIf(0xf0,"take");c.Emit(0x88);
            c.Mark("next");c.Emit(0x8a,0x18);c.Word(0x69,RecordBytes);c.Emit(0xaa);
            c.Word(0xe0,count*RecordBytes);c.ShortIf(0x90,"within");
            // If another patch has disturbed the state, restart safely at zero.
            Store(c,Cookie,0);c.Word(0xa9,0);c.Jump("selected");
            c.Mark("within");Read(c,Bit);c.Emit(0x0a);c.ShortIf(0xd0,"mask");c.Emit(0x1a);
            c.Mark("mask");Write(c,Bit);c.Jump("test");
            c.Mark("take");
            if(count>16){
                c.Word(0xe0,16*RecordBytes);c.ShortIf(0x90,"takeLow");
                Read(c,High);Long(c,0x4f,State+Bit);Write(c,High);c.Jump("used");
                c.Mark("takeLow");
            }
            Read(c,Low);Long(c,0x4f,State+Bit);Write(c,Low);
            c.Mark("used");Read(c,Remaining);c.Emit(0x3a);Write(c,Remaining);c.Emit(0x8a);
        }

        static void Choose(Code c,int directory,int count,bool shuffle){
            // Replaces exactly STA $06d1. A manual start always keeps New Game.
            c.Emit(TitleMenuPanel.NativeStore);
            c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a,0xd8);
            Active(c,"done");
            if(count==1)c.Word(0xa9,0);
            else{
                int cookie=0x5b00+count+(shuffle?0x80:0);
                Read(c,Cookie);c.Word(0xc9,cookie);c.ShortIf(0xf0,"ready");
                Store(c,Cookie,cookie);Store(c,IndexOffset,0xffff);
                if(shuffle){
                    Long(c,0xaf,0x7e073a);c.Word(0x49,0x53c1);Write(c,Seed);Store(c,Remaining,0);
                }
                c.Mark("ready");
                if(shuffle)Shuffle(c,count);
                else{
                    Read(c,IndexOffset);c.Word(0xc9,(count-1)*RecordBytes);c.ShortIf(0x90,"increment");
                    c.Word(0xa9,0);c.Jump("selected");
                    c.Mark("increment");c.Emit(0x18);c.Word(0x69,RecordBytes);c.Word(0x29,0xfff8);
                }
            }
            c.Mark("selected");Write(c,IndexOffset);c.Emit(0xaa);
            Long(c,0xbf,0x400000+directory+6);c.Emit(TitleMenuPanel.NativeStore);
            c.Mark("done");c.Emit(0x7a,0xfa,0x68,0x28,0x60);
        }
        static void Load(Code c,int directory,int count){
            // Called from the bank-5F loader inside its register/DBR save frame.
            // Read only a bounds-checked directory entry. ($01,S),Y uses DBR
            // for the stream and needs no direct-page scratch or self-modifying code.
            Store(c,LimitOffset,0);
            Active(c,"loaded");
            Read(c,IndexOffset);c.Word(0xc9,count*RecordBytes);c.ShortIf(0xb0,"loaded");
            c.Word(0x89,7);c.ShortIf(0xd0,"loaded");c.Emit(0xaa);
            Long(c,0xbf,0x400000+directory+4);Write(c,LimitOffset);c.Emit(0xa8);
            Long(c,0xbf,0x400000+directory+2);c.Emit(0x48,0xab,0xab);
            Long(c,0xbf,0x400000+directory);c.Emit(0x48);
            c.Mark("word");c.Emit(0x88,0x88,0xbb,0xb3,1); // DEY, DEY, TYX, LDA (1,S),Y
            Long(c,0x9f,0x7e0000+NativeDemoWorkspace.Data);
            c.Emit(0x98);c.ShortIf(0xd0,"word");c.Emit(0x68);
            c.Mark("loaded");c.Emit(0x60);
        }
        internal static Program Build(int directory,int count,bool shuffle){
            Bin.Require(count>0&&count<=NativeDemoProject.Limit&&Bit+2<=NativeDemoWorkspace.StateBytes,"Invalid demo rotation size.");
            int choose=directory+count*RecordBytes;
            var c=new Code(choose&65535);
            Choose(c,directory,count,shuffle);
            int load=choose+c.Bytes.Count;
            Load(c,directory,count);c.Finish();
            if((c.Bytes.Count&1)!=0)c.Emit(0xea);
            return new Program{Choose=choose,Load=load,Bytes=c.Bytes.ToArray()};
        }
    }
}