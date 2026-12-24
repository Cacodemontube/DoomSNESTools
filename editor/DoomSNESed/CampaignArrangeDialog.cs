using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    internal sealed class CampaignArrangeDialog:Form {
        readonly DataGridView table=new DataGridView();
        readonly ComboBox position=new ComboBox();
        readonly CheckBox linear=new CheckBox();
        readonly Label status=new Label();
        readonly Button up=Theme.Button("Move up"),down=Theme.Button("Move down"),
            move=Theme.Button("Move"),accept=Theme.Button("Apply order");
        readonly string[] sources,originals;
        readonly Dictionary<string,string> titles;
        readonly TextReplacement edit;
        readonly HashSet<string> secrets;
        readonly Dictionary<string,int> original;
        Dictionary<string,int> targets;
        bool refreshing,reset;
        internal Dictionary<string,int> Result{get;private set;}
        internal bool Linear{get{return linear.Checked;}}
        string Selected{get{return table.CurrentRow==null?null:table.CurrentRow.Tag as string;}}

        internal CampaignArrangeDialog(string[] levels,Dictionary<string,int> assignments,bool straight,
                string[] names,Dictionary<string,string> defaults,TextReplacement edited,
                HashSet<string> branches,string focus){
            Text="Arrange maps";StartPosition=FormStartPosition.CenterParent;
            BackColor=Theme.Panel;ForeColor=Theme.Text;Font=new Font("Segoe UI",10);
            MinimumSize=new Size(734,474);ClientSize=new Size(842,554);ShowInTaskbar=false;
            KeyPreview=true;
            sources=levels;originals=names;titles=defaults;edit=edited;secrets=branches;
            original=CampaignPlacement.Copy(assignments);
            targets=CampaignPlacement.Targets(sources,original);
            var body=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16,12,16,14),
                ColumnCount=1,RowCount=7,BackColor=Theme.Panel};
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int n in new[]{30,36,0,52,32,34,40})
                body.RowStyles.Add(new RowStyle(n==0?SizeType.Percent:SizeType.Absolute,n==0?100:n));
            var title=Caption("Campaign order",true);title.Font=new Font(Font.FontFamily,13,FontStyle.Bold);
            body.Controls.Add(title);
            body.Controls.Add(Caption("Select a level and move it to a SNES slot. Occupied slots swap places. Empty slots are skipped.",false));
            table.Name="MapPlacementGrid";table.Dock=DockStyle.Fill;
            table.Margin=new Padding(0,0,0,4);table.BackgroundColor=Theme.Background;table.GridColor=Theme.Grid;
            table.BorderStyle=BorderStyle.None;table.AllowUserToAddRows=table.AllowUserToDeleteRows=false;
            table.AllowUserToResizeRows=false;table.RowHeadersVisible=false;table.MultiSelect=false;table.ReadOnly=true;
            table.EnableHeadersVisualStyles=false;table.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            table.ColumnHeadersHeight=34;table.RowTemplate.Height=29;
            table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
            table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
            table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{
                BackColor=Theme.Raised,ForeColor=Theme.Text,Padding=new Padding(6,0,2,0),Font=new Font(Font,FontStyle.Bold)};
            table.DefaultCellStyle=new DataGridViewCellStyle{BackColor=Theme.Background,ForeColor=Theme.Text,
                SelectionBackColor=Theme.Selected,SelectionForeColor=Theme.SelectionText,Padding=new Padding(6,0,2,0)};
            table.AlternatingRowsDefaultCellStyle.BackColor=Theme.Blend(Theme.Background,Theme.Panel,.5f);
            string[] headings={"SNES slot","PWAD","Automap / XBAND","Normal exit","Secret exit"};
            int[] widths={108,96,0,124,113};
            for(int i=0;i<widths.Length;i++){
                var col=new DataGridViewTextBoxColumn{HeaderText=headings[i],Name="Placement"+i,SortMode=DataGridViewColumnSortMode.NotSortable};
                if(widths[i]==0)col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;else col.Width=widths[i];
                table.Columns.Add(col);
            }
            body.Controls.Add(table);
            var actions=new TableLayoutPanel{ColumnCount=6,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty,Padding=new Padding(0,6,0,5)};
            actions.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(int x in new[]{110,124,0,108,190,90})
                actions.ColumnStyles.Add(new ColumnStyle(x==0?SizeType.Percent:SizeType.Absolute,x==0?100:x));
            Configure(up,"MoveMapUp");Configure(down,"MoveMapDown");Configure(move,"MoveToSlot");
            up.Click+=delegate{Shift(-1);};down.Click+=delegate{Shift(1);};
            actions.Controls.Add(up);actions.Controls.Add(down);actions.Controls.Add(new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty});
            actions.Controls.Add(Caption("Destination",true));
            position.Name="MapDestination";position.DropDownStyle=ComboBoxStyle.DropDownList;
            position.Dock=DockStyle.Fill;position.Margin=new Padding(0,7,10,0);position.MaxDropDownItems=12;
            position.BackColor=Theme.Raised;position.ForeColor=Theme.Text;
            position.SelectedIndexChanged+=delegate{UpdateMove();};
            move.Margin=Padding.Empty;move.Click+=delegate{MoveTo(position.SelectedIndex);};
            actions.Controls.Add(position);actions.Controls.Add(move);body.Controls.Add(actions);
            linear.Name="LinearCampaign";linear.Text="Play M9 in sequence instead of using secret exits";
            linear.Dock=DockStyle.Fill;linear.Checked=straight;linear.ForeColor=Theme.Text;
            linear.CheckedChanged+=delegate{RefreshRows(Selected);};
            body.Controls.Add(linear);
            status.Dock=DockStyle.Fill;status.Margin=Padding.Empty;status.AutoEllipsis=true;
            status.ForeColor=Theme.Mint;status.TextAlign=ContentAlignment.MiddleLeft;body.Controls.Add(status);
            var buttons=new TableLayoutPanel{ColumnCount=4,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty};
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(int x in new[]{194,0,112,150})buttons.ColumnStyles.Add(new ColumnStyle(x==0?SizeType.Percent:SizeType.Absolute,x==0?100:x));
            var restore=Theme.Button("Restore PWAD order");Configure(restore,"ResetMapPlacement");
            restore.Click+=delegate{reset=true;targets=CampaignPlacement.Targets(sources,null);linear.Checked=false;RefreshRows(Selected);};
            var cancel=Theme.Button("Cancel");Configure(cancel,"CancelMapPlacement");cancel.DialogResult=DialogResult.Cancel;
            Configure(accept,"ApplyMapPlacement");accept.Margin=Padding.Empty;
            ((WorkspaceButton)accept).Emphasized=true;accept.Click+=delegate{SaveOrder();};
            buttons.Controls.Add(restore);buttons.Controls.Add(new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty});buttons.Controls.Add(cancel);buttons.Controls.Add(accept);
            body.Controls.Add(buttons);Controls.Add(body);CancelButton=cancel;AcceptButton=accept;
            KeyDown+=delegate(object sender,KeyEventArgs e){
                if(!e.Alt||(e.KeyCode!=Keys.Up&&e.KeyCode!=Keys.Down)||position.ContainsFocus)return;
                e.Handled=e.SuppressKeyPress=true;Shift(e.KeyCode==Keys.Up?-1:1);
            };
            table.SelectionChanged+=delegate{if(!refreshing)SelectPosition();};
            RefreshRows(focus);Shown+=delegate{table.Focus();};
        }
        static void Configure(Button button,string name){
            button.Name=name;button.Dock=DockStyle.Fill;button.AutoSize=false;
            button.Padding=Padding.Empty;button.Margin=new Padding(0,0,8,0);
        }
        static Label Caption(string text,bool primary){
            return new Label{Text=text,UseMnemonic=false,Margin=Padding.Empty,Dock=DockStyle.Fill,AutoEllipsis=true,
                ForeColor=primary?Theme.Text:Theme.Muted,TextAlign=ContentAlignment.MiddleLeft};
        }
        void Shift(int direction){
            if(Selected==null)return;
            int index=table.CurrentRow.Index+direction;
            if(index>=0&&index<table.RowCount)MoveTo(targets[(string)table.Rows[index].Tag]);
        }
        void MoveTo(int slot){
            string current=Selected;
            if(current==null||slot<0||slot>=27||slot==targets[current])return;
            string occupant=sources.FirstOrDefault(name=>targets[name]==slot);
            if(occupant!=null)targets[occupant]=targets[current];
            targets[current]=slot;RefreshRows(current);
        }
        void UpdateMove(){
            int slot=position.SelectedIndex;
            move.Enabled=Selected!=null&&slot>=0&&targets[Selected]!=slot;
            move.Text=move.Enabled&&targets.Values.Contains(slot)?"Swap":"Move";
        }
        void SelectPosition(){
            if(Selected==null)return;
            up.Enabled=table.CurrentRow.Index>0;down.Enabled=table.CurrentRow.Index<table.RowCount-1;
            position.SelectedIndex=targets[Selected];UpdateMove();
        }
        void RefreshRows(string focus){
            refreshing=true;
            try{
                var sorted=sources.OrderBy(m=>targets[m]).ToArray();
                var slots=sorted.Select(m=>targets[m]).ToArray();
                var branches=CampaignRoute.Branches(slots,sorted.Where(secrets.Contains).Select(m=>targets[m]),linear.Checked);
                var exits=CampaignRoute.Next(slots,branches);
                string note;string[] names;
                try{
                    names=MapNames.CampaignNames(originals,edit,sorted,slots,titles,out note);
                    status.ForeColor=Theme.Mint;accept.Enabled=true;
                    status.Text=slots.Length+(slots.Length==1?" map":" maps")+"     /     "+branches.Count+(branches.Count==1?" secret route":" secret routes")+"     /     "+
                        "First level  "+MapNames.Slot(slots[0])+"     /     Alt + Up or Down to swap neighbors";
                }catch(System.IO.InvalidDataException ex){
                    names=originals;status.Text=ex.Message;status.ForeColor=Theme.ErrorText;accept.Enabled=false;
                }
                table.Rows.Clear();int selected=0;
                foreach(string source in sorted){
                    int slot=targets[source],secret;
                    int i=table.Rows.Add(MapNames.Slot(slot),source,names[slot],
                        exits[slot]==27?"Ending":MapNames.Slot(exits[slot]),
                        branches.TryGetValue(slot,out secret)?MapNames.Slot(secret):"");
                    var row=table.Rows[i];row.Tag=source;
                    if(source!=MapNames.Slot(slot))row.Cells[0].Style.ForeColor=Theme.Mint;
                    if(source==focus)selected=i;
                }
                table.CurrentCell=table.Rows[selected].Cells[0];
                position.BeginUpdate();
                try{
                    position.Items.Clear();
                    for(int slot=0;slot<27;slot++){
                        string occupant=sources.FirstOrDefault(s=>targets[s]==slot);
                        position.Items.Add(MapNames.Slot(slot)+"    "+(occupant??"Empty"));
                    }
                }finally{position.EndUpdate();}
                SelectPosition();
            }finally{refreshing=false;}
        }
        void SaveOrder(){
            Result=new Dictionary<string,int>();
            foreach(var pair in original)
                if(!reset&&!targets.ContainsKey(pair.Key)&&!targets.ContainsValue(pair.Value))Result.Add(pair.Key,pair.Value);
            foreach(var pair in targets)
                if(MapNames.SourceSlot(pair.Key)!=pair.Value)Result.Add(pair.Key,pair.Value);
            DialogResult=DialogResult.OK;Close();
        }
    }
}
