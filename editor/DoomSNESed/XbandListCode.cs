using System;
using System.Linq;
using Code=DoomSNESed.TitleMenuInputCode.Code;

namespace DoomSNESed {
    // Solo adaptation of xbmenus.a _XBMenuLevel. Enter in bank $5f in place
    // of RAGE's STA Level after Title has faded and turned the display off.
    // The title, logos, player inventory and ordinary progression stay native.
    internal static class XbandListCode {
        internal const int SkullArt=0x1fa857,Palette=0x1c1358,Start=TitleMenuPanel.LevelStore;
        // The title fade calls the sound driver after its input loop. Time
        // sampled here distinguishes a quick Start from a full title wait.
        // Leave the native fade arguments, flags and return stack intact.
        internal const int Fade=0x1ff026,SeedOffset=TitleMenuAllocation.XbandSize-27-20;
        internal static readonly byte[] NativeFade={0x22,0x6e,0x31,0x5c};
        internal static readonly byte[] SeedCode={
            0x08,0x48,0x8a,0xe2,0x20,0x8f,0xfd,0x06,0x7e,0xc2,0x20,0x68,0x28,0x5c,0x6e,0x31,0x5c
        };
        internal static bool Spins(int maps,int clock){return clock>0&&clock<128&&(maps&(maps-1))!=0;}
        internal static byte[] FadeBridge(int address){
            return new byte[]{0x22,(byte)(address+SeedOffset),(byte)((address+SeedOffset)>>8),0x5f};
        }
        const int Song=0x4efeb4,Command=0x5c316e,XFer=0x49fdb3,ScreenOn=0x52ff82,ScreenOff=0x52ffd4;
        // These are the game's four eight-byte Temp areas (rlram0.a).
        const byte Default=0,Head=2,Tile=4,Cursor=6,Joy=8,Pressed=10,Direction=12,Repeat=14;
        const byte Index=16,Last=18,Frame=20,Delay=22,Tick=24,Seconds=26,Steps=28,Interval=30;
        const int BarAddr=0x0110,BarColor=0x0120; // OAMA scratch during the menu
        internal static readonly int[] Rows={7,16,25,35,44,54,63,73,82,92,101,110,119,129,138,148,157,167,176,186,195,204};
        internal static int Matrix(int count){return count<=22?218:Math.Min(256,((count+1)*2048+443)/444*2);}
        internal static int Row(int slot,int count){return count<=22?Rows[slot]:(slot+1)*2048/Matrix(count)-2;}
        // At the old zoom only 17 full glyphs fit to the right of column 8
        // inside Doom's 216-pixel window. Keep old screens byte-compatible.
        internal static int Layout(string[] titles,bool timer){
            int longest=titles.Select(s=>s.Length).DefaultIfEmpty().Max();
            if(longest>24)return 27;
            if(longest>22)return 24;
            if(longest>17||timer&&titles.Where((s,i)=>s.Length>13&&Row(i,titles.Length)>=179&&Row(i,titles.Length)<207).Any())return 22;
            return 0;
        }
        internal static int Left(int layout){return layout==0?64:layout==27?48:40;}
        internal static int Horizontal(int layout){return layout==0?224:layout==22?240:layout==24?256:292;}
        internal static int Columns(int slot,int count,bool timer,int layout=0){
            int y=Row(slot,count);
            if(timer&&y>=179&&y<207)return layout==0?13:(196*Horizontal(layout)/256-Left(layout))/8;
            return layout==0?20:layout;
        }
        internal static byte Placeholder(int slot){
            switch(slot){case 5:return (byte)'R';case 10:return (byte)'A';case 13:return (byte)'N';case 15:return (byte)'D';case 22:return (byte)'Y';default:return 0;}
        }
        internal static byte[] Bridge(int address){
            return new byte[]{0x20,(byte)(address+TitleMenuAllocation.Display),(byte)((address+TitleMenuAllocation.Display)>>8)};
        }
        static void Long(Code c,byte opcode,int a){c.Word(opcode,a);c.Emit((byte)(a>>16));}
        static void Jsl(Code c,int a){Long(c,0x22,a);}
        static void Put(Code c,int address,int n){
            if(n==0){c.Word(0x9c,address);return;}
            c.Emit(0xa9,(byte)n);c.Word(0x8d,address);
        }
        static void Put16(Code c,int address,int n){c.Word(0xa9,n);c.Word(0x8d,address);}
        static void Word(Code c,int n){c.Emit((byte)n,(byte)(n>>8));}
        static void XferBlock(Code c,int mode,int source,int dest,int len){
            Word(c,mode);Word(c,source);Word(c,source>>16);Word(c,dest);Word(c,dest>>16);Word(c,len);Word(c,0);Word(c,0);
        }
        static void Effect(Code c,int n){c.Word(0xa0,n);c.Word(0xa9,4);Jsl(c,Command);}
        internal static void Verify(byte[] data){
            Bin.Require(!RomLayout.SourceBuilt(data)&&
                Bin.Matches(data,0x1fa2b8,new byte[]{0xc2,0x30,0xa2,0x1e,0,0xa9,0,0,0x9d,0x10,3})&&
                Bin.Matches(data,MusicTargets.IntermissionOperand+2,new byte[]{0x22,0xb4,0xfe,0x4e})&&
                Bin.Matches(data,SkullArt,new byte[]{12,0,0,1})&&
                Bin.Matches(data,0x1c3144,new byte[]{0xcc,0xce,0xe0,0xe2,0xe4,0xe6,0xe8,0xea,0xec,0xee}),
                "XBAND level selection requires the 1995 USA status, skull and music routines.");
            MapNames.Read(data);
        }
        static void NameByte(Code c,bool linked,bool next=false){
            if(linked)c.Word(0x20,next?MapNames.ReadNextX:MapNames.ReadX);
            else Long(c,0xbf,MapNames.Address+0x400000+(next?1:0));
        }
        internal static byte[] Build(int address,int[] order,int seconds,int layout=0,bool direct=false,bool linked=false){
            int count=order.Length,scale=Matrix(count);
            Bin.Require(count>0&&count<=27&&seconds>=0&&seconds<=99,"Invalid XBAND level list or countdown.");
            bool timed=seconds!=0;
            var c=new Code(address&65535);
            c.Emit(0x08,0xc2,0x30,0xda,0x5a,0x8b,0x0b,0x48); // preserve requested level while initializing
            c.Word(0xa9,0);c.Emit(0x5b,0x48,0xab,0xab);
            Jsl(c,0x407f90);c.Emit(0xc2,0x30);
            Long(c,0xaf,0x400000+MusicTargets.IntermissionOperand);Jsl(c,Song);
            c.Emit(0xe2,0x20,0xc2,0x10);c.Label(0xa2,"transfer");c.Emit(0xa9,0x5f);Jsl(c,XFer);
            Jsl(c,0x5fa2b8); // Use the live status bar digit transfer, including edited artwork.
            c.Emit(0xc2,0x30,0x68,0x85,Default);
            // Upload 58 8bpp characters into the high bytes of Mode 7 VRAM.
            c.Word(0xa2,58*64);c.Word(0x8e,0x4305);c.Word(0xa2,PickupFont.Address);c.Word(0x8e,0x4302);
            c.Word(0xa2,64);c.Word(0x8e,0x2116);
            c.Emit(0xe2,0x20);Put(c,0x4304,0x5f);Put(c,0x2115,0x80);
            c.Word(0x9c,0x4300);Put(c,0x4301,0x19);Put(c,0x420b,1);
            c.Word(0x9c,0x2115);c.Emit(0xc2,0x20,0x64,Index,0x64,Cursor);
            // Use each slot's current EMNames entry, including custom order
            // and renamed maps. Fixed holes in a retail table are not levels.
            c.Mark("row");c.Emit(0xa6,Cursor);c.LoadX("slots");c.Word(0x29,255);
            c.Emit(0xc5,Default);c.ShortIf(0xd0,"notDefault");c.Emit(0x86,Index);
            c.Mark("notDefault");c.Emit(0xa8,0x8a,0xeb,0x4a,0x18);c.Word(0x69,128+Left(layout)/8);c.Word(0x8d,0x2116);
            c.Emit(0xe2,0x20);c.LoadX("columns");c.Emit(0x85,Tile);c.Word(0xa2,0);
            c.Word(0xc0,0);c.ShortIf(0xf0,"found");
            c.Mark("skip");NameByte(c,linked);c.Emit(0xe8,0xc9,0);c.ShortIf(0xd0,"skip");
            c.Emit(0x88);c.ShortIf(0xd0,"skip");
            c.Mark("found");NameByte(c,linked);c.ShortIf(0xf0,"fallback");
            // Five normally absent levels have single-letter placeholders
            // in EMNames. Use their marker if a campaign enables those slots.
            c.Emit(0x85,Joy);NameByte(c,linked,true);c.ShortIf(0xd0,"named");
            c.Emit(0xda,0xa6,Cursor);c.LoadX("placeholders");c.Emit(0xfa,0xc5,Joy);c.ShortIf(0xf0,"fallback");
            c.Mark("named");c.Emit(0xa5,Joy);
            c.Mark("character");c.Emit(0xc9,97);c.ShortIf(0x90,"upper");
            c.Emit(0xc9,123);c.ShortIf(0xb0,"unknown");c.Emit(0x29,0xdf);
            c.Mark("upper");c.Emit(0xc9,91);c.ShortIf(0x90,"printable");
            c.Mark("unknown");c.Emit(0xa9,(byte)'?');
            c.Mark("printable");c.Emit(0x38,0xe9,32);c.Word(0x8d,0x2118);c.Emit(0xc6,Tile);
            c.ShortIf(0xf0,"endRow");c.Emit(0xe8);NameByte(c,linked);c.ShortIf(0xd0,"character");
            c.ShortIf(0x80,"endRow");
            c.Mark("fallback");c.Emit(0xc2,0x20,0xa5,Cursor,0x0a,0x0a,0xaa,0xe2,0x20);
            c.Word(0xa0,4);c.Mark("marker");c.LoadX("markers");c.Word(0x8d,0x2118);c.Emit(0xe8,0x88);c.ShortIf(0xd0,"marker");
            c.Mark("endRow");c.Emit(0xc2,0x20,0xe6,Cursor,0xa5,Cursor);c.Word(0xc9,count);c.If(0x90,"row");
            Setup(c,timed);
            c.Word(0xa9,seconds);c.Emit(0x85,Seconds);c.Word(0xa9,60);c.Emit(0x85,Tick);
            foreach(byte v in new[]{Frame,Steps,Delay,Direction,Repeat})c.Emit(0x64,v);
            c.Word(0xa9,32);c.Emit(0x85,Head);c.Call("matrix");c.Call("draw");
            Jsl(c,0x5ffe8c);c.Emit(0xe2,0x20);Put(c,0x6b0,128);Put(c,0x420c,0xc0);
            Jsl(c,ScreenOn);c.Emit(0xc2,0x30);
            c.Mark("zoomIn");c.Call("field");c.Emit(0xa5,Head);c.Word(0xc9,scale);c.ShortIf(0xb0,"arrived");
            c.Emit(0xe6,Head,0xe6,Head);c.Call("matrix");c.ShortIf(0x80,"zoomIn");
            c.Mark("arrived");c.Word(0xad,0x06b1);c.Emit(0x85,Last);
            Controls(c,count,timed);
            c.Mark("chosen");Effect(c,3);
            c.Word(0xa9,20);c.Emit(0x85,Delay);c.Mark("pause");c.Call("field");c.Emit(0xc6,Delay);c.ShortIf(0xd0,"pause");
            c.Word(0xa9,36);c.Word(0xa0,0x0201);Jsl(c,Command);
            c.Mark("zoomOut");c.Call("field");c.Emit(0xc6,Head,0xc6,Head,0xa5,Head);c.Word(0xc9,32);
            c.ShortIf(0x90,"black");c.Call("matrix");c.ShortIf(0x80,"zoomOut");
            // The first PWAD map is always entered through logical slot zero.
            c.Mark("black");Jsl(c,0x52ffc2);c.Emit(0xc2,0x30,0xa6,Index,0x8a);
            // Legacy campaigns entered the first row via the E1M1 alias.
            // New sparse campaigns must use its actual episode and map.
            if(!direct)c.ShortIf(0xf0,"useSlot");
            c.LoadX("slots");c.Mark("useSlot");
            c.Word(0x29,255);c.Word(0x8d,0x06d1);c.Emit(0x2b,0xab,0x7a,0xfa,0x28,0x60);
            // The original ramp uses M7A=D+6, D=$20 .. $da. Scale the Y
            // endpoint for a custom campaign with more than 22 active slots.
            c.Mark("matrix");c.Emit(0xa5,Head,0x18);c.Word(0x69,Horizontal(layout)-218);
            if(scale>218){c.Word(0xc9,Horizontal(layout));c.ShortIf(0x90,"width");c.Word(0xa9,Horizontal(layout));c.Mark("width");}
            c.Emit(0xe2,0x20);c.Word(0x8d,0x211b);c.Emit(0xeb);c.Word(0x8d,0x211b);
            c.Emit(0xa5,Head);c.Word(0x8d,0x211e);c.Emit(0xa5,Head+1);c.Word(0x8d,0x211e);
            c.Emit(0xc2,0x20,0x60);
            Draw(c,timed);
            c.Mark("slots");foreach(int i in order)c.Emit((byte)i);
            c.Mark("placeholders");foreach(int i in order)c.Emit(Placeholder(i));
            c.Mark("columns");for(int i=0;i<count;i++)c.Emit((byte)Columns(i,count,timed,layout));
            c.Mark("markers");foreach(int i in order)foreach(char x in MapNames.Slot(i))c.Emit((byte)(x-32));
            c.Mark("rows");for(int i=0;i<count;i++)c.Emit((byte)Row(i,count));
            c.Mark("transfer");
            int zero=address+c.Bytes.Count+12;
            XferBlock(c,0x4010,0x5f0000|(zero&65535),0,0x8000);
            XferBlock(c,0x4002,0x400000+Palette,0x4b0,512);
            XferBlock(c,8,0x400000+SkullArt,0x7f80,0);
            Word(c,0x8000);
            c.Finish();
            Bin.Require(c.Bytes.Count<=SeedOffset-TitleMenuAllocation.Display&&SeedCode.Length<=20,
                "XBAND screen exceeds its native reservation ("+c.Bytes.Count+" bytes).");
            return c.Bytes.ToArray();
        }
        static void Setup(Code c,bool timed){
            c.Word(0x9c,0x04b0); // backdrop outside the active bar
            c.Emit(0xe2,0x20);Put(c,0x2105,7);Put(c,0x2101,3);
            foreach(int reg in new[]{0x2106,0x211a,0x2133,0x212d,0x210d,0x210d,0x211c,0x211c,
                0x211d,0x211d,0x211f,0x211f,0x2120,0x2120})c.Word(0x9c,reg);
            Put(c,0x210e,255);c.Word(0x8d,0x210e);
            Put(c,0x2131,0x41);Put(c,0x2130,2);Put(c,0x212c,0x11);
            c.Word(0x9c,0x2102);c.Word(0x9c,0x2103);
            c.Word(0xa2,128);c.Mark("clearOam");
            c.Word(0x9c,0x2104);Put(c,0x2104,224);c.Word(0x9c,0x2104);c.Word(0x9c,0x2104);
            c.Emit(0xca);c.ShortIf(0xd0,"clearOam");
            c.Word(0x9c,0x2104);Put(c,0x2104,timed?10:0);
            c.Word(0xa2,30);c.Mark("clearSize");c.Word(0x9c,0x2104);c.Emit(0xca);c.ShortIf(0xd0,"clearSize");
            // Direct HDMA pair for CGADD and CGDATA. Split the upper margin
            // in two so both transfer counts always fit seven bits.
            c.Emit(0xc2,0x20);
            Put16(c,0x4360,0x2100);Put16(c,0x4362,BarAddr);
            Put16(c,0x4370,0x2202);Put16(c,0x4372,BarColor);
            c.Emit(0xe2,0x20);Put(c,0x4364,0x7e);c.Word(0x8d,0x4374);
            byte[] data={1,0,1,0,9,0,1,0,0};
            byte[] colors={1,0,0,1,0,0,9,0x80,2,1,0,0,0};
            for(int i=0;i<data.Length;i++)Put(c,BarAddr+i,data[i]);
            for(int i=0;i<colors.Length;i++)Put(c,BarColor+i,colors[i]);
            c.Emit(0xc2,0x30);
        }
        static void Draw(Code c,bool timed){
            c.Mark("field");c.Emit(0xcb,0xe6,Frame); // VBlank NMI polls controller 1
            c.Mark("draw");c.Emit(0xa6,Index,0xe2,0x20);c.LoadX("rows");
            c.Emit(0x85,Cursor,0x18,0x69,3,0x4a);c.Word(0x8d,BarAddr);c.Word(0x8d,BarColor);
            c.Emit(0x69,0);c.Word(0x8d,BarAddr+2);c.Word(0x8d,BarColor+3);
            c.Emit(0xa5,Frame,0x4a,0x4a,0x4a,0x29,2,0x09,0xf8,0x85,Tile);
            c.Emit(0xa5,Cursor,0xc9,207);c.ShortIf(0x90,"spriteY");c.Emit(0xa9,207);
            c.Mark("spriteY");c.Emit(0x85,Cursor);
            c.Word(0x9c,0x2102);c.Word(0x9c,0x2103);
            // The skull is two 2x2 frames side by side, in 4-tile rows.
            for(int n=0;n<4;n++){
                Put(c,0x2104,20+8*(n&1));c.Emit(0xa5,Cursor);
                if(n>=2)c.Emit(0x18,0x69,8);
                c.Word(0x8d,0x2104);c.Emit(0xa5,Tile,0x18,0x69,(byte)((n&1)+(n>=2?4:0)));c.Word(0x8d,0x2104);
                Put(c,0x2104,0x31);
            }
            c.Emit(0xc2,0x30);
            if(timed){
                c.Emit(0xa5,Seconds);c.Word(0xa2,0);
                c.Mark("tens");c.Word(0xc9,10);c.ShortIf(0x90,"number");c.Word(0xe9,10);c.Emit(0xe8);c.ShortIf(0x80,"tens");
                c.Mark("number");c.Emit(0xa8,0xe2,0x20);
                foreach(int x in new[]{198,214}){
                    Put(c,0x2104,x);Put(c,0x2104,190);Long(c,0xbf,0x5c3144);
                    c.Word(0x8d,0x2104);Put(c,0x2104,0x3c);c.Emit(0xbb);
                }
                c.Emit(0xc2,0x20);
            }
            c.Emit(0x60);
        }
        static void Controls(Code c,int count,bool timed){
            c.Mark("next");c.Call("field");
            c.Word(0xad,0x06b1);c.Emit(0x85,Joy,0x45,Last,0x25,Joy,0x85,Pressed,0xa5,Joy,0x85,Last);
            c.Emit(0xa5,Pressed);c.Word(0x89,0xd0c0);c.If(0xd0,"chosen");
            if(timed){
                if(count>1){c.Word(0x89,0x2000);c.If(0xd0,"spin");}
                c.Emit(0xc6,Tick);c.ShortIf(0xd0,"navigate");
                c.Word(0xa9,60);c.Emit(0x85,Tick,0xc6,Seconds);c.If(0xf0,count>1?"spin":"chosen");
            }
            c.Mark("navigate");c.Emit(0xa5,Joy);c.Word(0x29,0x0c00);
            c.ShortIf(0xf0,"released");c.Word(0xc9,0x0c00);c.ShortIf(0xd0,"held");
            c.Mark("released");c.Emit(0x64,Direction);c.Jump("next");
            c.Mark("held");c.Emit(0xc5,Direction);c.ShortIf(0xd0,"fresh");
            c.Emit(0xc6,Repeat);c.If(0xd0,"next");c.Word(0xa9,6);c.ShortIf(0x80,"step");
            c.Mark("fresh");c.Emit(0x85,Direction);c.Word(0xa9,18);
            c.Mark("step");c.Emit(0x85,Repeat,0xa5,Direction);c.Word(0x89,0x0400);
            c.ShortIf(0xd0,"down");c.Emit(0xc6,Index);c.ShortIf(0x10,"picked");
            c.Word(0xa9,count-1);c.Emit(0x85,Index);c.ShortIf(0x80,"picked");
            c.Mark("down");c.Call("advance");
            c.Mark("picked");Effect(c,5);c.Jump("next");
            c.Mark("advance");c.Emit(0xe6,Index,0xa5,Index);c.Word(0xc9,count);c.ShortIf(0x90,"endAdvance");
            c.Emit(0x64,Index);c.Mark("endAdvance");c.Emit(0x60);
            if(!timed||count<2)return;
            // xbmenus.a _XBML3000: begin at the current choice, two laps
            // plus a variable tail. Double the field delay every 16 steps.
            // The original 4-bit tail only reaches 16 rows from a fixed
            // cursor. Reduce the ROM random byte by the actual route length.
            c.Mark("spin");Effect(c,8);c.Emit(0x64,Seconds,0xa5,Frame);c.Word(0x4d,0x073a);
            c.Word(0x4d,0x06fd);c.Word(0x29,255);c.Emit(0xaa);Long(c,0xbf,0x400000);
            c.Word(0x29,255);c.Mark("mod");c.Word(0xc9,count);c.ShortIf(0x90,"tail");
            c.Word(0xe9,count);c.ShortIf(0x80,"mod");
            c.Mark("tail");c.Emit(0x18);c.Word(0x69,count*2);c.Emit(0x85,Steps);
            c.Word(0xa9,2);c.Emit(0x85,Interval);
            c.Mark("tick");Effect(c,5);c.Emit(0xa5,Interval,0x85,Delay);
            c.Mark("rolling");c.Call("field");c.Emit(0xc6,Delay);c.ShortIf(0xd0,"rolling");
            c.Emit(0xa5,Steps);c.Word(0x29,15);c.ShortIf(0xd0,"slow");
            c.Emit(0xa5,Interval);c.Word(0xc9,16);c.ShortIf(0xb0,"slow");c.Emit(0x06,Interval);
            c.Mark("slow");c.Emit(0xc6,Steps);c.ShortIf(0xf0,"spun");c.Call("advance");c.ShortIf(0x80,"tick");
            c.Mark("spun");
        }
    }
}
