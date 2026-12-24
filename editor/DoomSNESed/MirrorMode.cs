using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace DoomSNESed {
    // Mirror both BG1 buffer maps at initialization. BG2, OAM, the title and
    // world geometry are independent. There is no per-frame framebuffer copy.
    public static class MirrorMode {
        public const string Key="world.mirror";
        const int TileMap=0x1fa047, Font=0x6580;
        public static bool Active(byte[] image){
            return image!=null && image.Length>=0x200000 && image[TileMap]==0xa2 &&
                Bin.U16(image,TileMap+1)==0x4000 && image[TileMap+130]==0xca && image[TileMap+131]==0xca;
        }
        public static bool Get(EngineSettings settings,byte[] image){
            int value;
            if(settings==null || settings.Values==null || !settings.Values.TryGetValue(Key,out value))return Active(image);
            Bin.Require(value==0||value==1,"Mirror mode must be on or off.");
            return value==1;
        }
        public static void Set(EngineSettings settings,byte[] image,bool enabled){
            Bin.Require(!RomLayout.SourceBuilt(image),"Mirror mode requires the 1995 USA engine layout.");
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(enabled==Active(image))settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;
        }
        // Each call fills nine columns. X carries the horizontal flip bit for
        // TXA, so subtract it from the long stores and count down across all
        // three 72-pixel strips. Keep the 0x480-byte second-page displacement.
        static byte[] MapCode(bool mirror){
            int flip=mirror?0x4000:0;
            var bytes=new List<byte>();
            Action<int,int> word=(op,n)=>bytes.AddRange(new[]{(byte)op,(byte)n,(byte)(n>>8)});
            word(0xa2,flip);bytes.Add(0x8a);
            for(int i=0;i<6;i++){
                if(i==3)word(0xa2,flip+0x480);
                if(i!=0)word(0xa9,flip+0xa2*(i==5?2:i));
                if(i<5)word(0x20,0xa06c);
            }
            word(0xa0,8);
            for(int row=0;row<18;row++){
                int address=0x7f0002+row*64+(mirror?52-flip:0);
                word(0x9f,address);bytes.Add((byte)(address>>16));bytes.Add(0x1a);
            }
            byte step=mirror?(byte)0xca:(byte)0xe8;
            bytes.AddRange(new byte[]{step,step,0x88,0x10,0xa1,0x60});
            return bytes.ToArray();
        }
        // _RLText reads characters left to right. In a reflected strip its
        // first glyph starts at x=71. PLOT increments x, so back up two pixels
        // after each one. The paired loop fits in the original routine.
        static byte[] FontCode(bool mirror){
            var c=new List<byte>();
            if(mirror)c.AddRange(new byte[]{0xa1,71});
            c.AddRange(new byte[]{0x23,0xbc,0x0b,6,1,0x3d,0x43,5,8,0xdc,0xbd,0x3f,0xdf,0x2c,0x1e,0xdc,0xef,0x4d,9,
                (byte)(mirror?0x38:0x3a),0x96,0x13,0x96,0xa0,0x5f,0x3f,0xdf,0xba,0x1e,0x53,0xbe,0x69,0xa3,8,10,7,0x21,5,0xd9,
                (byte)(mirror?0x63:0x53),0x21,0x3e,(byte)(mirror?0x58:0x68)});
            if(mirror)c.AddRange(new byte[]{0xa4,4,0xdf,0xde,0x4c,0xe1,0xe1,0xdf,0xde,0x4c,0xe1,0xe1,0xe4,8,0xf3,1});
            else for(int i=0;i<8;i++)c.AddRange(new byte[]{0xdf,0xde,0x4c});
            while(c.Count<67)c.Add(1);
            c.AddRange(new byte[]{0xd2,0xe3,8,(byte)(mirror?0xe4:0xe2),0x21,0x22,0x3e,0x68,5,(byte)(mirror?0xb6:0xb4),0x23,0x9b,1});
            return c.ToArray();
        }
        static byte[] MapLabel(bool mirror){
            return new byte[]{0xf2,0x49,0xe5,0xf1,(byte)(mirror?0x80:0x94),8,5,16,1,0xf2,0x28,0xe5,0xf1,0x8a,8,5,7,1,
                0xf2,0x0d,0xe5,0xf1,(byte)(mirror?0x94:0x80),8};
        }
        internal static void Apply(Rom rom,byte[] image){
            var settings=rom.Project.Engine;
            if(settings==null||settings.Values==null||!settings.Values.ContainsKey(Key))return;
            bool before=Active(image),after=Get(settings,image);
            Bin.Require(!RomLayout.SourceBuilt(image),"Mirror mode requires the 1995 USA engine layout.");
            var circle=CircleStrafeAllocation.Find(image);
            var hud=GameplayHudSettings.Find(image);
            var changes=new Dictionary<int,byte[]>();
            Action<int,byte[],byte[]> stage=(address,original,data)=>{
                Bin.Require(original.Length==data.Length && Bin.Matches(image,address,original),
                    "Mirror mode found different native code at ROM offset "+address.ToString("X6")+". No other patch will be overwritten.");
                changes.Add(address,data);
            };
            stage(TileMap,MapCode(before),MapCode(after));
            stage(Font,FontCode(before),FontCode(after));
            stage(0x69c5,MapLabel(before),MapLabel(after));
            for(int strip=0;strip<3;strip++)stage(LineTextMessageCode.Hooks[strip],
                LineTextMessageCode.Original(strip,before),LineTextMessageCode.Original(strip,after));
            foreach(int pos in new[]{0x1c9,0x1d7}){
                bool positive=pos==0x1c9;
                stage(pos,new byte[]{0xf2,0,(byte)(positive^before?0x40:0xc0)},new byte[]{0xf2,0,(byte)(positive^after?0x40:0xc0)});
            }
            stage(0x23a,CircleStrafeTurnCode.NativeRotation(before).Skip(10).ToArray(),
                CircleStrafeTurnCode.NativeRotation(after).Skip(10).ToArray());
            if(before==after)return;
            foreach(var pair in changes){
                for(int i=0;i<pair.Value.Length;i++)if(image[pair.Key+i]!=pair.Value[i])rom.Budget.EnginePatched++;
                Buffer.BlockCopy(pair.Value,0,image,pair.Key,pair.Value.Length);
            }
            // Existing optional code blocks are validated before the mode
            // changes, then rebuilt so the compactor sees the new orientation.
            Action<int,byte[]> replace=(address,data)=>{
                Buffer.BlockCopy(data,0,image,address,data.Length);
                foreach(var blob in rom.EngineBlocks.Where(x=>x.InitialAddress==address)){
                    Bin.Require(data.Length==blob.Data.Length,"Mirror mode encountered a resized helper.");
                    Buffer.BlockCopy(data,0,blob.Data,0,data.Length);
                }
            };
            if(circle!=null)replace(circle.Address,CircleStrafeAllocation.Data(circle.Address,circle.Normal,circle.Running,
                circle.Enabled,circle.AlwaysRun,circle.RunEnabled,circle.MouseYaw,after));
            if(hud!=null){
                int payload=hud.InitialAddress+16;
                replace(hud.InitialAddress,EngineStorage.Wrap(GameplayHudProgram.Build(image,payload,GameplayHudSettings.Mask(hud.Data,16)),
                    GameplayHudLayout.Kind,payload>>16));
            }
        }
    }

    public sealed class MirrorProperties {
        readonly EngineSettings settings;
        readonly byte[] image;
        public MirrorProperties(EngineSettings settings,byte[] image){this.settings=settings;this.image=image;}
        [Category("World and automap"), DisplayName("Mirror mode"),
         Description("Flip the world and automap left to right. Turning and strafing follow the screen. Keep weapons, messages, the status bar and menus readable. Applies to every level in the ROM.")]
        public bool Enabled{get{return MirrorMode.Get(settings,image);}set{MirrorMode.Set(settings,image,value);}}
    }
}
