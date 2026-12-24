using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // rltrace.a clips the visible list separately for each 36-column pass.
    // The pre-wall and clip lists grow down from $10000. Floor records,
    // plots and object images grow up from $9de2. A long staircase can
    // collide here even when it fits the 168-segment visibility list.
    internal static class PwadStripGuard {
        internal const int Crossings=2*RendererAdaptiveStrips.CrossingBudget;
        internal const int Tail=0x48aa;
        const int Clip=RendererSegmentClipCode.RetailHook,Draw=0x6508;
        static readonly byte[] Original=RendererSegmentClipCode.Build(RendererSegmentClipCode.RetailPC,
            RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xc8c4,0);
        static byte[] Limited(){
            var src=(byte[])Original.Clone();
            // The four branches cross the five-byte check in _TRS3600.
            // Keep CACHE, the loop start, the success path and delay slots.
            foreach(int p in new[]{0x4867,0x4871,0x4877})src[p-Clip]+=5;
            src[0x48a0-Clip]-=5;
            var bytes=new List<byte>();
            bytes.AddRange(src.Take(0x4860-Clip));
            bytes.AddRange(new byte[]{0xf6,(byte)(Crossings&255),(byte)(Crossings>>8)}); // iwt r6,#budget
            bytes.AddRange(src.Skip(0x4860-Clip).Take(0x489a-0x4860));
            // with r6 / sub r7 / bmi _TRS3800 / from r8. The delay slot
            // supplies the stock clipped-out marker. The next valid pass
            // re-clips the original endpoints, never the truncated width.
            bytes.AddRange(new byte[]{0x26,0x67,0x0b,6,0xb8});
            bytes.AddRange(src.Skip(0x489a-Clip).Take(0x48a2-0x489a));
            bytes.AddRange(EngineRamLayout.Retail.WordInstruction(true,6,"TRClipRangePtr0"));
            bytes.AddRange(src.Skip(0x48a2-Clip));
            Bin.Require(Clip+bytes.Count==0x48b5,"Unexpected native clipping code size.");
            return bytes.ToArray();
        }
        // Keep the original phase entry points. The existing automap path
        // and a normal strip bypass the clear. For a truncated strip, plot
        // colour 129 in the owned 72x144 pixels only. The gaps between tile
        // columns hold live engine lists and must never be cleared.
        sealed class Fragment {
            internal readonly int At;
            internal readonly byte[] Left,Right,Code;
            internal Fragment(int address,byte[] before,byte[] after,params byte[] code){
                At=address;Left=before;Right=after;Code=code;
            }
            internal bool Available(byte[] image){
                return Bin.Matches(image,At-Left.Length,Left)&&Bin.Matches(image,At,new byte[Code.Length])&&
                    Bin.Matches(image,At+Code.Length,Right);
            }
        }
        static readonly byte[] Trace=Limited(),Entry={0xff,5,0xde,1,1};
        static readonly Fragment[] Pieces={
            // Preserve the destination chosen by rldraw.a in R6. The
            // automap jumps directly to its original target, including
            // builds with map cycling or the gameplay overlay.
            new Fragment(0x5e05,new byte[]{0xff,0x32,0xda,0x39},new byte[]{0xf1,0x6a,1,0x31},
                0x20,0x16,0x3f,0x62,9,5,1,0xff,0xb3,0xd9,1,0x26,0x10,0xa8,0,0x3d,0x98,1),
            // Signed remaining budget in the unused TRClipRangePtr0 word.
            // VSegListEnd at $9a30 also means parts of the view may be empty.
            new Fragment(0x59b3,new byte[]{0xff,0x4e,0xd8,1},new byte[]{0xf8,6,0x6f,2},
                0x3d,0xa0,0x84,0x96,0x0b,11,1,0x3d,0xa4,0x6b,0xf0,0x30,0x9a,0x64,8,5,1,
                0xff,0xf4,0xdc,1,0xff,0x70,0xdd,1),
            // Preserve the two draw destinations in R3/R4. Skip automap.
            new Fragment(0x5cf4,new byte[]{0xff,0x32,0xda,0x39},new byte[]{0,0,0x2b,0x1c,0xb9,0x14},
                0x21,0x13,0x22,0x14,0xa0,1,0x3d,0x4e,0xa0,129,0x4e,0xf2,143,0,0xff,0xb1,0xe9,1),
            // The alignment tail after rlstatus.a _FacesDeadList ends
            // before the rlautomap.a entry, outside the camera code.
            // One PLOT per pixel in the LOOP delay slot. R2 counts rows.
            new Fragment(0x69b1,new byte[]{0xff},new byte[]{0,0,0,0xf2,0x49,0xe5,0xf1,0x94,8},
                0xfd,0xb8,0xe9,0xa1,0,0xac,72,0x3c,0x4c,0xe2,10,0xf7,1,0xff,0x66,0xdd,1),
            // RPIX flushes the pixel cache. Restore the registers
            // and continue through the saved draw destination.
            new Fragment(0x5d66,new byte[]{0xce,0xd4,0x9b,0x49},new byte[]{0,0,0x16,0x49,0xd6},
                0xa1,0,0xa2,0,0x3d,0x4c,0x23,0x11,0x24,0x12,0x26,0x10,0xa8,0,0x3d,0x98,1)
        };
        internal static bool Installed(byte[] image){
            image=PwadViewPasses.Normalize(image);
            return image!=null&&Bin.Matches(image,Clip,Trace)&&Bin.Matches(image,Draw,Entry)&&
                Pieces.All(p=>Bin.Matches(image,p.At,p.Code));
        }
        internal static bool Apply(Rom rom,byte[] image){
            if(Installed(image))return true;
            if(!Bin.Matches(image,Clip,Original)||!Bin.Matches(image,Tail,new byte[11])||
                !Bin.Matches(image,Draw-2,new byte[]{0x22,0x10,0xa8,0,0x3d,0x98,1,0x3d,0xa0,0x10})||
                !Pieces.All(p=>p.Available(image)))return false;
            Action<int,byte[]> write=(at,data)=>{
                for(int i=0;i<data.Length;i++)if(data[i]!=image[at+i]){
                    image[at+i]=data[i];rom.Budget.EnginePatched++;
                }
            };
            write(Clip,Trace);write(Draw,Entry);
            foreach(var p in Pieces)write(p.At,p.Code);
            Bin.Require(Installed(image),"Incomplete crowded strip protection.");
            WadConverter.Checksum(image);return true;
        }
    }
}
