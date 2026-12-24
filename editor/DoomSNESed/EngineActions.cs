using System;
namespace DoomSNESed {
    // Native action classifications transcribed from DoomFX ripdoom3.asm.
    public static class EngineActions {
        // Private tool-authored actions do not index the retail 110-entry
        // classifications or participate in sector motion tables.
        public static int Index(Wall wall){if(LineTextDocument.IsAction(wall.Type)){Bin.Require(wall.TextTrigger!=null,"A text trigger requires explicitly authored text.");return 0;}Bin.Require(wall.Type>=0&&wall.Type<Flags.Length,"Unknown native linedef action.");return wall.Type;}
        public static int TriggerFlags(Wall wall){return LineTextDocument.IsAction(wall.Type)?(Index(wall)==0?(LineTextDocument.IsUse(LineTextDocument.Mode(wall,new LineTextOptions()))?8:4):0):Flags[Index(wall)];}
        // Manual doors use the back side. Exits and ordinary walls may
        // carry a PC editor tag without needing any matching sector.
        internal static bool NeedsSectorTag(int type){
            return Doors[type]==2||Floors[type]!="0"||Lifts[type]!="0"||Ceilings[type]!="0"||
                   type==7||type==8||type==39||type==97;
        }
        public static readonly byte[] Flags={0x00,0x28,0x04,0x04,0x00,0x04,0x00,0x08,0x04,0x08,0x04,0x08,0x00,0x04,0x08,0x00,0x04,0x00,0x08,0x04,0x08,0x08,0x04,0x08,0x00,0x00,0x08,0x08,0x08,0x08,0x04,0x08,0x08,0x08,0x08,0x04,0x04,0x04,0x04,0x14,0x00,0x00,0x08,0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x08,0x04,0x00,0x00,0x00,0x04,0x00,0x04,0x04,0x00,0x08,0x08,0x08,0x00,0x00,0x00,0x00,0x00,0x00,0x08,0x00,0x00,0x04,0x04,0x04,0x00,0x04,0x00,0x00,0x00,0x00,0x04,0x00,0x00,0x00,0x04,0x04,0x14,0x04,0x04,0x04,0x00,0x00,0x00,0x00,0x00,0x14,0x04,0x00,0x00,0x00,0x08,0x08,0x00,0x00,0x00,0x00,0x00,0x00};
        public static readonly byte[] Doors={0,1,2,2,0,0,0,0,0,0,0,0,0,0,0,0,2,0,0,0,0,0,0,0,0,0,1,1,1,2,0,1,1,1,1,0,0,0,0,0,0,0,2,0,0,0,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0,2,0,2,0,0,0,0,0,0,0,0,0,0,0,2,0,0,0,0,0,0,0,0,0,0,2,0,0,0,2,0,0,0,0,0,0,0,0,0,0,0,0,2,0,0,0,0,0,0};
        public static readonly string[] Floors={"0","0","0","0","0","GetSectorLIC","0","0","0","GetSectorDonut","0","0","0","0","GetSectorF32","0","0","0","GetSectorNHEF","GetSectorHEF","GetSectorNHEF","0","GetSectorNHEF","GetSectorLEF","0","0","0","0","0","0","GetSectorF64","0","0","0","0","0","GetSectorHEF8","GetSectorLEF","GetSectorLEF","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","GetSectorLIC8","0","GetSectorF24","GetSectorF24","0","0","0","0","0","0","0","0","0","0","GetSectorHEF8","0","0","0","0","0","0","0","0","0","0","0","GetSectorLEF","0","0","0","0","0","0","0","0","GetSectorLIC","0","0","0","0","0","0","GetSectorHEF8","0","0","0","GetSectorHEF","0","0","0","0","0","0","0"};
        public static readonly string[] Lifts={"0","0","0","0","0","0","0","0","0","0","GetLiftHeights","0","0","0","0","0","0","0","0","0","0","GetLiftHeights","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","GetLiftHeights","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","GetMovingFloorHeights","GetLiftHeights","GetMovingFloorHeights","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0"};
        public static readonly string[] Ceilings={"0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","1","1","0","0","1","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0","0"};
    }
}
