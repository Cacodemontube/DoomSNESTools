using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed class SceneCamera {public double X,Y,Z=42,Angle,Pitch;}
    public sealed class ScenePick {public int Wall=-1,Face=-1,Sector=-1;public string Surface="";}
    public sealed class SceneTextures {
        public readonly List<GraphicReplacement> Graphics;public readonly Rom Rom;public readonly int[] Palette=new int[256];
        public sealed class Texture {public int Width,Height;public int[] Pixels;}
        readonly Dictionary<int,Texture> textures=new Dictionary<int,Texture>();
        readonly byte[] floorMaps;readonly int[] floorScales;
        public SceneTextures(Rom rom):this(rom,null){}
        public SceneTextures(Rom rom,IEnumerable<GraphicReplacement> staged){Rom=rom;Graphics=staged==null?rom.Project.Graphics:rom.Project.Graphics.Concat(staged).Where(g=>g!=null).GroupBy(g=>g.Screen+":"+g.Sprite+":"+g.Id).Select(g=>g.Last()).ToList();for(int i=0;i<256;i++)Palette[i]=AssetPreview.Palette(rom,i).ToArgb();
            if(!RomLayout.SourceBuilt(rom.Bytes)){floorMaps=rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.Keys.Any(NativeLightingLookup.Resolve)?NativeLightingLookup.Table(rom.Project.Engine,rom.Bytes):Bin.Slice(rom.Bytes,0x1cde00,32*256);floorScales=new int[7169];for(int i=0;i<floorScales.Length;i++){int p=0x198655+i*3;floorScales[i]=rom.Bytes[p]|rom.Bytes[p+1]<<8|rom.Bytes[p+2]<<16;}}
        }
        public int FloorColor(int value,int darkness,double distance,int x,int y){
            if(floorMaps==null){int color=Palette[value];double light=Math.Max(.08,Math.Min(1,(1-darkness/280.0)/(1+distance/4000)));return unchecked((int)0xff000000)|((int)(((color>>16)&255)*light)<<16)|((int)(((color>>8)&255)*light)<<8)|(int)((color&255)*light);}
            // rltracef3.a / rldrawf.a and the native runtime's doom_shading.h:
            // actual ROM colour maps, inverse-distance scale, alternate next-row
            // pixels. RGB multiplication cannot reproduce these hue changes.
            int bright=Math.Max(0,Math.Min(247,darkness)),dark=Math.Min(247,bright*2+8),scale=floorScales[Math.Max(0,Math.Min(7168,(int)distance))];int level=scale>=65536?bright:Math.Max(bright,Math.Min(dark,dark-((scale&32767)*(dark-bright)>>15)));int row=(level>>3)+(((x^y)&1)==0?1:0);return Palette[floorMaps[row*256+value]];
        }
        public Texture Get(int id){Texture texture;if(textures.TryGetValue(id,out texture))return texture;
            var change=Graphics==null?null:Graphics.LastOrDefault(g=>g!=null&&!g.Sprite&&g.Screen==0&&g.Id==id);
            using(var preview=new AssetPreview()){if(change==null)preview.ShowWall(Rom,id);using(Bitmap image=change==null?preview.CopyImage():GraphicsAssets.Preview(Rom,GraphicsAssets.Describe(Rom.Bytes,false,id),change.Pixels)){if(image==null){texture=new Texture {Width=1,Height=1,Pixels=new[]{Color.Magenta.ToArgb()}};}else{var data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);int[] pixels=new int[image.Width*image.Height];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);image.UnlockBits(data);texture=new Texture {Width=image.Width,Height=image.Height,Pixels=pixels};}}}
            textures[id]=texture;return texture;
        }
    }
    public static class SceneRenderer {
        internal static double ViewFocalLength(int width) { return width * .72; }
        internal static int SkyPixelIndex(int angle,int x,int y){int origin=(-angle*4&65535)>>8,column=((origin+(x&~1))&255)>>1,address=(column*128+127-y)&16383;return (127-(address&127))*128+(address>>7);}
        sealed class Hit {public double Distance,U;public int Line;}
        static int Shade(int color,double light){light=Math.Max(.08,Math.Min(1,light));return unchecked((int)0xff000000)|((int)(((color>>16)&255)*light)<<16)|((int)(((color>>8)&255)*light)<<8)|(int)((color&255)*light);}
        static int Mod(int n,int size){return(n%size+size)%size;}
        static double Ceiling(Map map,int sector,bool doors){Sector s=map.Sectors[sector];if(doors && s.Motion==SectorMotion.Door){var neighbors=GeometryTools.Neighbors(map,sector);return neighbors.Select(n=>map.Sectors[n].Ceiling).DefaultIfEmpty(s.Ceiling).Min()-4;}return s.Ceiling;}
        public static Bitmap Render(Map map,SceneCamera camera,SceneTextures textures,int width,int height,bool doors,out ScenePick pick){return Render(map,camera,textures,width,height,doors,out pick,-1);}
        public static Bitmap Render(Map map,SceneCamera camera,SceneTextures textures,int width,int height,bool doors,out ScenePick pick,int skyId) {
            int[] pixels=new int[width*height];pick=new ScenePick();ScenePick selected=pick;
            var faceLookup=map.Faces.ToDictionary(f=>f.Offset);Face[] frontFaces=new Face[map.Walls.Count],backFaces=new Face[map.Walls.Count];
            for(int i=0;i<map.Walls.Count;i++){faceLookup.TryGetValue(map.Walls[i].Face,out frontFaces[i]);faceLookup.TryGetValue(map.Walls[i].BackFace,out backFaces[i]);}
            int origin=GeometryTools.SectorAt(map,new Point((int)camera.X,(int)camera.Y));
            double focal=skyId>=0?width*(128.0/216):ViewFocalLength(width),horizon=height*.5+camera.Pitch,fx=Math.Cos(camera.Angle),fy=Math.Sin(camera.Angle);var sky=skyId<0?null:textures.Get(skyId);
            // DoomFX rldrawf.a: four sky wraps per turn, 108 source columns
            // across the 216-display-pixel retail view; sky is not light shaded.
            int skyAngle=(int)Math.Round(camera.Angle*65536/(Math.PI*2))&65535;
            Func<int,int,int> skyPixel=(x,y)=>sky.Pixels[SkyPixelIndex(skyAngle,(int)(x*216.0/width),(int)((y-camera.Pitch)*144/height))];
            for(int x=0;x<width;x++) {
                for(int y=0;y<height;y++)pixels[y*width+x]=sky==null?Shade(Color.FromArgb(35,58,51).ToArgb(),.45+.35*y/height):skyPixel(x,y);
                double k=(x-width*.5)/focal,dx=fx+fy*k,dy=fy-fx*k;var hits=new List<Hit>();
                for(int i=0;i<map.Walls.Count;i++) {Wall w=map.Walls[i];Point a=map.Vertices[w.Start],b=map.Vertices[w.End];double sx=b.X-a.X,sy=b.Y-a.Y,den=dx*sy-dy*sx;if(Math.Abs(den)<1e-8)continue;double ax=a.X-camera.X,ay=a.Y-camera.Y,t=(ax*sy-ay*sx)/den,u=(ax*dy-ay*dx)/den;
                    if(t>.05 && u>=-.00001&&u<=1.00001)hits.Add(new Hit {Distance=t,U=u,Line=i});
                }
                hits.Sort((a,b)=>a.Distance.CompareTo(b.Distance));int sector=origin,top=0,bottom=height-1;
                if(sector<0 && hits.Count>0){Face initial=GeometryTools.Front(map,map.Walls[hits[0].Line]);sector=initial==null?0:initial.Near;}
                foreach(Hit hit in hits) {
                    if(sector<0||sector>=map.Sectors.Count||top>bottom)break;Wall wall=map.Walls[hit.Line];Face front=frontFaces[hit.Line],face=front;
                    if(front==null)continue;if(front.Near!=sector){if(front.Far!=sector)continue;face=backFaces[hit.Line];if(face==null)continue;}
                    Sector near=map.Sectors[sector];double ceil=Ceiling(map,sector,doors),depth=hit.Distance;int ceilY=(int)Math.Round(horizon-(ceil-camera.Z)*focal/depth),floorY=(int)Math.Round(horizon-(near.Floor-camera.Z)*focal/depth);
                    double light=(1-near.Darkness/280.0)/(1+depth/4000.0);
                    Action<int,int,int,string> solid=(y1,y2,colour,surfaceName)=>{y1=Math.Max(top,Math.Max(0,y1));y2=Math.Min(bottom,Math.Min(height-1,y2));for(int y=y1;y<=y2;y++)pixels[y*width+x]=colour;
                        if(x==width/2 && y1<=height/2 && y2>=height/2){selected.Wall=hit.Line;selected.Face=face.Offset;selected.Sector=sector;selected.Surface=surfaceName;}
                    };
                    solid(top,ceilY-1,near.CeilingTexture==255?Color.FromArgb(40,64,65).ToArgb():Shade(textures.Palette[near.CeilingTexture],light),"Ceiling");
                    if(near.CeilingTexture==255&&sky!=null)for(int y=Math.Max(top,0);y<=Math.Min(ceilY-1,Math.Min(bottom,height-1));y++)pixels[y*width+x]=skyPixel(x,y);
                    solid(floorY+1,bottom,Shade(textures.Palette[near.FloorTexture],light),"Floor");
                    for(int y=Math.Max(top,0);y<=Math.Min(bottom,height-1);y++){bool ceiling=y<ceilY&&near.CeilingTexture!=255,floor=y>floorY;if(!ceiling&&!floor)continue;double plane=ceiling?ceil:near.Floor;double distance=Math.Abs((plane-camera.Z)*focal/Math.Max(.0001,Math.Abs(horizon-y)));pixels[y*width+x]=textures.FloorColor(ceiling?near.CeilingTexture:near.FloorTexture,near.Darkness,distance,(int)(x*216.0/width),(int)(y*144.0/height));}
                    Action<int,int,int,string> surface=(y1,y2,id,name)=>{
                        if(y1>y2)return;var texture=textures.Get(id);double length=(map.Vertices[wall.End].Vec-map.Vertices[wall.Start].Vec).GetLength();int tx=Mod((int)(hit.U*length)+wall.OffsetX,texture.Width);
                        if(face!=front)tx=texture.Width-1-tx;y1=Math.Max(top,Math.Max(0,y1));y2=Math.Min(bottom,Math.Min(height-1,y2));
                        for(int y=y1;y<=y2;y++){double z=camera.Z+(horizon-y)*depth/focal;int ty=Mod((int)(ceil-z)+wall.OffsetY,texture.Height);pixels[y*width+x]=Shade(texture.Pixels[ty*texture.Width+tx],light);}
                        if(x==width/2 && y1<=height/2 && y2>=height/2){selected.Wall=hit.Line;selected.Face=face.Offset;selected.Sector=sector;selected.Surface=name;}
                    };
                    if(face.Solid) {surface(ceilY,floorY,face.Upper,"Wall");break;}
                    int far=face.Far;if(far<0||far>=map.Sectors.Count)break;double farCeil=Ceiling(map,far,doors);int farTop=(int)Math.Round(horizon-(farCeil-camera.Z)*focal/depth),farBottom=(int)Math.Round(horizon-(map.Sectors[far].Floor-camera.Z)*focal/depth);
                    if(farCeil<ceil&&!(near.CeilingTexture==255&&map.Sectors[far].CeilingTexture==255))surface(ceilY,farTop-1,face.Upper,"Upper wall");if(map.Sectors[far].Floor>near.Floor)surface(farBottom+1,floorY,face.Lower,"Lower wall");
                    top=Math.Max(top,Math.Max(ceilY,farTop));bottom=Math.Min(bottom,Math.Min(floorY,farBottom));sector=far;
                }
            }
            var bitmap=new Bitmap(width,height,PixelFormat.Format32bppArgb);var data=bitmap.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(pixels,0,data.Scan0,pixels.Length);bitmap.UnlockBits(data);return bitmap;
        }
    }
    public sealed class Scene3D:Control {
        public Map Map;public Rom Rom;public SceneCamera Camera=new SceneCamera();public bool OpenDoors,ShowSceneBudgets;long lastBudget;SceneBudgetFrame budgetFrame;NativeSceneLimits budgetLimits;int peakSprites,peakWalls;
        public EditorControlProfile Profile=EditorControlProfile.UltimateDoomBuilder;
        public bool AllowMouseCapture=true;
        public Action<ScenePick> OnPick;public Action<ScenePick,string,int,int> OnAction;public Action<int,bool,int> OnHeight;public Action OnExit;
        SceneTextures textures;ScenePick pick=new ScenePick();readonly HashSet<Keys> keys=new HashSet<Keys>();readonly Timer timer=new Timer{Interval=33};bool looking,mouseLocked,freeLook=true;System.Drawing.Point mouse;long lastTick=System.Diagnostics.Stopwatch.GetTimestamp();
        Form inputOwner;
        bool Builder{get{return Profile!=EditorControlProfile.Original;}}
        void BindInputOwner(){var owner=FindForm();if(inputOwner==owner)return;if(inputOwner!=null)inputOwner.Deactivate-=OwnerDeactivated;inputOwner=owner;if(inputOwner!=null)inputOwner.Deactivate+=OwnerDeactivated;}
        void OwnerDeactivated(object sender,EventArgs e){ReleaseMouseLook();}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);BindInputOwner();}
        protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);BindInputOwner();}
        public Scene3D(){Dock=DockStyle.Fill;DoubleBuffered=true;BackColor=Color.FromArgb(10,23,19);TabStop=true;
            timer.Tick+=delegate{long now=System.Diagnostics.Stopwatch.GetTimestamp();double seconds=Math.Min(.1,(now-lastTick)/(double)System.Diagnostics.Stopwatch.Frequency);lastTick=now;if(Visible&&Focused&&keys.Count>0)MoveCamera(seconds);};timer.Start();
        }
        int ViewWidth { get { return Math.Max(160,Math.Min(480,ClientSize.Width/2)); } }
        void MoveCamera(double seconds){
            double speed=(keys.Contains(Keys.ShiftKey)?720:240)*seconds;
            bool esdf=Profile==EditorControlProfile.UltimateDoomBuilder;
            Keys forward=esdf?Keys.E:Keys.W,backward=esdf?Keys.D:Keys.S,left=esdf?Keys.S:Keys.A,right=esdf?Keys.F:Keys.D;
            // Pitch is a horizon offset in render pixels. Fly along the ray through
            // the crosshair at constant speed. Strafe and vertical keys keep their
            // own axes, including when both opposing movement keys are held.
            double slope=Camera.Pitch/SceneRenderer.ViewFocalLength(ViewWidth);
            double ahead=((keys.Contains(forward)?1:0)-(keys.Contains(backward)?1:0))*speed/Math.Sqrt(1+slope*slope);
            double side=((keys.Contains(left)?1:0)-(keys.Contains(right)?1:0))*speed;
            double cos=Math.Cos(Camera.Angle),sin=Math.Sin(Camera.Angle);
            Camera.X+=cos*ahead-sin*side;
            Camera.Y+=sin*ahead+cos*side;
            Camera.Z+=slope*ahead;
            if(Builder){if(keys.Contains(Keys.PageUp))Camera.Z+=120*seconds;if(keys.Contains(Keys.PageDown))Camera.Z-=120*seconds;}
            else{if(keys.Contains(Keys.Left))Camera.Angle+=1.8*seconds;if(keys.Contains(Keys.Right))Camera.Angle-=1.8*seconds;if(keys.Contains(Keys.E))Camera.Z+=120*seconds;if(keys.Contains(Keys.Q))Camera.Z-=120*seconds;}
            Invalidate();
        }
        public void ResetCamera(){if(Map==null)return;Thing player=Map.Things.FirstOrDefault(t=>t.Type==0);Point p=player==null?GeometryTools.Center(Map,0):new Point(player.X,player.Y);int sector=GeometryTools.SectorAt(Map,p);Camera=new SceneCamera{X=p.X,Y=p.Y,Z=(sector>=0?Map.Sectors[sector].Floor:0)+42,Angle=player==null?0:player.Angle*Math.PI*2/65536};Invalidate();}
        public void ReleaseMouseLook(){looking=false;keys.Clear();bool hidden=mouseLocked;mouseLocked=false;Capture=false;if(hidden)Cursor.Show();}
        void StartMouseLook(){if(!Builder||!AllowMouseCapture||!freeLook||mouseLocked||!Focused||!Visible||ClientSize.Width<2||ClientSize.Height<2)return;Form form=FindForm();if(form==null||Form.ActiveForm!=form||form.WindowState==FormWindowState.Minimized)return;var bounds=RectangleToScreen(ClientRectangle);if(!Screen.AllScreens.Any(s=>s.Bounds.IntersectsWith(bounds)))return;
            mouseLocked=true;Capture=true;Cursor.Hide();Cursor.Position=PointToScreen(new System.Drawing.Point(Width/2,Height/2));
        }
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Map==null||Rom==null)return;if(textures==null||textures.Rom!=Rom||textures.Graphics!=Rom.Project.Graphics)textures=new SceneTextures(Rom);
            int width=ViewWidth,height=Math.Max(100,(int)(width*(double)Math.Max(1,ClientSize.Height)/Math.Max(1,ClientSize.Width)));
            using(Bitmap image=SceneRenderer.Render(Map,Camera,textures,width,height,OpenDoors,out pick)){e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;e.Graphics.DrawImage(image,ClientRectangle);}
            if(ShowSceneBudgets){try{long now=System.Diagnostics.Stopwatch.GetTimestamp();if(budgetFrame==null||(now-lastBudget)/(double)System.Diagnostics.Stopwatch.Frequency>.4){budgetFrame=NativeSceneBudget.Measure(Map,Camera,48);budgetLimits=NativeSceneLimits.Read(Rom.Bytes);peakSprites=Math.Max(peakSprites,budgetFrame.Objects.Count);peakWalls=Math.Max(peakWalls,budgetFrame.Walls.Count);lastBudget=now;}using(var back=new SolidBrush(Color.FromArgb(225,Theme.Background)))e.Graphics.FillRectangle(back,8,52,Math.Min(Width-16,780),100);using(var text=new SolidBrush(budgetFrame.Objects.Count>=budgetLimits.Sprites?Color.OrangeRed:Theme.Text))e.Graphics.DrawString("EDITOR ESTIMATE / observed peak sprites "+peakSprites+";linedefs "+peakWalls+"\n"+budgetFrame.Describe(budgetLimits).Replace("\r\n","\n"),Font,text,new RectangleF(12,56,Math.Min(Width-24,770),96));}catch(Exception ex){e.Graphics.DrawString("Scene budgets unavailable: "+ex.Message,Font,Brushes.OrangeRed,new RectangleF(12,56,Width-24,100));}}
            using(var pen=new Pen(Color.FromArgb(145,250,186),1)){e.Graphics.DrawLine(pen,Width/2-7,Height/2,Width/2+7,Height/2);e.Graphics.DrawLine(pen,Width/2,Height/2-7,Width/2,Height/2+7);}
            using(var brush=new SolidBrush(Color.FromArgb(210,8,24,18)))e.Graphics.FillRectangle(brush,0,0,Width,44);
            e.Graphics.DrawString("3D VIEW   /   "+Map.Name+"   /   "+(pick.Sector<0?"Fly to a sector":pick.Surface+" - sector "+pick.Sector),Font,Brushes.PaleGreen,14,13);
            using(var brush=new SolidBrush(Color.FromArgb(210,8,24,18)))e.Graphics.FillRectangle(brush,0,Height-66,Width,66);
            string hint=Builder?(Profile==EditorControlProfile.UltimateDoomBuilder?"ESDF":"WASD")+" fly where you look  |  Tab cursor  |  PgUp/PgDn height  |  Shift faster  |  Q / F3: 2D\nLMB select  |  RMB properties  |  Ctrl+RMB textures  |  Ctrl+C / MMB paste texture\nArrows: texture offsets (Shift: 8)  |  Wheel: height  |  Ctrl+wheel: brightness":"WASD fly where you look  |  Right drag to look  |  Q/E height  |  Shift faster  |  F3: 2D\nLeft click selects  |  Ctrl+wheel: floor height  |  Shift+wheel: ceiling";
            e.Graphics.DrawString(hint,Font,Brushes.PaleGreen,12,Height-62);
        }
        protected override bool IsInputKey(Keys keyData){return true;}
        void Action(string action,int x=0,int y=0){if(OnAction!=null)OnAction(pick,action,x,y);}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);e.Handled=true;e.SuppressKeyPress=true;
            if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F3||Builder&&e.KeyCode==Keys.Q){ReleaseMouseLook();if(OnExit!=null)OnExit();return;}
            if(Builder){if(e.KeyCode==Keys.Tab){freeLook=!freeLook;ReleaseMouseLook();StartMouseLook();return;}
                if(e.Control&&e.KeyCode==Keys.C){Action("copy");return;}if(e.Control&&e.KeyCode==Keys.V){Action("paste");return;}if(e.Shift&&e.KeyCode==Keys.C){Action("copy offsets");return;}if(e.Shift&&e.KeyCode==Keys.V){Action("paste offsets");return;}
                if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right||e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){int step=e.Shift?8:1;Action("offset",e.KeyCode==Keys.Left?-step:e.KeyCode==Keys.Right?step:0,e.KeyCode==Keys.Up?-step:e.KeyCode==Keys.Down?step:0);return;}
            }keys.Add(e.KeyCode);
        }
        protected override void OnKeyUp(KeyEventArgs e){base.OnKeyUp(e);keys.Remove(e.KeyCode);}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);lastTick=System.Diagnostics.Stopwatch.GetTimestamp();StartMouseLook();}
        protected override void OnLostFocus(EventArgs e){ReleaseMouseLook();base.OnLostFocus(e);}
        protected override void OnVisibleChanged(EventArgs e){if(!Visible)ReleaseMouseLook();base.OnVisibleChanged(e);}
        protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)ReleaseMouseLook();base.OnMouseCaptureChanged(e);}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(Builder){if(e.Button==MouseButtons.Left){if(OnPick!=null)OnPick(pick);StartMouseLook();}else if(e.Button==MouseButtons.Right){ReleaseMouseLook();Action((ModifierKeys&Keys.Control)!=0?"browse":"properties");StartMouseLook();}else if(e.Button==MouseButtons.Middle)Action("paste");return;}
            if(e.Button==MouseButtons.Right){looking=true;mouse=e.Location;Capture=true;}else if(e.Button==MouseButtons.Left&&OnPick!=null)OnPick(pick);
        }
        void Look(int dx,int dy){
            Camera.Angle-=dx*.007;
            // Moving the mouse up lowers the horizon, exposing the ceiling.
            Camera.Pitch=Math.Max(-120,Math.Min(120,Camera.Pitch-dy*.5));
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(mouseLocked){
                int dx=e.X-Width/2,dy=e.Y-Height/2;
                if(dx==0&&dy==0)return;
                Look(dx,dy);
                Cursor.Position=PointToScreen(new System.Drawing.Point(Width/2,Height/2));
            }else if(looking){
                Look(e.X-mouse.X,e.Y-mouse.Y);
                mouse=e.Location;
            }
        }
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(!Builder){looking=false;Capture=false;}}
        protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);HandleWheel(e.Delta,ModifierKeys);}
        void HandleWheel(int delta,Keys mods){if(pick.Sector<0)return;int step=delta>0?8:-8;
            if(!Builder){if(OnHeight!=null&&(mods&(Keys.Control|Keys.Shift))!=0)OnHeight(pick.Sector,(mods&Keys.Shift)!=0,step);return;}
            if(mods==Keys.Control){Action("brightness",step);return;}bool floor=mods==(Keys.Control|Keys.Alt);bool ceiling=mods==Keys.Shift||pick.Surface=="Ceiling";if(OnHeight!=null)OnHeight(pick.Sector,!floor&&ceiling,mods==Keys.Alt?step/8:step);
        }
        protected override void Dispose(bool disposing){if(disposing){if(inputOwner!=null){inputOwner.Deactivate-=OwnerDeactivated;inputOwner=null;}ReleaseMouseLook();timer.Dispose();}base.Dispose(disposing);}
    }
}
