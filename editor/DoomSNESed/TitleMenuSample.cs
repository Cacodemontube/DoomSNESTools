using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace DoomSNESed {
    internal static partial class TitleMenuPanel {
        // Use the same tile data, glyph ranges, flips, palette and row spacing
        // as the native uploader. All artwork comes from the current project.
        internal sealed class Sample {
            readonly int[] background;
            readonly int[] palette=new int[16];
            readonly byte[][] glyphs=new byte[256][];
            readonly int[] layout;
            internal readonly int[] Actions,Slots;
            internal readonly int FirstRow;
            internal const int PanelLeft=Left*8;
            internal const int PanelWidth=Width*8;
            internal Sample(Rom rom,IList<GraphicReplacement> changes,int mask,int[] slots){
                Slots=slots;
                Actions=Entries(mask,slots.Length!=0);
                int rows=Rows(Actions,slots.Length!=0);
                FirstRow=TopRow(rows)*8;
                layout=Layout(Actions,rows,slots.Length).Select(i=>i<6?Bevels[i]:(int)i).ToArray();
                var screen=changes.LastOrDefault(g=>g.Screen==2);
                background=ScreenAssets.Colors(rom,2,screen);
                var art=new TitleMenuInputCode.Code(0);
                Artwork(art);
                var bytes=art.Bytes.ToArray();
                for(int i=0;i<16;i++){
                    int rgb=Bin.U16(bytes,i*2);
                    palette[i]=Color.FromArgb((rgb&31)*255/31,((rgb>>5)&31)*255/31,((rgb>>10)&31)*255/31).ToArgb();
                }
                var border=HudAssets.Pixels(Bin.Slice(bytes,32,7*32),8,56);
                for(int id=Blank;id<=Stud;id++)glyphs[id]=Bin.Slice(border,(id-Blank)*64,64);
                var change=changes.LastOrDefault(g=>g.Screen==6);
                var font=change==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,6),128,56):change.Pixels;
                Bin.Require(font!=null&&font.Length>=128*32,"The staged title font has too few tiles.");
                for(int i=33;i<=90;i++){
                    int offset=(i-32)/16*1024+(i-32)%16*8;
                    var plain=glyphs[i]=new byte[64];
                    var accent=glyphs[i+96]=new byte[64];
                    for(int j=0;j<64;j++){
                        int value=font[offset+(j/8)*128+j%8];
                        plain[j]=(byte)((value&15)|1);
                        accent[j]=(byte)((value&12)|1);
                    }
                }
            }

            internal Bitmap Frame(bool open,int selected,int index,bool music,bool effects,bool spinning){
                if(!open)return ScreenAssets.Frame(background,false);
                var pixels=(int[])background.Clone();
                var cells=(int[])layout.Clone();
                Action<int,int,string,bool> text=(r,x,value,amber)=>{
                    foreach(char ch in value)cells[r*Width+x++]=Glyph(ch,amber);
                };
                for(int i=0;i<Actions.Length;i++){
                    int row=4+i*2;
                    if(i==selected){
                        cells[row*Width+2]=Cursor;
                        text(row,4,Label(Actions[i]),true);
                    }
                    if(Actions[i]==4){
                        int slot=Slots[index];
                        text(row,13,"E"+(slot/9+1)+"M"+(slot%9+1),false);
                        if(Slots.Length>1){
                            cells[row*Width+12]=Cursor|0x4000;
                            cells[row*Width+17]=Cursor;
                        }
                    }else if(Actions[i]!=1){
                        bool enabled=Actions[i]==2?music:effects;
                        text(row,14,enabled?" ON":"OFF",false);
                    }
                }
                if(spinning&&Slots.Length>1)text(4+Actions.Length*2,3,"  SPINNING    ",true);
                for(int i=0;i<cells.Length;i++){
                    int tile=cells[i],x=PanelLeft+(i%Width)*8,y=FirstRow+(i/Width)*8;
                    byte[] data=glyphs[tile&255];
                    for(int row=0;row<8;row++){
                        int source=((tile&0x8000)!=0?7-row:row)*8;
                        int target=(y+row)*256+x;
                        for(int col=0;col<8;col++){
                            int ink=data[source+((tile&0x4000)!=0?7-col:col)];
                            if(ink!=0)pixels[target+col]=palette[ink];
                        }
                    }
                }
                return ScreenAssets.Frame(pixels,false);
            }
        }
    }
}
