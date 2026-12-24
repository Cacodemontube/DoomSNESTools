using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace DoomSNESed {
    // Match the native Mode 7 plane. The skull, bar and countdown are screen-
    // space elements and do not scale with the level names.
    internal sealed class XbandListSample {
        readonly int[] plane=new int[256*224],pixels=new int[256*224],palette=new int[256];
        readonly byte[] skulls,digits;
        internal readonly string[] Names;
        internal readonly int[] Slots;
        internal readonly int Duration,Scale;
        readonly int layout;
        internal XbandListSample(Rom rom,IList<GraphicReplacement> changes,int[] slots,int seconds,TextReplacement names,string[] sources,Dictionary<string,string> titles=null){
            XbandListCode.Verify(rom.Bytes);
            Slots=slots;Duration=seconds;Scale=XbandListCode.Matrix(slots.Length);
            for(int i=0;i<256;i++){
                int rgb=Bin.U16(rom.Bytes,XbandListCode.Palette+i*2);
                palette[i]=Color.FromArgb((rgb&31)*255/31,((rgb>>5)&31)*255/31,((rgb>>10)&31)*255/31).ToArgb();
            }
            skulls=HudAssets.Pixels(NativeCompression.Decode(rom.Bytes,XbandListCode.SkullArt),32,16);
            var change=changes.LastOrDefault(g=>g.Screen==8);
            digits=change==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,8),160,16):change.Pixels;
            change=changes.LastOrDefault(g=>g.Screen==PickupFont.Screen);
            var font=change==null?PickupFont.Pixels(rom.Bytes):change.Pixels;
            Bin.Require(slots.Length>0&&slots.Length<=27&&font!=null&&font.Length==4096&&digits!=null&&digits.Length==2560,
                "Invalid XBAND map count, pickup font or status digits.");
            var text=names==null?MapNames.Read(rom.Bytes):MapNames.Values(names);
            bool assigned=sources!=null&&sources.Length==slots.Length&&sources.Length>0;
            if(assigned){
                string note;
                text=MapNames.CampaignNames(MapNames.Read(rom.Bytes),names,sources,slots,titles,out note);
            }
            Names=new string[slots.Length];
            for(int i=0;i<slots.Length;i++){
                int slot=slots[i];
                string marker=sources!=null&&i<sources.Length?sources[i]:null;
                int source=assigned?-1:MapNames.SourceSlot(marker);
                string name=text[source>=0?source:slot],custom;
                if(!assigned&&names!=null&&names.MapNameOverrides!=null&&marker!=null&&names.MapNameOverrides.TryGetValue(marker,out custom))name=custom;
                if(string.IsNullOrEmpty(name)||name.Length==1&&name[0]==XbandListCode.Placeholder(source>=0?source:slot))
                    name=marker??MapNames.Slot(slot);
                Names[i]=name;
            }
            layout=XbandListCode.Layout(Names,seconds>0);
            for(int i=0;i<slots.Length;i++){
                string name=Names[i];
                int n=Math.Min(name.Length,XbandListCode.Columns(i,slots.Length,seconds>0,layout));
                for(int j=0;j<n;j++){
                    int ch=char.ToUpperInvariant(name[j]);
                    if(ch>90)ch='?';
                    if(ch<33)continue;
                    int tile=ch-33;
                    for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                        int ink=font[(tile/16*8+y)*128+tile%16*8+x];
                        if(ink!=0)plane[((i+1)*8+y)*256+XbandListCode.Left(layout)+j*8+x]=palette[ink];
                    }
                }
            }
        }
        void Sprite(byte[] art,int width,int index,int x,int y,int colors){
            for(int v=0;v<16&&v+y<224;v++)for(int u=0;u<16;u++){
                int ink=art[v*width+index*16+u];
                if(ink>0)pixels[(v+y)*256+x+u]=palette[colors+ink];
            }
        }
        internal int Hit(int y){
            for(int i=0;i<Slots.Length;i++){
                int dy=y-XbandListCode.Row(i,Slots.Length);
                if(dy>=3&&dy<12)return i;
            }
            return -1;
        }
        internal Bitmap Frame(int index,int zoom,int seconds,int frame){
            int row=XbandListCode.Row(index,Slots.Length);
            int green=Color.FromArgb(0,20*255/31,0).ToArgb();
            int black=Color.Black.ToArgb();
            int width=XbandListCode.Horizontal(layout);
            int xScale=Math.Min(width,zoom+width-218);
            for(int y=0;y<224;y++){
                int bg=y>=row+3&&y<row+12?green:black;
                int offset=(y*zoom>>8)*256;
                for(int x=0;x<256;x++){
                    int col=x*xScale>>8;
                    int pixel=col>=256?0:plane[offset+col];
                    pixels[y*256+x]=pixel!=0?pixel:bg;
                }
            }
            Sprite(skulls,32,(frame>>4)&1,20,Math.Min(207,row)+1,128);
            if(Duration>0){
                Sprite(digits,160,seconds/10,198,191,224);
                Sprite(digits,160,seconds%10,214,191,224);
            }
            return ScreenAssets.Frame(pixels,false);
        }
    }
}
