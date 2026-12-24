using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    internal sealed class InspectionRow {
        internal readonly string Text;
        internal readonly int Id;
        internal readonly bool Line;
        internal InspectionRow(string text,int id,bool line){Text=text;Id=id;Line=line;}
        public override string ToString(){return Text;}
    }

    internal sealed class InspectionSession {
        internal static readonly string[] Titles={"Monster sight","Blast cover","Collision grid","Spawns and capacity"};
        internal static readonly string[] Skills={"Easy  (1-2)","Medium  (3)","Hard  (4-5)"};
        internal static readonly string[] Rules={"Solo","Extra items","Extra enemies","Items + enemies","No enemies","No enemies + items"};
        internal static readonly string[] Filters={"Starts and skipped extras","All objects","Loaded objects","Over capacity","Multiplayer extras","Inactive at this skill"};
        internal readonly Rom Rom;
        internal readonly Map Map;
        internal readonly List<InspectionRow> Rows=new List<InspectionRow>();
        internal readonly Dictionary<int,string> StartNotes=new Dictionary<int,string>();
        internal MapCheck Kind;
        internal MapInspection Data;
        internal Point A,B;
        internal int Source=-1,Target=-1,Skill=1,Mode,Actor,Explosion,Radius=128,Filter;
        internal bool Doors;
        internal SightCheck Sight;
        internal BlastCheck Blast;
        internal CollisionPath Path;
        internal InspectionRow Highlight;
        internal string Summary,Detail,Legend,Hint,Error;
        internal InspectionSession(Rom rom,Map map,MapCheck kind,int selected,bool doors){
            Rom=rom;Map=map;Kind=kind;Doors=doors;
            Mode=XbandPractice.Get(rom.Project.Engine,rom.Bytes);
            Reset(selected);
        }
        internal static string Coordinates(Point p){return p.X+", "+p.Y;}
        internal string Name(int i){return "#"+i+"  "+Rom.ObjectName(Map.Things[i].Type);}
        internal string Label(int i,Point point){return i>=0?Name(i):"Point  "+Coordinates(point);}
        internal void Reset(int selected){
            Source=Target=-1;Actor=0;Error=null;
            int player=Map.Things.FindIndex(t=>t.Type==0);
            if(selected<0||selected>=Map.Things.Count)selected=-1;
            var origin=player<0?Map.Vertices.FirstOrDefault()??new Point():Position(player);
            A=origin;B=new Point(A.X+128,A.Y);
            if(Kind==MapCheck.Sight){
                Target=player;B=origin;
                var roster=new SpawnRoster(Map,Skill,Mode);
                Source=selected>=0&&IsEnemy(Map.Things[selected])?selected:Nearest(origin,Double.PositiveInfinity,
                    i=>roster.Loaded(i)&&IsEnemy(Map.Things[i]));
                if(Source>=0)A=Position(Source);else A=new Point(B.X+128,B.Y);
            }else if(Kind==MapCheck.Blast){
                var blast=selected>=0?selected:Nearest(origin,Double.PositiveInfinity,i=>Map.Things[i].Type==49);
                if(blast>=0){Source=blast;A=Position(blast);}
            }else if(Kind==MapCheck.Collision&&selected>=0&&(IsEnemy(Map.Things[selected])||Map.Things[selected].Type==0)){
                Source=selected;A=Position(selected);Actor=Map.Things[selected].Type;B=new Point(A.X+128,A.Y);
            }
            Refresh(true);
        }
        internal static bool IsEnemy(Thing t){return t.Type>=6&&t.Type<=14||t.Type>=49&&(t.Flags&64)!=0;}
        internal static bool IsTarget(Thing t){return (t.Flags&0x20)!=0&&(t.Type==0||t.Type>=6);}
        Point Position(int index){var t=Map.Things[index];return new Point(t.X,t.Y);}
        int Nearest(Point p,double distance,Func<int,bool> accept){
            int best=-1;double limit=distance*distance;
            for(int i=0;i<Map.Things.Count;i++){
                var t=Map.Things[i];double dx=p.X-t.X,dy=p.Y-t.Y,d=dx*dx+dy*dy;
                if(d<limit&&accept(i)){limit=d;best=i;}
            }
            return best;
        }
        internal void Place(bool first,Point at,double pickRadius){
            if(Kind==MapCheck.Spawns){
                int id=Nearest(at,pickRadius,i=>true);
                Highlight=Rows.FirstOrDefault(r=>r.Id==id);
                if(Highlight==null&&id>=0){Filter=1;Refresh(false);Highlight=Rows.FirstOrDefault(r=>r.Id==id);}
                return;
            }
            if(Kind==MapCheck.Blast)first=true;
            int match=Kind==MapCheck.Collision?-1:Nearest(at,pickRadius,
                i=>Kind==MapCheck.Blast||(first?IsEnemy(Map.Things[i]):IsTarget(Map.Things[i])));
            SetPoint(first,match,at);
        }
        internal void SetPoint(bool first,int id,Point at){
            if(id>=0)at=Position(id);
            if(first){Source=id;A=at;}else{Target=id;B=at;}
            Refresh(false);
        }
        internal void Refresh(bool rebuild){
            Rows.Clear();StartNotes.Clear();Sight=null;Blast=null;Path=null;Highlight=null;
            Summary=Detail=Legend=Hint="";Error=null;
            try{
                if(rebuild||Data==null)Data=new MapInspection(Rom,Map,Skill,Mode,Doors);
                switch(Kind){
                    case MapCheck.Sight:ShowSight();break;
                    case MapCheck.Blast:ShowBlast();break;
                    case MapCheck.Collision:ShowCollision();break;
                    case MapCheck.Spawns:ShowSpawns();break;
                }
            }catch(System.IO.InvalidDataException ex){Fail(ex.Message);}
            catch(ArgumentException ex){Fail(ex.Message);}
            catch(InvalidOperationException ex){Fail(ex.Message);}
            catch(IndexOutOfRangeException){Fail("A map reference is outside the current geometry.");}
        }
        void Fail(string reason){
            Error=reason;Summary="Inspection unavailable";Detail=reason;Hint="Finish the geometry or check this map with F5. Esc returns to editing.";
            Data=null;Rows.Clear();
        }
        void AddLine(int id,string reason){Rows.Add(new InspectionRow("Line "+id+"    "+reason,id,true));}
        void AddThing(int id,string reason){Rows.Add(new InspectionRow(Name(id)+"    "+reason,id,false));}
        void ShowSight(){
            Sight=Data.Sight(A,B,Source,Target);
            var blocks=Sight.Crossings.Where(l=>l.Obstruction!=null).ToList();
            bool inactive=Source>=0&&!Data.Roster.Loaded(Source)||Target>=0&&!Data.Roster.Loaded(Target);
            Summary=Sight.Bit<0?"Point outside map":Sight.Rejected?"Sight rejected":!Sight.Visible?"Sight blocked":"Clear line of sight";
            if(inactive)Summary+="  (inactive actor)";
            Detail="Sector "+Sight.From+"  to  "+Sight.To+"     "+Sight.Table+
                (Sight.Bit>=0?"  bit "+Sight.Bit:"")+"\r\n"+
                (Sight.Rejected?"Pair rejected before tracing. ":Sight.Bit>=0?"Pair allowed. ":"Choose two points inside the map. ")+
                blocks.Count+" blockers on "+Sight.Crossings.Count+" crossings.";
            foreach(var x in Sight.Crossings)AddLine(x.Line,x.Obstruction??"Open passage");
            Legend="A   Observer      B   Target      X   Obstruction";
            Hint="Left-click a monster or a point. Right-click its target. The trace uses starting heights. Esc returns to editing.";
        }
        void ShowBlast(){
            Blast=Data.Blast(A,Explosion==1,Explosion==2?(int?)Radius:null);
            Summary=Blast.Exposed.Count+" exposed     "+Blast.Shielded.Count+" in cover";
            string range=Blast.MinRadius==Blast.MaxRadius?Blast.MinRadius.ToString():Blast.MinRadius+" to "+Blast.MaxRadius;
            Detail=Explosion==1?"BFG secondary blast. No distance cutoff.\r\nPlayer 1 is immune to this secondary blast.":
                (Explosion==2?"Test":"Native")+" square reach  "+range+" units\r\n"+Blast.Beyond+" active targets outside range. Impact at "+Coordinates(A)+".";
            if(Data.Sector(A)<0){Summary="Impact outside map";Detail="Click inside the map to test an explosion.";}
            foreach(int i in Blast.Exposed)AddThing(i,"Exposed");
            foreach(int i in Blast.Shielded)AddThing(i,"Behind line "+Blast.Cover[i]);
            Legend="X   Exposed      Ring   In cover      Red line   Shield";
            Hint="Click to move the blast. Hold Shift to ignore nearby objects. Tests an instant hit on loaded targets. Esc returns to editing.";
        }
        void ShowCollision(){
            Path=Data.Movement(A,B,Actor);
            string forward=Path.Forward.Count!=0?"Blocked":"Clear",back=Path.Backward.Count!=0?"blocked":"clear";
            Summary=Path.Outside?"Outside BLOCKMAP":forward+"   /   reverse "+back;
            int cell=Data.Grid.Cell(B.X,B.Y);
            Detail=Data.Grid.Source+"   "+Data.Grid.Width+" x "+Data.Grid.Height+" cells   /   "+Path.Cells.Count+" checked\r\n"+
                Path.Lines.Count+" lines   /   diameter "+(Path.Radius*2)+"   /   height "+Path.Height+"\r\n"+
                (cell<0?"B outside grid":"B in cell "+(cell%Data.Grid.Width)+", "+(cell/Data.Grid.Width))+
                (Path.Clearance.Count!=0?"   /   edge gap "+Path.Narrowest.ToString("0.#"):"")+
                (Path.Lines.Count>63?"\r\nOver 63 lines. Test a shorter move.":"");
            foreach(int i in Path.Lines.OrderBy(i=>Path.Forward.ContainsKey(i)?0:Path.Backward.ContainsKey(i)?1:2)){
                string left,right;
                if(!Path.Forward.TryGetValue(i,out left))left="Clear";
                if(!Path.Backward.TryGetValue(i,out right))right="Clear";
                AddLine(i,(Path.Clearance.Contains(i)?"Radius    ":"")+(left==right?left:left+" / "+right));
            }
            Legend="A to B   Move      Red   Blocked      Gold   Reverse only";
            Hint="Left-click the start. Right-click the destination. Tests a straight move against lines and openings. Actors and sliding can change the outcome.";
        }
        void ShowSpawns(){
            var roster=Data.Roster;
            var test=new SoloStartChecks(Map,Rom.Bytes,Rom.Project.Engine);
            int valid=0;
            for(int i=0;i<Map.Things.Count;i++){
                var t=Map.Things[i];
                if(t.Type!=4)continue;
                string note=test.Ground(t)??test.Occupied(t,roster);
                StartNotes.Add(i,note);if(note==null)valid++;
            }
            Summary=roster.Movable+" / 84 movable     "+roster.Fixed+" / 180 fixed";
            Detail=valid+" / "+StartNotes.Count+" usable shuffle starts"+(valid==0?"   (Player 1 fallback)":"")+
                "\r\n"+roster.Extra+" extras loaded   /   "+roster.Skipped+" skipped at limit\r\n"+
                roster.SkippedExtra+" of the skipped objects are extras.";
            foreach(int i in Enumerable.Range(0,Map.Things.Count)){
                var t=Map.Things[i];var status=roster.Status[i];
                bool mp=(t.Flags&16)!=0,start=t.Type==0||t.Type==4;
                if(Filter==0&&!start&&status!=SpawnStatus.Full||Filter==2&&!roster.Loaded(i)||
                   Filter==3&&status!=SpawnStatus.Full||Filter==4&&(!mp||!XbandPractice.Includes(3,t.Type))||
                   Filter==5&&(roster.Loaded(i)||status==SpawnStatus.Start||status==SpawnStatus.Full))continue;
                string what=t.Type==4?StartNotes[i]??"Usable":status==SpawnStatus.Full?"Skipped at limit":
                    status==SpawnStatus.Loaded?(t.Type==0?"Player 1":(t.Flags&64)!=0?"Movable":"Fixed"):
                    status==SpawnStatus.MissingSkill?"Off at this skill":status==SpawnStatus.Hidden?"Hidden by rules":
                    status==SpawnStatus.MultiplayerOnly?"Multiplayer only":"Extra loaded";
                AddThing(i,what);
            }
            Legend="P   Player 1      D   Usable start      X   Skipped or blocked";
            Hint="Click an object for its load status. Skill and practice rules are preview controls. Double-click a result to edit it.";
        }
    }
}
