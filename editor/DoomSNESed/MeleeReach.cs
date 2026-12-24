using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // rlweapons3.a _RLFireFist, _RLFireChainSaw and _RLFG5200. Distances
    // are measured along the longer axis. Both tests are strict less-than.
    internal static class MeleeReach {
        static readonly string[] keys={"weapon.0.reach","weapon.3.reach","weapon.melee.height"};
        static readonly int[] operands={0xbbf,0xbd7,0xc7c};
        internal static bool Resolve(string key){return Array.IndexOf(keys,key)>=0;}
        internal static bool Installed(byte[] image){
            try{return Read(image,0)!=64||Read(image,1)!=64||Read(image,2)!=42;}
            catch(System.IO.InvalidDataException){return false;}
        }
        internal static bool IsMelee(WeaponDefinition weapon){return weapon!=null&&(weapon.Index==0||weapon.Index==3);}
        internal static bool Hits(int range,int height,int distance,int z){return distance<range&&Math.Abs((long)z)<height;}
        static void Validate(int value){Bin.Require(value>=0&&value<=127,"Enter a melee limit between 0 and 127 map units.");}
        static int Read(byte[] data,int field){
            Bin.Require(!RomLayout.SourceBuilt(data)&&field>=0&&field<=2,"Unsupported melee weapon layout.");
            int p=operands[field];
            bool known=field<2?Bin.Matches(data,p-6,new byte[]{0x94,0x3d,0xaf,0xd3,1,0xa9})&&data[p+1]==0xf4:
                Bin.Matches(data,p-6,new byte[]{0x0a,3,1,0x4f,0xd0,0xa1})&&Bin.Matches(data,p+1,new byte[]{0x61,0x0b,0x0a,1});
            Bin.Require(known&&Bin.Matches(data,0xc49,new byte[]{0x48,0x3f,0x69,6,0xe2}),"The native melee range check differs.");
            Validate(data[p]);return data[p];
        }
        internal static int Get(EngineSettings s,byte[] data,int field){
            int baseline=Read(data,field),v;
            if(s.Values!=null&&s.Values.TryGetValue(keys[field],out v)){Validate(v);return v;}
            return baseline;
        }
        internal static void Set(EngineSettings s,byte[] data,int field,int value){
            int original=Read(data,field);Validate(value);
            if(s.Values==null)s.Values=new Dictionary<string,int>();
            if(value==original)s.Values.Remove(keys[field]);else s.Values[keys[field]]=value;
        }
        internal static void Apply(Rom rom,byte[] target){
            var s=rom.Project.Engine;
            if(s.Values==null||!s.Values.Keys.Any(Resolve))return;
            int[] values=Enumerable.Range(0,3).Select(i=>Get(s,rom.Bytes,i)).ToArray();
            for(int i=0;i<3;i++)Read(target,i);
            for(int i=0;i<3;i++)if(target[operands[i]]!=values[i]){
                target[operands[i]]=(byte)values[i];rom.Budget.EnginePatched++;
            }
        }
    }

    public class MeleeWeaponProperties:WeaponDamageProperties {
        public MeleeWeaponProperties(EngineSettings s,byte[] b,WeaponDefinition w,AddedSoundProject added=null):base(s,b,w,added){}
        [Category("Melee"),DisplayName("Reach limit"),Description("Target distance on the longer map axis must be below this limit. Default 64. Use 0 to prevent hits. Fist and chainsaw have separate limits.")]
        public int Reach{get{return MeleeReach.Get(damageSettings,damageBytes,damageWeapon==0?0:1);}set{MeleeReach.Set(damageSettings,damageBytes,damageWeapon==0?0:1,value);}}
        [Category("Melee"),DisplayName("Height limit (both weapons)"),Description("The absolute elevation difference must be below this limit. The fist and chainsaw share this check. Default 42. Limits accept 0 to 127.")]
        public int VerticalLimit{get{return MeleeReach.Get(damageSettings,damageBytes,2);}set{MeleeReach.Set(damageSettings,damageBytes,2,value);}}
    }

    // Drag the target across the shaded hit region or use arrow keys to
    // test a boundary to single-unit precision without changing the map.
    internal sealed class MeleeRangePreview : Control {
        int reach,heightLimit;
        internal int Distance=32,Elevation;
        internal Action Changed;
        internal MeleeRangePreview(){
            Name="MeleeRangePreview";AccessibleName="Melee target distance and elevation";
            Dock=DockStyle.Bottom;Height=92;TabStop=true;Cursor=Cursors.Cross;Visible=false;
            SetStyle(ControlStyles.Selectable|ControlStyles.ResizeRedraw|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
        }
        internal void Bind(CombatSimulation sim){
            Visible=sim!=null&&sim.Melee&&!sim.IdleOnly;
            if(sim!=null){reach=sim.Reach;heightLimit=sim.HeightLimit;}
            Invalidate();
        }
        int W{get{return Math.Max(1,Width-24);}}
        int H{get{return Math.Max(2,Height-48);}}
        int X(int d){return 12+(int)Math.Round(d*W/144.0);}
        int Y(int z){return 25+(int)Math.Round((128-z)*H/256.0);}
        internal void SetTarget(int d,int z,bool commit){
            Distance=Math.Max(0,Math.Min(144,d));Elevation=Math.Max(-128,Math.Min(128,z));
            AccessibleDescription="Distance "+Distance+", elevation "+Elevation;
            Invalidate();if(commit&&Changed!=null)Changed();
        }
        void Drag(MouseEventArgs e,bool commit){
            SetTarget((int)Math.Round((e.X-12)*144.0/W),128-(int)Math.Round((e.Y-25)*256.0/H),commit);
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Drag(e,false);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Drag(e,false);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left){Capture=false;Drag(e,true);}}
        protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){
            int delta=e.Control?8:1;
            switch(e.KeyCode){
                case Keys.Right:SetTarget(Distance+delta,Elevation,true);break;
                case Keys.Left:SetTarget(Distance-delta,Elevation,true);break;
                case Keys.Up:SetTarget(Distance,Elevation+delta,true);break;
                case Keys.Down:SetTarget(Distance,Elevation-delta,true);break;
                case Keys.Home:SetTarget(32,0,true);break;
                default:base.OnKeyDown(e);return;
            }
            e.SuppressKeyPress=true;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Theme.Background);
            bool hit=MeleeReach.Hits(reach,heightLimit,Distance,Elevation);
            var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(g,(hit?"Hit":"Miss")+"   Distance "+Distance+" / "+reach+"    Height "+Elevation+" / "+heightLimit,
                Font,new Rectangle(10,0,W+4,22),Theme.Text,flags);
            using(var fill=new SolidBrush(Theme.Blend(Theme.Background,Theme.Accent,.42f)))
                g.FillRectangle(fill,X(0),Y(heightLimit),X(reach)-X(0),Y(-heightLimit)-Y(heightLimit));
            using(var pen=new Pen(Theme.Border))g.DrawRectangle(pen,X(0),Y(128),W,H);
            using(var pen=new Pen(Theme.Muted))g.DrawLine(pen,X(0),Y(0),X(144),Y(0));
            int x=X(Distance),y=Y(Elevation);
            g.FillEllipse(Brushes.Black,x-6,y-6,13,13);
            g.FillEllipse(hit?Brushes.SpringGreen:Brushes.Orange,x-4,y-4,9,9);
            TextRenderer.DrawText(g,"Drag target or use arrow keys",Font,new Rectangle(10,Height-21,W,20),Theme.Text,flags);
            if(Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-1,-1),Theme.Text,Theme.Background);
        }
    }
}
