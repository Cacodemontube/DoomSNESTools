using System;
namespace DoomSNESed {
    // IRQ reads the pad on more fields than the GSU gets a new PlayerJoy word.
    // Keep two distinct edges in the controller helper's own WRAM padding.
    // Nothing is written to cart RAM while the GSU is running.
    internal static class WeaponChordLatch {
        const int Base=ControllerPollCode.Wram;
        const int Transfer=Base+352,Last=Base+476,First=Base+478,Second=Base+480;
        internal const int Setup=Base+428;
        const int Store=0x27e4;
        internal static readonly byte[] Native={0xad,0xf4,6,0x8f,0xf0,1,0x70};
        static void Ram(TitleMenuInputCode.Code c,byte opcode,int address){
            c.Word(opcode,address);c.Emit(0x7e);
        }
        static void At(TitleMenuInputCode.Code c,int address){
            Bin.Require(c.Bytes.Count<=address-Base,"Controller edge code exceeds the mapper's WRAM space.");
            while(c.Bytes.Count<address-Base)c.Emit(0xea);
        }
        internal static void Poll(TitleMenuInputCode.Code c){
            // Preserve X (logical buttons) and the original A/Y stack slots.
            c.Emit(0xa3,3);c.Word(0x29,255);c.ShortIf(0xd0,"flush");
            c.Emit(0x8a);c.Word(0x89,0x3000);c.ShortIf(0xd0,"flush"); // menus / automap
            c.Word(0x29,0x30);c.Word(0xc9,0x30);c.ShortIf(0xd0,"released");
            c.Emit(0x8a);c.Word(0x29,0x0c00);
            c.ShortIf(0xf0,"released");
            c.Word(0xc9,0x0c00);c.ShortIf(0xf0,"released");
            Ram(c,0xcf,Last);c.ShortIf(0xf0,"pollEnd");
            Ram(c,0x8f,Last);c.Word(0x09,0x30);c.Emit(0xa8);
            Ram(c,0xaf,First);c.ShortIf(0xd0,"second");
            c.Emit(0x98);Ram(c,0x8f,First);c.ShortIf(0x80,"pollEnd");
            c.Mark("second");Ram(c,0xaf,Second);c.ShortIf(0xd0,"pollEnd");
            c.Emit(0x98);Ram(c,0x8f,Second);c.ShortIf(0x80,"pollEnd");
            c.Mark("flush");c.Word(0xa9,0);Ram(c,0x8f,First);Ram(c,0x8f,Second);
            c.Mark("released");c.Word(0xa9,0);Ram(c,0x8f,Last);
            c.Mark("pollEnd");
        }
        internal static void Append(TitleMenuInputCode.Code c){
            // _RLSwapRLXVars2. The CPU owns the bus here. ConvertJOY already
            // removed the two vertical directions, so only an edge can send one.
            At(c,Transfer);c.Word(0xad,0x06f4);Ram(c,0x0f,First);c.Emit(0x8f,0xf0,1,0x70);
            Ram(c,0xaf,Second);Ram(c,0x8f,First);c.Word(0xa9,0);Ram(c,0x8f,Second);c.Emit(0x6b);
            // Install in the freshly copied game IRQ only, never the title IRQ.
            At(c,Setup);
            byte[] call={0x22,(byte)(Transfer&255),(byte)(Transfer>>8),0x7e,0xea,0xea,0xea};
            foreach(int i in new[]{0,2,4,5}){c.Word(0xa9,Bin.U16(call,i));Ram(c,0x8f,Store+i);}
            c.Emit(0x6b);
            At(c,Last);c.Emit(0,0,0,0,0,0);
        }
    }
}
