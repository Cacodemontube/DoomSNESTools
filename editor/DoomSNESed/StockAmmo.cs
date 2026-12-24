using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // The retail subtraction operands in rlweapons3.a are signed IBT r5.
    // Replace the "any ammo" gate and both fallback scans in rlweapons2.a
    // together, within their original space in GSU bank 00.
    internal static class StockAmmo {
        const int Check=0x6c2,Use=0x6ce,Scan=0x6dd,Select=0x74b,Table=Select-16;
        static readonly int[] Address={-1,0xbfb,0xc1c,-1,0xbeb,0xa12,0xa26,0xa4a};
        static readonly int[] Ammo={-1,0x5e,0x60,-1,0x5e,0x62,0x64,0x64};
        static readonly int[] Standard={0,1,1,0,1,1,1,40};
        static readonly byte[] Native=("3d a0 2e e0 0b 06 d0 40 20 b0 09 0f 60 3e a0 2c 3e a0 2d a0 06 ff b0 85 01 9b 01 "+
            "f6 d9 01 16 3d 46 a0 5c 3f df f0 3b 0b 3d a2 ee 1e 52 13 ef 23 14 a0 00 3f df f1 6c 87 d2 d2 22 3e 7f 23 "+
            "09 1b 04 b3 76 09 f3 b2 3e 66 09 ee b2 3f 85 1e 51 ef de 3d ef 40 e0 0a 32 01 05 df d2 3d a2 ee e2 e2 "+
            "09 1e 24 0b 1b 96 b4 76 09 f4 b2 3e 66 09 ef b2 3f 85 1e 51 ef de 3d ef 40 e0 0a 0d 01 05 e0 e2 "+
            "26 3e 78 22 09 03 62 a2 06").Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
        internal const string Description="Ammo per attack, 0 to 127. Zero allows free shots. Custom costs require the full cost before firing or automatically choosing any stock weapon. Restoring every stock cost restores the retail ammo check.";
        internal static string Key(int weapon){return "weapon."+weapon+".ammoCost";}
        internal static bool Resolve(string key){return WeaponFlashLight.Weapons.Any(w=>Key(w)==key);}
        static void Validate(int cost){Bin.Require(cost>=0&&cost<=127,"Enter an ammo cost between 0 and 127.");}
        static byte[] Build(int[] costs){
            if(costs.SequenceEqual(Standard))return Native;
            var bytes=Native.Take(Scan-Check).ToList();
            // The automap and fire-button guards still branch to the original
            // return at $86db. Melee still bypasses the inventory load.
            bytes[0x6ca-Check]=0x26; // save current ammo in R6
            bytes[0x6cc-Check]=5;    // BRA scan, delay slot clears R0
            var targets=new Dictionary<string,int>{{"use",Use},{"select",Select}};
            var fixups=new Dictionary<int,string>();
            Action<string> mark=name=>targets.Add(name,Check+bytes.Count);
            Action<byte,string> branch=(op,name)=>{
                bytes.Add(op);fixups.Add(bytes.Count,name);bytes.Add(0);bytes.Add(1);
            };
            // R5 = current type (twice the slot). Custom weapons retain the
            // existing positive-ammo gate and their separate firing helper.
            bytes.AddRange(new byte[]{0x3d,0xa5,0xee,0xa0,0,0x3f,0xdf,0xa0,1,0xa1,16,0xb5,0x3f,0x61});
            branch(0x0d,"test");
            bytes.AddRange(new byte[]{0xf0,(Table+1)&255,0x87,0x1e,0x55,0xef});
            mark("test");bytes.AddRange(new byte[]{0x26,0x60});
            branch(0x0a,"use");
            // R6 = ownership bits. R4 retains the best affordable lower
            // weapon (chainsaw before fist). The first affordable higher
            // weapon wins. The loop terminates even with no weapons owned.
            bytes.AddRange(new byte[]{0xf6,0xd9,1,0x16,0x3d,0x46,0xa2,0,0xa4,0,0xb6,0x3e,0x78});
            branch(9,"loop");bytes.AddRange(new byte[]{0xa4,6});
            mark("loop");bytes.AddRange(new byte[]{0x22,0x3e,0x52,0x26,3});
            branch(9,"done");
            bytes.AddRange(new byte[]{0xb6,0x3e,0x71});branch(9,"loop");
            bytes.AddRange(new byte[]{0xb2,0x3e,0x66});branch(9,"loop");
            // Fetch this weapon's own ammo pointer and cost. Sharing bullets
            // or cells does not imply sharing a shot price.
            bytes.AddRange(new byte[]{0xf0,Table&255,0x87,0x1e,0x52,0xef,0xde,0x13,0x40,0xef,0xb3,0x60});
            branch(0x0b,"loop");
            bytes.AddRange(new byte[]{0x24,0xb2,0xb2,0x3f,0x65});branch(0x0c,"loop");
            mark("done");bytes.AddRange(new byte[]{0x22,0xb4});branch(5,"select");
            Bin.Require(Check+bytes.Count<=Table,"The weapon check exceeds its inline area by "+(Check+bytes.Count-Table)+" bytes.");
            while(Check+bytes.Count<Table)bytes.Add(1);
            for(int w=0;w<8;w++){
                Validate(costs[w]);bytes.Add((byte)Math.Max(0,Ammo[w]));bytes.Add((byte)costs[w]);
            }
            foreach(var jump in fixups){
                int delta=targets[jump.Value]-(Check+jump.Key+1);
                Bin.Require(delta>=-128&&delta<=127,"Weapon check branch is out of range.");
                bytes[jump.Key]=unchecked((byte)delta);
            }
            return bytes.ToArray();
        }
        internal static bool Installed(byte[] image){
            if(Bin.Matches(image,Check,Native))return false;
            try{return !Read(image).SequenceEqual(Standard);}
            catch(System.IO.InvalidDataException){return false;}
        }
        internal static int[] Read(byte[] data){
            Bin.Require(!RomLayout.SourceBuilt(data)&&Bin.Matches(data,Select,new byte[]{0x3e,0xa2,0xf2,0xff,0x7b,0x85,1}),
                "The native fallback weapon entry differs from Doom USA.");
            int[] costs=new int[8];
            foreach(int w in WeaponFlashLight.Weapons){
                int p=Address[w];
                Bin.Require(data[p-1]==0xa5&&data[p+1]==0xa0&&Bin.U16(data,0x76c+w*10)==Ammo[w],
                    "Unknown firing or ammo mapping for "+WeaponEngine.Weapons[w].Name+".");
                Validate(data[p]);costs[w]=data[p];
            }
            Bin.Require(Bin.Matches(data,Check,Native)||Bin.Matches(data,Check,Build(costs)),
                "The ROM has an unrecognized ammo or fallback routine. Its other weapon settings remain available.");
            return costs;
        }
        internal static int Get(EngineSettings settings,byte[] data,int weapon){
            int value;
            if(settings.Values!=null&&settings.Values.TryGetValue(Key(weapon),out value)){Validate(value);return value;}
            return Read(data)[weapon];
        }
        internal static void Set(EngineSettings settings,byte[] data,int weapon,int value){
            Bin.Require(WeaponFlashLight.Weapons.Contains(weapon),"Select an ammo weapon.");
            Validate(value);var previous=Read(data);
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(previous[weapon]==value)settings.Values.Remove(Key(weapon));else settings.Values[Key(weapon)]=value;
        }
        internal static string Shots(EngineSettings settings,byte[] data,int weapon){
            int cost=Get(settings,data,weapon);
            if(cost==0)return "Unlimited";
            var ammo=PickupEngine.Pickups[(Ammo[weapon]-0x5e)/2];
            int full=2*PickupEngine.Get(settings,data,ammo.Fields.Last());
            return (full/cost)+" shots ("+full+" "+ammo.Name.ToLowerInvariant()+")";
        }
        internal static void Apply(Rom rom,byte[] target){
            var s=rom.Project.Engine;
            if(s.Values==null||!s.Values.Keys.Any(Resolve))return;
            int[] costs=Read(rom.Bytes);
            Bin.Require(Read(target).SequenceEqual(costs),"The ammo table changed during compilation.");
            foreach(int w in WeaponFlashLight.Weapons)costs[w]=Get(s,rom.Bytes,w);
            byte[] program=Build(costs);
            Action<int,byte> write=(p,v)=>{if(target[p]!=v){target[p]=v;rom.Budget.EnginePatched++;}};
            for(int i=0;i<program.Length;i++)write(Check+i,program[i]);
            foreach(int w in WeaponFlashLight.Weapons)write(Address[w],(byte)costs[w]);
            Read(target);
        }
    }
}
