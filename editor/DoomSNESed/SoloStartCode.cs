using System;
using Code=DoomSNESed.TitleMenuInputCode.Code;

namespace DoomSNESed {
    // Solo adaptation of xbpatches.a _XBRLReSpawnPlayer. Select the location
    // before _RILO2600 asks the GSU for the sector. The original actor record,
    // type, collision, list linkage and _RLMObjects ordering remain intact.
    internal static class SoloStartCode {
        internal const int Title=0x1ff020,Init=0x1ffaee,Position=0x1f3aac,Angle=0x1f3b46;
        internal const int Fade=0,Seed=20,Pick=76,Size=256;
        internal static readonly int[] Hooks={Title,Init,Position,Angle};
        internal static readonly byte[][] Native={
            new byte[]{0xa9,0x24,0,0xa0,1,2},
            new byte[]{0x22,0xca,0x9e,0x5f},
            new byte[]{0xa0,2,0,0xb7,0x18,0x8f,0x0e,0x30,0,0xa0,4,0,0xb7,0x18},
            new byte[]{0x18}
        };
        static byte[] Call(int address){return new byte[]{0x22,(byte)address,(byte)(address>>8),(byte)(0x40+(address>>16))};}
        internal static byte[][] Bridges(int address){
            var code=address+SoloStartAllocation.Header;
            var fade=new byte[]{0,0,0,0,0xea,0xea};
            Call(code+Fade).CopyTo(fade,0);
            var position=(byte[])Native[2].Clone();
            Call(code+Pick).CopyTo(position,0);
            position[4]=0xea;position[13]=0x14;
            return new[]{fade,Call(code+Seed),position,new byte[]{0x14}};
        }
        static void Pad(Code c,int size){
            Bin.Require(c.Bytes.Count<=size,"Solo start code exceeds its native reservation by "+(c.Bytes.Count-size)+" bytes.");
            while(c.Bytes.Count<size)c.Emit(0xea);
        }
        internal static byte[] Build(int address,int mode){
            var c=new Code(address&65535);
            // The title wait loop leaves the countdown in X. Save only its low
            // byte in the unused byte after VBlankTotal (rlram1.a). Restore the
            // exact fade command, including both register widths.
            c.Emit(0x8a,0xe2,0x20,0x8f,0xfd,6,0x7e,0xc2,0x20);
            c.Emit(Native[0]);c.Emit(0x6b);
            Pad(c,Seed);
            // RAGE5000 enters A8. Capture ExitLevel before _RLInit clears it.
            // Keep a previous seed on -2 (death) and -1 (manual restart) in
            // once-per-level mode. Mix the last field count, level and the
            // XBAND selector's final frame when a fresh choice is requested.
            c.Emit(0x08,0x48,0xaf,0xe8,1,0x70,0xc9,0xfe);
            if(mode==1)c.ShortIf(0xb0,"keep");
            c.Emit(0xaf,0xfd,6,0x7e,0x4f,0xfc,6,0x7e,0x4f,0x14,0,0x7e,0x18,0x6f,0xd1,6,0x7e,0x69,0x61,0x8f,0xfd,6,0x7e);
            c.Mark("keep");c.Emit(0x68,0x28,0x5c,0xca,0x9e,0x5f);
            Pad(c,Pick);
            // DBR $70, 16-bit registers. Temp3+2 = count/remainder, Temp3+4
            // is a private long pointer. Temp4 ($18), the loader's cursor,
            // must still point to the original record when the loop advances.
            c.Emit(0xa5,0x1a,0x85,0x16,0xa5,4);c.Word(0x29,0xff00);
            c.ShortIf(0xf0,"player");
            c.Mark("normal");c.Emit(0xa5,0x18,0x85,0x14);
            c.Mark("read");c.Word(0xa0,2);c.Emit(0xb7,0x14,0x6b);
            c.Mark("player");c.Emit(0xaf,0xd1,6,0x7e);c.Word(0xc9,27);c.ShortIf(0xb0,"normal");
            c.Emit(0xda,0x8b,0x4b,0xab,0x0a,0xaa);c.Label(0xbd,"table");c.Emit(0xaa,0xda,0x64,0x12);
            c.Mark("count");c.Label(0xbd,"table");c.Word(0x89,128);c.ShortIf(0xd0,"total");
            c.Emit(0x24,0x1e);c.ShortIf(0xf0,"next");c.Emit(0xe6,0x12);
            c.Mark("next");c.Emit(0xe8);c.ShortIf(0x80,"count");
            c.Mark("total");c.Emit(0xa5,0x12);c.ShortIf(0xd0,"random");
            c.Emit(0xfa,0xab,0xfa);c.ShortIf(0x80,"normal");
            // random.a places the 256-byte table at $40:0000. Compute the
            // unsigned remainder in 16 steps, independent of start count.
            c.Mark("random");c.Emit(0xaf,0xfd,6,0x7e);c.Word(0x29,255);
            c.Emit(0xaa,0x85,0x14,0xbf,0,0,0x40,0xeb);c.Word(0x29,0xff00);c.Emit(0x05,0x14,0x85,0x14);
            c.Word(0xa2,16);c.Word(0xa9,0);
            c.Mark("divide");c.Emit(0x06,0x14,0x2a,0xc5,0x12);c.ShortIf(0x90,"bit");c.Emit(0xe5,0x12);
            c.Mark("bit");c.Emit(0xca);c.ShortIf(0xd0,"divide");
            c.Emit(0x85,0x12,0xfa,0xaf,0x9c,0,0x70,0x85,0x14);
            // Masks are keyed by deathmatch marker ordinal. Repacking or
            // moving multiplayer-only extras never invalidates the indices.
            c.Mark("scan");c.Emit(0xa7,0x14);c.ShortIf(0xf0,"fallback");
            c.Word(0x29,0xff00);c.Word(0xc9,0x0400);c.ShortIf(0xd0,"length");
            c.Label(0xbd,"table");c.Word(0x89,128);c.ShortIf(0xd0,"fallback");
            c.Emit(0xe8,0x24,0x1e);c.ShortIf(0xf0,"angular");
            c.Emit(0xc6,0x12);c.ShortIf(0x30,"chosen");c.ShortIf(0x80,"angular");
            c.Mark("length");c.Word(0xc9,0x0600);c.ShortIf(0xb0,"ordinary");
            c.Mark("angular");c.Emit(0xe6,0x14,0xe6,0x14);
            c.Mark("ordinary");c.Emit(0xa5,0x14,0x18);c.Word(0x69,6);c.Emit(0x85,0x14);c.ShortIf(0x90,"scan");
            c.Mark("fallback");c.Emit(0xa5,0x18,0x85,0x14);
            c.Mark("chosen");c.Emit(0xab,0xfa);c.Jump("read");
            Pad(c,Size);c.Mark("table");c.Finish();return c.Bytes.ToArray();
        }
    }
}
