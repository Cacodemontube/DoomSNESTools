using System;
using System.Collections.Generic;
using System.Linq;
using Code=DoomSNESed.TitleMenuInputCode.Code;

namespace DoomSNESed {
    // Version 4/5 title overlay. The ordinary title has a blank second BG2
    // page. Build it once during forced blank, then switch pages and change
    // only the cursor, level and sound values on input edges in VBlank.
    // The credits use both pages, so their native display and poll stay intact.
    internal static partial class TitleMenuPanel {
        const int Page=0x7400,Width=20,Left=6,Attributes=0x3400;
        const int Blank=0xc0,Corner=0xc1,Top=0xc2,Side=0xc3,Divider=0xc4,Cursor=0xc5,Stud=0xc6;
        const int Level=0x82,Spin=0x84,State=0x86,Previous=0x88;
        internal const int LevelStore=0x1ffabc,Choose=224;
        internal static readonly byte[] NativeStore={0x8d,0xd1,6};
        internal static byte[] LevelBridge(int address){
            int pc=address+TitleMenuAllocation.Display+Choose;
            return new byte[]{0x20,(byte)pc,(byte)(pc>>8)};
        }
        static void Pad(Code c,int size,string part){
            Bin.Require(c.Bytes.Count<=size,"Title "+part+" needs "+c.Bytes.Count+" bytes in "+size+".");
            while(c.Bytes.Count<size)c.Emit(0xea);
        }
        static void Word(Code c,int value){c.Emit((byte)value,(byte)(value>>8));}
        static void Position(Code c,int row,int x){c.Word(0xa9,Page+32*row+Left+x);c.Word(0x8d,0x2116);}
        static void Cell(Code c,int id){c.Word(0xa9,Attributes|id);c.Word(0x8d,0x2118);}
        static void Tile(Code c,params string[] rows){
            Bin.Require(rows.Length==8&&rows.All(s=>s.Length==8),"Invalid title tile.");
            for(int plane=0;plane<4;plane+=2)foreach(string row in rows)for(int bit=plane;bit<=plane+1;bit++){
                int value=0;foreach(char ch in row)value=value*2+((ch-'0')>>bit&1);
                c.Emit((byte)value);
            }
        }
        static void Artwork(Code c){
            // Slot 5 is unused by the USA title. Restore the title's own RGB
            // buffer on close, including palettes supplied by graphics mods.
            c.Mark("palette");
            foreach(int rgb in new[]{0,0x101010,0x231e21,0x41393b,0x776b66,0xb7a58d,0x781700,0xaa8765,
                0xe04508,0xffc634,0xffe6a3,0xfff4dd,0x8a6e53,0xffd249,0xffc940,0xfff5dd})
                Word(c,((rgb>>19)&31)|((rgb>>6)&0x3e0)|((rgb<<7)&0x7c00));
            c.Mark("tiles");
            Tile(c,"11111111","11111111","11111111","11111111","11111111","11111111","11111111","11111111");
            Tile(c,"00011111","00145555","01433333","15389921","15399621","15366221","15322211","15311111");
            Tile(c,"11111111","55555555","33333333","11111111","11111111","11111111","11111111","11111111");
            Tile(c,"15311111","15311111","15311111","15311111","15311111","15311111","15311111","15311111");
            Tile(c,"11111111","11111111","11111111","66666666","33333333","11111111","11111111","11111111");
            Tile(c,"11911111","11999111","11999991","11999999","11888881","11886111","11611111","11111111");
            Tile(c,"11111111","11111111","11188111","11899811","11688611","11166111","11111111","11111111");
        }
        // Low bytes of one page. Mirrored right and lower bevels use three
        // small code points that the upload loop expands to PPU flip flags.
        static string Label(int action){return action==1?"NEW GAME":action==2?"MUSIC":action==3?"SOUNDS":"LEVEL";}
        static byte Glyph(char ch,bool amber){return (byte)(ch==' '?Blank:ch+(amber?96:0));}
        static byte[] Layout(int[] actions,int height,int levels){
            bool roulette=levels!=0;
            var data=Enumerable.Repeat((byte)Blank,Width*height).ToArray();
            Action<int,int,int> cell=(row,x,tile)=>data[row*Width+x]=(byte)tile;
            Action<int,int,string> text=(row,x,s)=>{
                foreach(char ch in s)cell(row,x++,Glyph(ch,row==1));
            };
            for(int row=0;row<height;row++){
                bool top=row==0,bottom=row==height-1;
                cell(row,0,top?Corner:bottom?3:Side);cell(row,Width-1,top?1:bottom?4:2);
                for(int x=1;x<Width-1;x++){
                    if(top||bottom)cell(row,x,top?Top:5);
                    if(row==2||row==3+actions.Length*2)cell(row,x,Divider);
                }
            }
            text(1,5,roulette?"XBAND SOLO":"MAIN MENU");
            cell(1,3,Stud);cell(1,16,Stud);
            for(int i=0;i<actions.Length;i++){
                text(4+2*i,4,Label(actions[i]));
            }
            int hint=height-2;
            if(roulette)text(hint-2,3,levels==1?" ONE MAP ONLY ":"SELECT TO SPIN");
            text(hint,3,"A  OK   B BACK");
            return data;
        }
        // Copy just the two shading planes of the loaded title font. Using
        // colors 5 and 9 for this copy keeps the cursor and active label gold
        // without replacing a second palette. No extra WRAM is required.
        static void AccentFont(Code c){
            c.Mark("accent");c.Word(0xa2,0x6218);
            c.Mark("accentGlyph");c.Word(0x8e,0x2116);c.Word(0xad,0x2139);
            c.Word(0xa0,8);c.Mark("readShade");c.Word(0xad,0x2139);c.Emit(0x48,0x88);c.ShortIf(0xd0,"readShade");
            c.Emit(0x8a,0x18);c.Word(0x69,96*16-8);c.Word(0x8d,0x2116);
            c.Word(0xa9,255);c.Word(0xa0,8);c.Mark("base");c.Word(0x8d,0x2118);c.Emit(0x88);c.ShortIf(0xd0,"base");
            for(int offset=15;offset>=1;offset-=2){c.Emit(0xa3,(byte)offset);c.Word(0x8d,0x2118);}
            c.Emit(0x3b,0x18);c.Word(0x69,16);c.Emit(0x1b,0x8a,0x18);c.Word(0x69,16);c.Emit(0xaa);
            c.Word(0xe0,0x65b8);c.ShortIf(0x90,"accentGlyph");c.Emit(0x60);
        }
        static void Initialize(Code c,int top,int height,int[] slots){
            c.Emit(0x22,0xb5,0xff,0x5e,0x08,0xc2,0x30,0x48,0xda,0x5a,0x8b,0xf4,0,0,0xab,0xab);
            c.Word(0xad,0x73a);c.Word(0x29,3);c.If(0xf0,"initDone");
            c.Emit(0x64,Level,0x64,Spin,0x64,State,0x64,Previous);
            if(slots.Length!=0){
                c.Word(0xa2,0);c.Emit(0xaf,0xba,0xfa,0x5f);
                c.Mark("initialLevel");c.Label(0xdf,"slots");c.Emit(0x5f);c.ShortIf(0xf0,"foundLevel");
                c.Emit(0xe8,0xe8);c.Word(0xe0,slots.Length*2);c.ShortIf(0x90,"initialLevel");
                c.Word(0xa2,0);c.Mark("foundLevel");c.Emit(0x86,Level);
            }
            // Native font uses color 7 for shade and 11 for highlight. Set
            // plane 0 on ASCII 33..90 to give glyphs a solid backing. Space
            // stays transparent on the first page. No font copy is embedded.
            c.Emit(0xe2,0x20);c.Word(0x9c,0x2115);c.Word(0xa2,0x6210);
            c.Mark("glyph");c.Word(0x8e,0x2116);c.Word(0xa0,8);c.Emit(0xa9,255);
            c.Mark("plane");c.Word(0x8d,0x2118);c.Emit(0x88);c.ShortIf(0xd0,"plane");
            c.Emit(0xc2,0x20,0x8a,0x18);c.Word(0x69,16);c.Emit(0xaa,0xe2,0x20);
            c.Word(0xe0,0x65b0);c.ShortIf(0x90,"glyph");
            c.Emit(0xa9,0x80);c.Word(0x8d,0x2115);c.Emit(0xc2,0x20);
            c.Call("accent");c.Word(0xa9,0x6000+Blank*16);c.Word(0x8d,0x2116);c.Word(0xa2,0);
            c.Mark("tile");c.LoadX("tiles");c.Word(0x8d,0x2118);c.Emit(0xe8,0xe8);c.Word(0xe0,7*32);c.ShortIf(0x90,"tile");
            c.Word(0xa2,0);c.Word(0xa9,Page+top*32+Left);
            c.Mark("mapRow");c.Emit(0x48);c.Word(0x8d,0x2116);c.Word(0xa0,Width);
            c.Mark("mapCell");c.LoadX("layout");c.Word(0x29,255);c.Word(0xc9,6);c.ShortIf(0xb0,"plainCell");
            c.Emit(0xda,0x0a,0xaa);c.LoadX("bevels");c.Emit(0xfa);
            c.Mark("plainCell");c.Word(0x09,Attributes);c.Word(0x8d,0x2118);c.Emit(0xe8,0x88);c.ShortIf(0xd0,"mapCell");
            c.Emit(0x68,0x18);c.Word(0x69,32);c.Word(0xe0,Width*height);c.ShortIf(0x90,"mapRow");
            c.Mark("initDone");c.Emit(0xab,0x7a,0xfa,0x68,0x28,0x6b);
            Pad(c,Choose,"initializer");
            if(slots.Length!=0){
                // Only consume the one-shot selection made on the title.
                // Further episode transitions and ordinary starts keep A.
                c.Emit(0x48,0xa5,State);c.Word(0xc9,0x4c56);c.ShortIf(0xd0,"defaultLevel");
                c.Emit(0x68,0xa5,Level,0x64,State);c.ShortIf(0x80,"storeLevel");
                c.Mark("defaultLevel");c.Emit(0x68);c.Mark("storeLevel");c.Emit(NativeStore);c.Emit(0x60);
            }
            Pad(c,TitleMenuDisplayCode.Size,"level entry");
        }
        static void Inputs(Code c,int[] actions,int[] slots){
            bool roulette=slots.Length>0;
            c.Word(0xad,0x73a);c.Word(0x29,3);c.ShortIf(0xd0,"title");
            c.Word(0xad,0x6f4);c.Emit(0x60);
            c.Mark("title");c.Emit(0xda,0x5a);
            c.Emit(0xa5,Previous);c.Word(0x49,65535);c.Word(0x2d,TitleMenuInputCode.Joy);c.Emit(0x85,0);
            c.Word(0xad,TitleMenuInputCode.Joy);c.Emit(0x85,Previous);
            c.Emit(0xa5,State);c.ShortIf(0x30,"open");
            c.Emit(0xa5,0);
            if(roulette){c.Word(0x89,0x2000);c.If(0xd0,"roll");}
            c.Word(0x29,0xf0ff);c.If(0xf0,"stay");c.Word(0x89,0x1000);c.If(0xf0,"direct");
            c.Word(0xa9,0x8000);c.Jump("select");
            c.Mark("open");c.Emit(0xa5,0);c.Word(0x89,0x8000);c.If(0xd0,"close");
            if(roulette){
                c.Word(0x89,0x2000);c.If(0xd0,"roll");
                c.Word(0x89,0x1000);c.If(0xd0,"proceed");
                c.Emit(0xa5,Spin);c.If(0xd0,"rolling");
            }else{
                c.Word(0x89,0x1000);c.If(0xd0,"close");
            }
            c.Emit(0xa5,0);c.If(0xf0,"stay");c.Word(0x89,0x0800);c.ShortIf(0xd0,"up");
            c.Word(0x89,0x0400);c.ShortIf(0xd0,"down");
            c.Word(0x89,0x0380);c.If(0xf0,"stay");
            c.Emit(0xa5,State);c.Word(0x29,3);
            // Left/right on an option changes its value immediately.
            for(int i=1;i<actions.Length;i++){
                c.Word(0xc9,i);c.If(0xf0,actions[i]==4?"level":"sound"+actions[i]);
            }
            c.Emit(0xa5,0);c.Word(0x89,0x80);c.If(0xd0,"proceed");c.Jump("stay");
            c.Mark("up");c.Emit(0xa5,State);c.Word(0x29,3);c.ShortIf(0xd0,"prev");
            c.Word(0xa9,actions.Length);c.Mark("prev");c.Emit(0x3a);c.ShortIf(0x80,"row");
            c.Mark("down");c.Emit(0xa5,State);c.Word(0x29,3);c.Emit(0x1a);c.Word(0xc9,actions.Length);
            c.ShortIf(0x90,"row");c.Word(0xa9,0);
            c.Mark("row");c.Word(0x09,0x8000);c.Jump("select");
            foreach(int action in actions.Where(a=>a==2||a==3)){
                c.Mark("sound"+action);c.Word(0xa9,action);c.Call("audio");c.Jump("draw");
            }
            if(roulette){
                c.Mark("level");c.Emit(0xa5,0);c.Word(0x89,0x0080);c.If(0xd0,"proceed");
                c.Word(0x89,0x0100);c.ShortIf(0xd0,"advance");
                c.Emit(0xa5,Level);c.ShortIf(0xd0,"previous");c.Word(0xa9,slots.Length*2);
                c.Mark("previous");c.Emit(0x3a,0x3a);c.ShortIf(0x80,"newIndex");
                // The native title loop decrements X once per frame. Use its
                // phase as a single-pad seed, then ease out for the last steps.
                c.Mark("roll");
                if(slots.Length>1){
                    c.Emit(0x8a);c.Word(0x29,255);
                    c.Mark("mod");c.Word(0xc9,slots.Length);c.ShortIf(0x90,"seed");
                    c.Word(0xe9,slots.Length);c.ShortIf(0x80,"mod");
                    c.Mark("seed");c.Emit(0x18);c.Word(0x69,16);c.Emit(0xeb,0x1a,0x85,Spin);
                    c.ShortIf(0x80,"advance");
                }else c.ShortIf(0x80,"advance");
                c.Mark("rolling");
                c.Emit(0xa5,0);c.Word(0x89,0x0080);c.ShortIf(0xd0,"stop");
                c.Emit(0xc6,Spin,0xa5,Spin);c.Word(0x89,255);c.If(0xd0,"stay");
                c.Emit(0x38);c.Word(0xe9,256);c.ShortIf(0xf0,"stop");
                c.Emit(0x85,Spin);c.Word(0xc9,0x0900);c.ShortIf(0x90,"slow");
                c.Emit(0xe6,Spin);c.ShortIf(0x80,"advance");
                c.Mark("slow");c.Emit(0xeb,0x49,0xff,0xff,0x18);c.Word(0x69,11);c.Emit(0x05,Spin,0x85,Spin);
                c.Mark("advance");c.Emit(0xa5,Level,0x1a,0x1a);c.Word(0xc9,slots.Length*2);c.ShortIf(0x90,"newIndex");
                c.Word(0xa9,0);c.Mark("newIndex");c.Emit(0x85,Level);c.Word(0xa9,0x8001);c.ShortIf(0x80,"select");
                c.Mark("stop");c.Emit(0x64,Spin);c.ShortIf(0x80,"draw");
            }
            c.Mark("close");c.Emit(0x64,Spin);c.Word(0xa9,0);
            c.Mark("select");c.Emit(0x85,State);c.Mark("draw");c.Call("paint");
            c.Mark("stay");c.Emit(0x7a,0xfa);c.Word(0xa9,0);c.Emit(0x60);
            c.Mark("proceed");c.Emit(0x64,State);c.Call("paint");
            if(roulette){
                c.Emit(0xa6,Level);c.LoadX("slots");c.Emit(0x85,Level);
                c.Word(0xa9,0x4c56);c.Emit(0x85,State);
            }
            c.Mark("direct");c.Emit(0x7a,0xfa);c.Word(0xa9,1);c.Emit(0x60);
        }
        static void Redraw(Code c,int top,int[] actions,int[] slots){
            c.Mark("paint");c.Emit(0x8b,0xf4,0,0,0xab,0xab,0xcb,0xe2,0x20,0xa9,80);
            c.Word(0x8d,0x2121);c.Word(0xa2,0);
            c.Emit(0xa5,State+1);c.ShortIf(0x30,"menuColors");
            c.Emit(0xa9,0x71);c.Word(0x8d,0x2108);
            c.Mark("restorePalette");c.Word(0xbd,0x550);c.Word(0x8d,0x2122);c.Emit(0xe8);
            c.Word(0xe0,32);c.ShortIf(0xd0,"restorePalette");c.Emit(0xc2,0x20,0xab,0x60);
            c.Mark("menuColors");c.LoadX("palette");c.Word(0x8d,0x2122);c.Emit(0xe8);
            c.Word(0xe0,32);c.ShortIf(0xd0,"menuColors");
            c.Emit(0xa9,0x74);c.Word(0x8d,0x2108);c.Emit(0xa9,0x80);c.Word(0x8d,0x2115);c.Emit(0xc2,0x20);
            for(int i=0;i<actions.Length;i++){
                int row=top+4+i*2;
                Position(c,row,2);
                c.Emit(0xa5,State);c.Word(0xc9,0x8000+i);c.ShortIf(0xf0,"selected"+i);
                c.Word(0xa9,Attributes|Blank);c.Word(0xa2,i*16);c.ShortIf(0x80,"cursor"+i);
                c.Mark("selected"+i);c.Word(0xa9,Attributes|Cursor);c.Word(0xa2,i*16+8);
                c.Mark("cursor"+i);c.Word(0x8d,0x2118);Cell(c,Blank);
                c.Word(0xa0,8);c.Call("name");
                if(actions[i]==1)continue;
                if(actions[i]==4){
                    Position(c,row,13);c.Emit(0xa6,Level);
                    Cell(c,'E');c.LoadX("digits");c.Word(0x29,255);c.Word(0x09,Attributes);c.Word(0x8d,0x2118);
                    Cell(c,'M');c.LoadX("digits");c.Emit(0xeb);c.Word(0x29,255);c.Word(0x09,Attributes);c.Word(0x8d,0x2118);
                    if(slots.Length>1){Position(c,row,12);Cell(c,Cursor|0x4000);Position(c,row,17);Cell(c,Cursor);}
                    continue;
                }
                Position(c,row,14);
                c.Word(0xad,actions[i]==2?TitleMenuActionCode.Music:TitleMenuActionCode.Sounds);
                c.ShortIf(0xf0,"off"+i);Cell(c,Blank);Cell(c,'O');Cell(c,'N');c.ShortIf(0x80,"next"+i);
                c.Mark("off"+i);Cell(c,'O');Cell(c,'F');Cell(c,'F');c.Mark("next"+i);
            }
            if(slots.Length>1){
                Position(c,top+actions.Length*2+4,3);
                c.Word(0xa2,actions.Length*16);c.Emit(0xa5,Spin);c.ShortIf(0xf0,"hint");
                c.Word(0xa2,actions.Length*16+14);c.Mark("hint");c.Word(0xa0,14);c.Call("name");
            }
            c.Emit(0xab,0x60);
            c.Mark("name");c.LoadX("labels");c.Word(0x29,255);c.Word(0x09,Attributes);c.Word(0x8d,0x2118);
            c.Emit(0xe8,0x88);c.ShortIf(0xd0,"name");c.Emit(0x60);
        }
        static readonly int[] Bevels={Blank,Corner|0x4000,Side|0x4000,Corner|0x8000,Corner|0xc000,Top|0x8000};
        internal static int[] Entries(int visibility,bool roulette){
            var menu=TitleMenuInputCode.Actions(visibility).ToList();
            if(roulette)menu.Insert(1,4);
            return menu.ToArray();
        }
        internal static int Rows(int[] actions,bool roulette){return actions.Length*2+6+(roulette?2:0);}
        internal static int TopRow(int height){return (28-height)/2+2;}
        internal static byte[] Build(int address,int visibility,int[] slots){
            var actions=Entries(visibility,slots.Length>0);
            int height=Rows(actions,slots.Length>0),top=TopRow(height);
            var c=new Code(address&65535);
            Initialize(c,top,height,slots);Inputs(c,actions,slots);Redraw(c,top,actions,slots);
            AccentFont(c);
            c.Mark("audio");
            var audio=TitleMenuActionCode.Build(0);
            int length=Array.LastIndexOf(audio,(byte)0x60)+1;
            // Rebuild the dispatcher at its final address to resolve its jumps.
            c.Emit(TitleMenuActionCode.Build((address+c.Bytes.Count)&65535).Take(length).ToArray());
            // The campaign compiler maps the first chosen map to logical slot zero.
            // Its next-level route lives there even if the data fits in a later slot.
            c.Mark("slots");for(int i=0;i<slots.Length;i++)Word(c,i==0?0:slots[i]);
            c.Mark("digits");foreach(int slot in slots)c.Emit((byte)('1'+slot/9),(byte)('1'+slot%9));
            c.Mark("bevels");
            foreach(int tile in Bevels)Word(c,tile);
            c.Mark("labels");
            foreach(int action in actions)foreach(bool amber in new[]{false,true})
                foreach(char ch in Label(action).PadRight(8))c.Emit(Glyph(ch,amber));
            if(slots.Length>1){
                foreach(char ch in "SELECT TO SPIN")c.Emit(Glyph(ch,false));
                foreach(char ch in "  SPINNING    ")c.Emit(Glyph(ch,true));
            }
            c.Mark("layout");c.Emit(Layout(actions,height,slots.Length));
            Artwork(c);c.Finish();
            Bin.Require(c.Bytes.Count<=TitleMenuDisplayCode.Size+TitleMenuAllocation.PollLength-27,"Title program overlaps the stored campaign order.");
            Pad(c,TitleMenuDisplayCode.Size+TitleMenuAllocation.PollLength,"menu");
            return c.Bytes.ToArray();
        }
    }
}
