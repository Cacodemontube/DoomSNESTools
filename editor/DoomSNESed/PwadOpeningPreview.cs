using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // Reuse the survey's actual converted BSP. The checkboxes affect only
    // visibility during this inspection. Floor heights, specials and the
    // saved map are never edited.
    internal sealed class PwadOpeningPreview:Form {
        sealed class Group {
            internal bool Door;
            internal string Kind;
            internal int Tag;
            internal int[] Sectors;
            internal HashSet<int> Edges;
            public override string ToString(){
                string type=Door?"Door":Kind;
                string sectors=string.Join(", ",Sectors.Select(s=>s.ToString()));
                return (Tag==0?"":"Tag "+Tag+"   /   ")+type+"   /   "+
                    (Sectors.Length==1?"Sector ":"Sectors ")+sectors;
            }
        }
        readonly ViewRiskMap mapView=new ViewRiskMap();
        readonly CheckedListBox states=new CheckedListBox();
        readonly TrackBar aim=new TrackBar();
        readonly Label result=PwadViewRiskForm.Note(""),reference=PwadViewRiskForm.Note(""),
            location=PwadViewRiskForm.Note(""),hint=PwadViewRiskForm.Note(""),advice=PwadViewRiskForm.Note("");
        readonly PwadViewSurvey.Scanner scanner;
        readonly bool[] open;
        readonly Font strong;
        bool updating,released;
        internal PwadViewPoint Camera {get;private set;}

        static string ActionName(Map m,int tag){
            if(tag>0){
                foreach(var line in m.Walls.Where(w=>w.Tag==tag)){
                    int id=EngineActions.Index(line);
                    if(EngineActions.Lifts[id]!="0")return "Lift";
                    if(EngineActions.Floors[id]!="0")return "Floor";
                    if(EngineActions.Ceilings[id]!="0")return "Ceiling";
                }
            }
            return "Closed space";
        }
        static Group[] Groups(Map m){
            var doors=new HashSet<int>(NativeCompiler.DoorSectors(m));
            var faces=m.Faces.ToDictionary(f=>f.Offset);
            var groups=Enumerable.Range(0,m.Sectors.Count)
                .Where(i=>m.Sectors[i].Ceiling<=m.Sectors[i].Floor)
                .GroupBy(i=>new { Door=doors.Contains(i), Key=m.Sectors[i].Tag>0?m.Sectors[i].Tag:-1-i })
                .Select(g=>new Group{Door=g.Key.Door,Tag=Math.Max(0,g.Key.Key),Kind=ActionName(m,g.Key.Key),Sectors=g.ToArray(),
                                    Edges=new HashSet<int>()})
                .OrderByDescending(g=>g.Door).ThenBy(g=>g.Tag).ThenBy(g=>g.Sectors[0]).ToArray();
            var index=new Group[m.Sectors.Count];
            foreach(var g in groups)foreach(int i in g.Sectors)index[i]=g;
            for(int i=0;i<m.Walls.Count;i++){
                var f=faces[m.Walls[i].Face];
                if(f.Near>=0&&index[f.Near]!=null)index[f.Near].Edges.Add(i);
                if(!f.Solid&&f.Far>=0&&index[f.Far]!=null)index[f.Far].Edges.Add(i);
            }
            return groups;
        }
        internal PwadOpeningPreview(Map map,PwadViewSurvey.Scanner probe,PwadViewPoint view,string name,bool all){
            scanner=probe;Camera=view;open=new bool[map.Sectors.Count];
            Text=name+"  |  Preview openings";Name="PreviewOpeningsDialog";
            Font=SystemFonts.MessageBoxFont;strong=new Font(Font,FontStyle.Bold);
            BackColor=Theme.Panel;ForeColor=Theme.Text;StartPosition=FormStartPosition.CenterParent;
            ShowInTaskbar=false;MinimizeBox=false;AutoScaleMode=AutoScaleMode.Dpi;
            MinimumSize=new Size(866,552);ClientSize=new Size(1010,616);
            var main=PwadViewRiskForm.Stack(32,42,-100,48);
            main.Padding=new Padding(17,10,17,14);Controls.Add(main);
            result.Name="OpeningResult";result.Font=strong;
            main.Controls.Add(result);main.Controls.Add(reference);
            var body=PwadViewRiskForm.Row(-100,342);main.Controls.Add(body);
            var left=PwadViewRiskForm.Stack(-100,24,28);body.Controls.Add(left);
            mapView.AccessibleName="Visible boundaries and selected opening";
            mapView.LayoutMap(map,new PwadViewSurvey(),4);
            mapView.Inspect=(x,y)=>Inspect(x,y,aim.Value);
            mapView.Aim=a=>Inspect(Camera.X,Camera.Y,a);
            left.Controls.Add(mapView);
            left.Controls.Add(PwadViewRiskForm.Note("Gold   visible walls       Cyan   selected group"));
            left.Controls.Add(hint);
            var right=PwadViewRiskForm.Stack(42,-100,40,26,40,40,72);
            right.Padding=new Padding(16,0,0,0);body.Controls.Add(right);
            right.Controls.Add(PwadViewRiskForm.Note("Check a group to look through it. Select a row to highlight its edges in cyan."));
            states.Name="OpeningGroups";states.AccessibleName="Doors and closed sectors";
            states.Dock=DockStyle.Fill;states.CheckOnClick=true;states.IntegralHeight=false;
            states.HorizontalScrollbar=true;states.BorderStyle=BorderStyle.None;
            states.BackColor=Theme.Background;states.ForeColor=Theme.Text;
            foreach(var group in Groups(map))states.Items.Add(group);
            right.Controls.Add(states);
            states.SelectedIndexChanged+=delegate{Highlight();};
            states.ItemCheck+=(s,args)=>{
                if(!updating)UpdateGroups(args.Index,args.NewValue==CheckState.Checked);
            };
            var presets=PwadViewRiskForm.Row(-29,-42,-29);
            var none=Theme.Button("None");var doors=Theme.Button("Doors only");var every=Theme.Button("All");
            none.Name="OpenNone";doors.Name="OpenDoors";every.Name="OpenAll";
            none.Click+=delegate{Preset(0);};doors.Click+=delegate{Preset(1);};every.Click+=delegate{Preset(2);};
            presets.Controls.Add(none);presets.Controls.Add(doors);presets.Controls.Add(every);
            right.Controls.Add(presets);
            right.Controls.Add(location);
            aim.Name="OpeningAngle";aim.AccessibleName="Direction in degrees from east";
            aim.Minimum=0;aim.Maximum=359;aim.TickFrequency=45;
            aim.LargeChange=15;aim.AutoSize=false;aim.Dock=DockStyle.Fill;
            aim.ValueChanged+=delegate{if(!updating)Inspect(Camera.X,Camera.Y,aim.Value);};
            right.Controls.Add(aim);
            var options=PwadViewRiskForm.Row(-50,-50);
            var peak=Theme.Button("Busiest angle");var zoom=Theme.Button("Zoom in");
            peak.Name="OpeningPeak";zoom.Name="OpeningZoom";
            peak.Click+=delegate{Inspect(Camera.X,Camera.Y,-1);};
            zoom.Click+=delegate{mapView.Zoomed=!mapView.Zoomed;zoom.Text=mapView.Zoomed?"Zoom out":"Zoom in";};
            options.Controls.Add(peak);options.Controls.Add(zoom);right.Controls.Add(options);
            advice.Name="RedrawEstimate";right.Controls.Add(advice);
            var bottom=PwadViewRiskForm.Row(-100,160,103);
            bottom.Controls.Add(PwadViewRiskForm.Note("Visibility estimate only. Map data stays unchanged. Some groups may never open in play."));
            var accept=Theme.Button("Use this view");var close=Theme.Button("Close");
            accept.Name="UseOpeningView";accept.DialogResult=DialogResult.OK;
            close.DialogResult=DialogResult.Cancel;CancelButton=close;
            bottom.Controls.Add(accept);bottom.Controls.Add(close);main.Controls.Add(bottom);
            foreach(var button in new[]{none,doors,every,peak,zoom,accept,close}){
                button.Dock=DockStyle.Fill;button.AutoSize=false;button.Padding=Padding.Empty;button.Margin=new Padding(2);
            }
            if(states.Items.Count==0){
                none.Enabled=doors.Enabled=every.Enabled=false;
                states.Items.Add("No closed sectors in this map.");
                states.Enabled=false;
            }
            ThemePreferences.Style(this);
            Preset(all?2:1);
        }
        void Highlight(){
            var group=states.SelectedItem as Group;
            mapView.SelectedBoundaries=group==null?null:group.Edges;
            mapView.Invalidate();
        }
        void Preset(int mode){
            updating=true;
            try{
                for(int i=0;i<states.Items.Count;i++){
                    var group=states.Items[i] as Group;
                    if(group!=null)states.SetItemChecked(i,mode==2||mode==1&&group.Door);
                }
            }finally{updating=false;}
            UpdateGroups(-1,false);
        }
        void UpdateGroups(int pending,bool value){
            for(int i=0;i<states.Items.Count;i++){
                var group=states.Items[i] as Group;
                if(group==null)continue;
                bool enabled=i==pending?value:states.GetItemChecked(i);
                foreach(int id in group.Sectors)open[id]=enabled;
            }
            Inspect(Camera.X,Camera.Y,Camera.Angle);
        }
        internal void Inspect(int x,int y,int bearing){
            var visible=new HashSet<int>();
            var next=scanner.Probe(x,y,bearing,4,visible,open);
            if(next==null){
                hint.Text="Pick a clear spot with headroom, away from walls.";
                return;
            }
            Camera=next;
            updating=true;
            try{aim.Value=next.Angle;}finally{updating=false;}
            mapView.FocusView(next,visible);
            hint.Text="Click to move. Right-drag to aim.";
            result.Text="Selected openings     ~"+next.Selected+" / "+PwadVisibility.SegmentLimit+" visible segments     "+
                (next.Selected>PwadVisibility.SegmentLimit?"Above the drawing limit":next.Selected>=134?"Near the drawing limit":"Below the segment limit");
            reference.Text="Same angle     Start "+next.Initial+"     Doors only "+next.Open+"     All openings "+next.Stress+
                "     /     Selected view covers "+next.Rooms+" sectors";
            location.Text="Sector "+next.Sector+"   ("+next.Position+")    "+next.Direction;
            advice.Text="With redraw enabled   /   "+next.AfterRedraw();
        }
        protected override void Dispose(bool disposing){
            if(disposing&&!released){released=true;strong.Dispose();}
            base.Dispose(disposing);
        }
    }
}
