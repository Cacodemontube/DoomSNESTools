using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    internal sealed class MapInspectionPanel:UserControl {
        sealed class Item {
            internal readonly int Id;
            readonly string caption;
            internal Item(int id,string caption){Id=id;this.caption=caption;}
            public override string ToString(){return caption;}
        }
        internal InspectionSession State;
        readonly MapCanvas canvas;

        readonly Action<InspectionRow> edit;
        readonly ComboBox kind=Choice("Inspection"),skill=Choice("Skill"),rules=Choice("Practice rules"),
            from=Choice("Observer"),to=Choice("Target"),body=Choice("Moving actor"),blast=Choice("Blast type"),filter=Choice("Roster filter");
        readonly NumericUpDown radius=new NumericUpDown{Minimum=0,Maximum=32767,Increment=8,AccessibleName="Test radius"};
        readonly CheckBox doors=new CheckBox{Text="Preview doors open",AutoSize=true,ForeColor=Theme.Text};
        readonly Label summary=TextLine("Result",Theme.Accent),detail=TextLine("Details",Theme.Text);
        readonly ListBox results=new ListBox{IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=BorderStyle.FixedSingle,
            Dock=DockStyle.Fill,BackColor=Theme.Raised,ForeColor=Theme.Text,AccessibleName="Inspection results"};
        readonly Button go=Theme.Button("Edit selected"),fit=Theme.Button("Fit test");
        readonly ToolTip help=new ToolTip();
        readonly TableLayoutPanel options=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=2,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=Padding.Empty};
        readonly Dictionary<Control,Label> names=new Dictionary<Control,Label>();
        bool loading;
        static ComboBox Choice(string name){
            return new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                BackColor=Theme.Raised,ForeColor=Theme.Text,AccessibleName=name,DropDownWidth=284,MaxDropDownItems=14,IntegralHeight=true};
        }
        static Label TextLine(string name,Color color){
            return new Label{Text=name,AutoSize=true,ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,
                Anchor=AnchorStyles.Left|AnchorStyles.Right,Margin=new Padding(3,5,3,5)};
        }
        void Add(string name,Control c){
            int i=options.RowCount++;
            options.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if(name!=null){
                var label=TextLine(name,Theme.Muted);names.Add(c,label);
                options.Controls.Add(label,0,i);options.Controls.Add(c,1,i);
            }else{
                options.Controls.Add(c,0,i);options.SetColumnSpan(c,2);
            }
        }
        void ShowRow(Control item,bool visible){
            item.Visible=visible;
            if(names.ContainsKey(item))names[item].Visible=visible;
        }
        static void SetItems(ComboBox box,IEnumerable<Item> items,int id){
            box.BeginUpdate();
            try{
                box.Items.Clear();box.Items.AddRange(items.Cast<object>().ToArray());
                for(int i=0;i<box.Items.Count;i++)if(((Item)box.Items[i]).Id==id){box.SelectedIndex=i;break;}
            }finally{box.EndUpdate();}
        }
        internal MapInspectionPanel(MapCanvas canvas,Action close,Action<InspectionRow> edit){
            this.canvas=canvas;this.edit=edit;
            Dock=DockStyle.Fill;BackColor=Theme.Panel;ForeColor=Theme.Text;Padding=new Padding(9);
            AutoScroll=true;MinimumSize=new Size(0,0);
            var heading=new Panel{Height=36,Dock=DockStyle.Top};
            var title=TextLine("MAP INSPECTION",Theme.Accent);title.AutoSize=false;title.Dock=DockStyle.Fill;
            var back=Theme.Button("Close");back.Dock=DockStyle.Right;back.AutoSize=false;back.Width=80;
            back.Click+=delegate{close();};
            heading.Controls.Add(title);heading.Controls.Add(back);
            options.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            kind.Items.AddRange(InspectionSession.Titles);
            skill.Items.AddRange(InspectionSession.Skills);
            rules.Items.AddRange(InspectionSession.Rules);
            filter.Items.AddRange(InspectionSession.Filters);
            blast.Items.AddRange(new[]{"Rocket / barrel","BFG secondary","Test radius"});
            help.SetToolTip(blast,"Use the project's blast rules or try a temporary radius in map units.");
            help.SetToolTip(rules,"Preview which objects the SNES loader will keep. This setting does not change the ROM.");
            help.SetToolTip(skill,"The engine groups five difficulties into three object masks.");
            help.SetToolTip(fit,"Frame the active test on the 2D map.");
            help.SetToolTip(go,"Return to normal editing and select this result.");
            Add(null,kind);Add("Skill",skill);Add("Rules",rules);Add("From",from);Add("To",to);
            Add("Blast",blast);Add("Radius",radius);Add("Actor",body);Add("Show",filter);
            Add(null,doors);Add(null,summary);Add(null,detail);
            radius.Dock=DockStyle.Fill;radius.BackColor=Theme.Raised;radius.ForeColor=Theme.Text;
            var footer=new TableLayoutPanel{ColumnCount=2,RowCount=1,Height=46,Dock=DockStyle.Bottom,Padding=new Padding(0,5,0,0)};
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
            go.AutoSize=fit.AutoSize=false;go.Dock=fit.Dock=DockStyle.Fill;
            footer.Controls.Add(fit,0,0);footer.Controls.Add(go,1,0);
            var content=new Panel{Dock=DockStyle.Fill,MinimumSize=new Size(0,400)};
            content.Controls.Add(results);content.Controls.Add(footer);content.Controls.Add(options);content.Controls.Add(heading);
            Controls.Add(content);
            options.SizeChanged+=delegate{content.MinimumSize=new Size(0,options.Height+heading.Height+footer.Height+96);};
            kind.SelectedIndexChanged+=delegate{
                if(loading||State==null||kind.SelectedIndex<0)return;
                State.Kind=(MapCheck)kind.SelectedIndex;State.Reset(canvas.Mode=="Objects"?canvas.Selected:-1);Present(true);canvas.FitTest();
            };
            skill.SelectedIndexChanged+=delegate{if(!loading&&State!=null){State.Skill=skill.SelectedIndex;UpdateCheck(true);}};
            rules.SelectedIndexChanged+=delegate{if(!loading&&State!=null){State.Mode=rules.SelectedIndex;UpdateCheck(true);}};
            doors.CheckedChanged+=delegate{if(!loading&&State!=null){State.Doors=doors.Checked;UpdateCheck(true);}};
            from.SelectedIndexChanged+=delegate{ChoosePoint(true);};
            to.SelectedIndexChanged+=delegate{ChoosePoint(false);};
            body.SelectedIndexChanged+=delegate{if(!loading&&State!=null&&body.SelectedItem!=null){State.Actor=((Item)body.SelectedItem).Id;UpdateCheck(false);}};
            blast.SelectedIndexChanged+=delegate{if(!loading&&State!=null){State.Explosion=blast.SelectedIndex;UpdateCheck(false);}};
            radius.ValueChanged+=delegate{if(!loading&&State!=null){State.Radius=(int)radius.Value;UpdateCheck(false);}};
            filter.SelectedIndexChanged+=delegate{if(!loading&&State!=null){State.Filter=filter.SelectedIndex;UpdateCheck(false);}};
            results.SelectedIndexChanged+=delegate{
                if(loading||State==null)return;
                State.Highlight=results.SelectedItem as InspectionRow;go.Enabled=State.Highlight!=null;
                if(go.Enabled){
                    help.SetToolTip(results,State.Highlight.Text);
                    canvas.FocusResult(State.Highlight);
                }
                canvas.Invalidate();
            };
            go.Click+=delegate{EditResult();};
            results.DoubleClick+=delegate{EditResult();};
            results.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;EditResult();}};
            fit.Click+=delegate{canvas.FitTest();canvas.Focus();};
            ThemePreferences.Style(this);
        }
        void ChoosePoint(bool first){
            if(loading||State==null)return;
            var item=(first?from:to).SelectedItem as Item;
            if(item==null)return;
            State.SetPoint(first,item.Id,first?State.A:State.B);Present(false);canvas.FitTest();
        }
        void EditResult(){if(State!=null&&State.Highlight!=null)edit(State.Highlight);}
        void UpdateCheck(bool rebuild){State.Refresh(rebuild);Present(rebuild);}
        internal void Bind(InspectionSession session){
            State=session;canvas.Inspection=session;Present(true);
        }
        internal void RefreshFromMap(){Present(false);}
        internal void Present(bool reset){
            if(State==null)return;
            var s=State;loading=true;options.SuspendLayout();results.BeginUpdate();
            try{
                kind.SelectedIndex=(int)s.Kind;skill.SelectedIndex=s.Skill;rules.SelectedIndex=s.Mode;
                doors.Checked=s.Doors;blast.SelectedIndex=s.Explosion;filter.SelectedIndex=s.Filter;radius.Value=s.Radius;
                bool sight=s.Kind==MapCheck.Sight,explosion=s.Kind==MapCheck.Blast,move=s.Kind==MapCheck.Collision;
                ShowRow(skill,!move);ShowRow(rules,!move);ShowRow(from,sight);ShowRow(to,sight);
                ShowRow(body,move);ShowRow(blast,explosion);ShowRow(radius,explosion&&s.Explosion==2);
                ShowRow(filter,s.Kind==MapCheck.Spawns);ShowRow(doors,s.Kind!=MapCheck.Spawns);
                if(sight){
                    var actors=Enumerable.Range(0,s.Map.Things.Count);
                    var observers=actors.Where(i=>InspectionSession.IsEnemy(s.Map.Things[i]));
                    var targets=actors.Where(i=>InspectionSession.IsTarget(s.Map.Things[i]));
                    Func<int,Item> caption=i=>new Item(i,s.Name(i)+(s.Data!=null&&!s.Data.Roster.Loaded(i)?"   (inactive)":""));
                    SetItems(from,new[]{new Item(-1,"Point   "+InspectionSession.Coordinates(s.A))}.Concat(observers.Select(caption)),s.Source);
                    SetItems(to,new[]{new Item(-1,"Point   "+InspectionSession.Coordinates(s.B))}.Concat(targets.Select(caption)),s.Target);
                }
                if(move&&reset){
                    var kinds=new[]{0}.Concat(Enumerable.Range(6,9)).Concat(s.Map.Things.Where(InspectionSession.IsEnemy).Select(t=>t.Type)).Distinct();
                    SetItems(body,kinds.Select(id=>new Item(id,(id==0?"Player":s.Rom.ObjectName(id))+
                        (s.Data==null?"":"   ("+s.Data.Bounds.Diameter(id)+" wide)"))),s.Actor);
                }
                summary.Text=s.Summary;detail.Text=s.Detail;help.SetToolTip(detail,s.Detail);
                fit.Text=s.Kind==MapCheck.Spawns?"Fit map":"Fit test";
                results.Items.Clear();results.Items.AddRange(s.Rows.Cast<object>().ToArray());
                results.SelectedItem=s.Highlight;go.Enabled=s.Highlight!=null;
                if(s.Highlight!=null)help.SetToolTip(results,s.Highlight.Text);
            }finally{results.EndUpdate();options.ResumeLayout(true);loading=false;canvas.Invalidate();}
        }
        protected override void Dispose(bool disposing){if(disposing)help.Dispose();base.Dispose(disposing);}
    }
}
