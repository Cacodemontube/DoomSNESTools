using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CodeImp.DoomBuilder.Geometry;
namespace DoomSNESed {
    public sealed class ActorPlacementMemory {
        Thing previous;
        public void Clear(){previous=null;}
        public void Remember(Rom rom,Thing actor){if(actor!=null&&actor.Type!=0&&rom.PlaceableObject(actor.Type))previous=new Thing{Type=actor.Type,Flags=actor.Flags,Angle=actor.Angle};}
        public Thing Create(Rom rom,Map map,Point position){
            if(!map.Things.Any(t=>t.Type==0))return new Thing{Type=0,Flags=0xef,X=position.X,Y=position.Y};
            var source=previous!=null&&rom.PlaceableObject(previous.Type)?previous:new Thing{Type=15,Flags=0x87};
            Bin.Require(rom.PlaceableObject(source.Type),"Choose an available actor type before placing another object.");
            var result=new Thing{Type=source.Type,Flags=source.Flags,Angle=source.Angle,X=position.X,Y=position.Y};Remember(rom,result);return result;
        }
    }
    public enum EditorControlProfile { UltimateDoomBuilder, UltimateDoomBuilderWasd, Original }
    public static class EditorControlPreferences {
        public static string SettingsPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoomSNESTools","editor-controls.txt");
        public static EditorControlProfile Load(){int value;try{if(File.Exists(SettingsPath)&&int.TryParse(File.ReadAllText(SettingsPath),out value)&&value>=0&&value<=2)return (EditorControlProfile)value;}catch(IOException){}catch(UnauthorizedAccessException){}return EditorControlProfile.UltimateDoomBuilder;}
        public static void Save(EditorControlProfile value){Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));File.WriteAllText(SettingsPath,((int)value).ToString());}
    }
    public sealed partial class EditorForm {
        readonly ActorPlacementMemory actorPlacement=new ActorPlacementMemory();
        void RememberActorSelection(){if(rom!=null&&map!=null&&mode=="Objects"&&items.SelectedIndex>=0&&items.SelectedIndex<map.Things.Count)actorPlacement.Remember(rom,map.Things[items.SelectedIndex]);}
        int copiedTexture=-1,copiedX,copiedY;bool copiedFlat,haveOffsets;
        public EditorControlProfile ControlProfile{get{return scene.Profile;}}
        public void SetControlProfile(EditorControlProfile value,bool save){if(!Enum.IsDefined(typeof(EditorControlProfile),value))throw new ArgumentOutOfRangeException("value");scene.ReleaseMouseLook();scene.Profile=value;canvas.BuilderControls=value!=EditorControlProfile.Original;if(save)EditorControlPreferences.Save(value);RefreshControlHints();scene.Invalidate();}
        void RefreshControlHints(){bool builder=ControlProfile!=EditorControlProfile.Original;var keys=new[]{"Objects","Vertices","Walls","Sectors","Surfaces"};var names=new[]{"Things","Vertices","Linedefs","Sectors","Surfaces"};var letters=new[]{"T","V","L","S",""};for(int i=0;i<keys.Length;i++){ToolStripButton button;if(modeButtons.TryGetValue(keys[i],out button))button.Text=(i+1)+(builder&&i<4?" / "+letters[i]:"")+"  "+names[i];}if(drawButton!=null)drawButton.Text=builder?"Draw  [Ctrl+D]":"Draw  [D]";if(viewButton!=null)viewButton.Text=(scene.Visible?"2D":"3D")+" view  ["+(builder?"Q / F3":"F3")+"]";}
        ToolStripMenuItem ControlsMenu(){var menu=new ToolStripMenuItem("Editor controls");var names=new[]{"Ultimate Doom Builder (ESDF)","Ultimate Doom Builder (WASD)","Original DoomSNESed"};SetControlProfile(EditorControlPreferences.Load(),false);
            for(int i=0;i<names.Length;i++){var value=(EditorControlProfile)i;var item=new ToolStripMenuItem(names[i]){Checked=ControlProfile==value};item.Click+=delegate{Guard(delegate{SetControlProfile(value,true);foreach(ToolStripMenuItem choice in menu.DropDownItems)choice.Checked=choice==item;});};menu.DropDownItems.Add(item);}return menu;}
        bool EditingText(){Control focused=this;while(focused.ContainsFocus){Control next=focused.Controls.Cast<Control>().FirstOrDefault(c=>c.Focused||c.ContainsFocus);if(next==null)break;focused=next;}return focused is TextBoxBase||focused is NumericUpDown||focused is ComboBox&&((ComboBox)focused).DropDownStyle!=ComboBoxStyle.DropDownList;}
        void ClearSelection(){refreshing=true;items.ClearSelected();refreshing=false;canvas.Selection.Clear();canvas.Selected=-1;properties.SelectedObject=null;canvas.Invalidate();}
        void ChangeGrid(bool bigger){canvas.Grid=Math.Max(4,Math.Min(128,bigger?canvas.Grid*2:canvas.Grid/2));foreach(var item in modes.Items.OfType<ToolStripDropDownButton>().Where(x=>x.Text.StartsWith("Grid:")))item.Text="Grid: "+canvas.Grid;canvas.Invalidate();}
        void InsertAtCursor(){NeedRom();if(mode=="Objects"){AddObject(canvas.CursorPoint);return;}if(mode!="Vertices"&&mode!="Walls")return;
            Point p=canvas.CursorPoint;int line=Enumerable.Range(0,map.Walls.Count).OrderBy(i=>Line2D.GetDistanceToLineSq(map.Vertices[map.Walls[i].Start].Vec,map.Vertices[map.Walls[i].End].Vec,p.Vec,true)).DefaultIfEmpty(-1).First();if(line<0){if(mode=="Vertices")Edit(delegate{EnableCurrent();GeometryTools.Vertex(map,p);});return;}
            if(Line2D.GetDistanceToLineSq(map.Vertices[map.Walls[line].Start].Vec,map.Vertices[map.Walls[line].End].Vec,p.Vec,true)>canvas.PickRadius*canvas.PickRadius){if(mode=="Vertices")Edit(delegate{EnableCurrent();GeometryTools.Vertex(map,p);});return;}
            Wall wall=map.Walls[line];Point a=map.Vertices[wall.Start],b=map.Vertices[wall.End];int dx=b.X-a.X,dy=b.Y-a.Y,g=Gcd(Math.Abs(dx),Math.Abs(dy));if(g<2){Status("This linedef has no internal integer vertex position.");return;}
            double t=((p.X-a.X)*(double)dx+(p.Y-a.Y)*(double)dy)/((double)dx*dx+(double)dy*dy);int step=Math.Max(1,Math.Min(g-1,(int)Math.Round(t*g)));Point split=new Point(a.X+dx/g*step,a.Y+dy/g*step);
            Edit(delegate{EnableCurrent();int count=map.Walls.Count;int offset=wall.OffsetX;GeometryTools.SplitWall(map,line,split);if(map.Walls.Count>count)map.Walls[map.Walls.Count-1].OffsetX=(offset+(int)Math.Round((split.Vec-a.Vec).GetLength()))&255;});
        }
        static int Gcd(int a,int b){while(b!=0){int next=a%b;a=b;b=next;}return a;}
        void ContextProperties(){if(mode=="Walls"||mode=="Sectors"){EditSelectionDialog();return;}if(properties.SelectedObject==null)return;string before=Snapshot();int slot=map.Slot;
            using(var dialog=new Form{Text=mode=="Objects"?"Thing properties":"Element properties",Width=540,Height=580,StartPosition=FormStartPosition.CenterParent}){
                var grid=new PropertyGrid{Dock=DockStyle.Fill,SelectedObject=properties.SelectedObject,ToolbarVisible=false};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};var ok=Theme.Button("Apply changes");ok.DialogResult=DialogResult.OK;var cancel=Theme.Button("Cancel");cancel.DialogResult=DialogResult.Cancel;buttons.Controls.Add(ok);buttons.Controls.Add(cancel);dialog.Controls.Add(grid);dialog.Controls.Add(buttons);dialog.AcceptButton=ok;dialog.CancelButton=cancel;ThemePreferences.Style(dialog);if(dialog.ShowDialog(this)==DialogResult.OK){RememberActorSelection();Commit();RefreshItems(items.SelectedIndex);}else RestoreSnapshot(before,slot);
            }
        }
        Face AimedFace(ScenePick aim){return aim==null?null:map.Faces.FirstOrDefault(f=>f.Offset==aim.Face);}
        void VisualAction(ScenePick aim,string action,int x,int y){Guard(delegate{
            if(aim==null||aim.Sector<0||aim.Sector>=map.Sectors.Count)return;bool flat=aim.Surface=="Floor"||aim.Surface=="Ceiling",ceiling=aim.Surface=="Ceiling",lower=aim.Surface=="Lower wall";Face face=AimedFace(aim);Sector sector=map.Sectors[aim.Sector];
            if(action=="properties"||action=="browse"){Pick3D(aim);if(action=="properties")ContextProperties();else ChooseAsset();return;}
            if(action=="copy"){if(!flat&&face==null)return;copiedFlat=flat;copiedTexture=flat?(ceiling?sector.CeilingTexture:sector.FloorTexture):(lower?face.Lower:face.Upper);Status("Copied "+(flat?"floor/ceiling colour":"wall texture")+" "+copiedTexture+".");return;}
            if(action=="copy offsets"){if(flat||aim.Wall<0)return;copiedX=map.Walls[aim.Wall].OffsetX;copiedY=map.Walls[aim.Wall].OffsetY;haveOffsets=true;Status("Copied linedef texture offsets.");return;}
            if(action=="paste"&&(copiedTexture<0||copiedFlat!=flat)){Status("Copy a matching wall texture or floor/ceiling colour first.");return;}
            if(action=="paste offsets"&&(!haveOffsets||flat))return;
            if((action=="offset"||action=="paste offsets")&&(flat||aim.Wall<0))return;
            Edit(delegate{
                if(action=="brightness"){sector.Darkness=Math.Max(0,Math.Min(247,sector.Darkness-x));return;}
                if(action=="paste"){if(flat){if(ceiling)sector.CeilingTexture=copiedTexture;else sector.FloorTexture=copiedTexture;}else if(face!=null){bool back=aim.Wall>=0&&map.Walls[aim.Wall].BackFace==aim.Face;EnableCurrent();Face target=back?GeometryTools.Back(map,map.Walls[aim.Wall]):GeometryTools.Front(map,map.Walls[aim.Wall]);if(lower)target.Lower=copiedTexture;else target.Upper=copiedTexture;}return;}
                if(action=="offset"||action=="paste offsets"){EnableCurrent();Wall wall=map.Walls[aim.Wall];wall.OffsetX=action=="offset"?(wall.OffsetX+x+256)&255:copiedX;wall.OffsetY=action=="offset"?(wall.OffsetY+y+256)&255:copiedY;}
            });
        });}
    }
}
