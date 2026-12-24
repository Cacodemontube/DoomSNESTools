using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // The converter creates a REJECT bit iff two sectors lie in different
    // connected components. Store the component ID once per sector instead
    // of repeating the same answer for all source/destination pairs.
    // Never use this for authored or stock arbitrary visibility matrices.
    internal static class PwadSectorGroups {
        const int Check=0x13d1;
        static readonly byte[] MatrixTest={
            0x3d,0x89,0x21,0x50,0xb1,3,3,3,0x1e,0x58,0x21,0x3e,0x77,0xb7,0x51,0x11,0x3d,0x40,0xef,0x71
        };
        // rlenemies.a, _RLET2500. At this point r0 and r1 are the sector
        // IDs, r8 is EMREJECT, ROMBR is the geometry bank. Read both IDs
        // with ROM access delay and leave the same BNE decision. No other
        // registers or branch destinations change.
        static readonly byte[] GroupTest={
            0x1e,0x58,0x21,0x58,1,1,1,1,0xef,0x21,0x1e,1,1,1,1,1,0x11,0xef,0x3f,0x61
        };
        internal static bool Installed(byte[] image){
            return image!=null&&Bin.Matches(image,Check,GroupTest)&&Branch(image);
        }
        static bool Branch(byte[] image){
            return image.Length>=Check+23&&image[Check+20]==8&&image[Check+21]==11&&image[Check+22]==0xda;
        }
        internal static bool Supported(byte[] image){
            return Bin.Matches(image,Check,MatrixTest)&&Branch(image);
        }
        internal static byte[] Groups(Map map,bool reject){
            int count=map.Sectors.Count;
            Bin.Require(count>0&&count<=255,"Invalid sector count for the connectivity table.");
            var id=new byte[count];
            if(!reject)return id;
            for(int i=0;i<count;i++)id[i]=(byte)i;
            foreach(var wall in map.Walls){
                var face=GeometryTools.Front(map,wall);
                if(face==null||face.Near<0||face.Far<0)continue;
                int a=id[face.Near],b=id[face.Far];
                if(a==b)continue;
                int low=Math.Min(a,b),high=Math.Max(a,b);
                for(int i=0;i<count;i++)if(id[i]==high)id[i]=(byte)low;
            }
            return id;
        }
        internal static byte[] Expand(byte[] group){
            int n=group.Length;
            var bytes=new byte[(n*n+7)/8];
            for(int a=0;a<n;a++)for(int b=0;b<n;b++)if(group[a]!=group[b]){
                int bit=a*n+b;bytes[bit/8]|=(byte)(1<<(bit&7));
            }
            return bytes;
        }
        internal static int Saved(Map map){
            int n=map.Sectors.Count;return (n*n+7)/8-n;
        }
        internal static byte[] Read(Rom rom,int slot,int count){
            int start=rom.A(slot,0x34fa),end=rom.A(slot,0x3530);
            Bin.Require(end-start==count&&start>=0&&end<=rom.Bytes.Length,
                "Invalid packed sector group length at "+MapNames.Slot(slot)+".");
            var bytes=Bin.Slice(rom.Bytes,start,count);
            for(int i=0;i<count;i++)
                Bin.Require(bytes[i]<=i&&bytes[bytes[i]]==bytes[i],"Invalid sector group ID at "+MapNames.Slot(slot)+".");
            return bytes;
        }
        internal static void Apply(Rom rom,byte[] image){
            if(Installed(rom.Bytes)){
                Bin.Require(Installed(image),"An engine edit changed the existing sector group comparison.");
                return;
            }
            var maps=CampaignStorage.Playable(rom.Project).ToList();
            if(!maps.Any(m=>m.GroupSight))return;
            Bin.Require(PwadBankLayout.Uses(rom.Project)&&maps.All(m=>m.GroupSight&&m.EditGeometry)&&
                Supported(rom.Bytes)&&Supported(image),
                "Packed sector groups require a complete generated campaign and the original enemy sight check.");
            Buffer.BlockCopy(GroupTest,0,image,Check,GroupTest.Length);
            rom.Budget.EnginePatched+=GroupTest.Length;
            WadConverter.Checksum(image);
        }
    }
}
