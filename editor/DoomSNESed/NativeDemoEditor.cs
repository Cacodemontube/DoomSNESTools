using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed class NativeDemoEditor:UserControl {
        readonly Action changed;
        Rom source;
        EngineSettings settings;
        NativeDemoProject draft;
        List<NativeDemoEntry> items=new List<NativeDemoEntry>();
        bool loading;
        int selected=-1,playerBytes;
        NativeDemoLevel[] levels=new NativeDemoLevel[0];
        public Func<System.Threading.Tasks.Task<Rom>> RecordingSource {get;set;}
        public Func<NativeDemoLevel[]> SelectedLevels {get;set;}

        readonly CheckBox enabled=new CheckBox{Name="DemoEnabled",Text="Play demos after title",AutoSize=true};
        readonly CheckBox shuffle=new CheckBox{Name="DemoShuffle",Text="Shuffle each round",AutoSize=true};
        readonly NumericUpDown idle=new NumericUpDown{Name="DemoTitleDelay",DecimalPlaces=2,Increment=.25m,Minimum=.02m,Maximum=546.13m,Width=86};
        readonly ComboBox level=new ComboBox{Name="DemoLevel",DropDownStyle=ComboBoxStyle.DropDownList,MaxDropDownItems=14,Dock=DockStyle.Fill};
        readonly Label summary=TextLine("DemoSummary","");
        readonly Label notice=TextLine("DemoHelp","");
        readonly Label counter=TextLine("DemoCount","");
        readonly Label stepLabel=TextLine("DemoStepCount","");
        readonly DataGridView grid=new DataGridView {
            Name="DemoPlaylist",Dock=DockStyle.Fill,ReadOnly=true,RowHeadersVisible=false,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,AllowUserToResizeRows=false,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
            BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal
        };
        readonly TextBox nameBox=new TextBox{Name="DemoName",MaxLength=80,Dock=DockStyle.Fill};
        readonly ListBox steps=new ListBox{Name="DemoSteps",Dock=DockStyle.Fill,IntegralHeight=false};
        readonly NumericUpDown duration=new NumericUpDown{Name="DemoStepDuration",Minimum=1,Maximum=65535,Value=30,Width=82};
        readonly CheckedListBox buttons=new CheckedListBox{Name="DemoStepButtons",CheckOnClick=true,MultiColumn=true,Dock=DockStyle.Fill,IntegralHeight=false};
        readonly Button capture=ActionButton("RecordDemoGameplay","Record gameplay...");
        readonly Button import=ActionButton("ImportDemoRecording","Import...");
        readonly Button original=ActionButton("OriginalDemoRecording","DoomFX E1M1");
        readonly Button create=ActionButton("NewDemoRecording","New");
        readonly Button remove=ActionButton("RemoveDemoRecording","Remove");
        readonly Button export=ActionButton("ExportDemoRecording","Export...");
        readonly Button up=ActionButton("MoveDemoUp","Move up");
        readonly Button down=ActionButton("MoveDemoDown","Move down");
        readonly Button assign=ActionButton("AssignDemoLevel","Assign level");
        readonly Button addStep=ActionButton("AddDemoStep","Add step");
        readonly Button deleteStep=ActionButton("RemoveDemoStep","Remove step");
        readonly ToolTip tips=new ToolTip{AutoPopDelay=18000};
        static readonly string[] Names={"Up","Down","Left","Right","A / Use","B / Run","X / Change weapon","Y / Fire","L / Strafe left","R / Strafe right"};
        static readonly int[] Masks={0x800,0x400,0x200,0x100,0x80,0x8000,0x40,0x4000,0x20,0x10};

        static Label TextLine(string name,string text){
            return new Label{Name=name,Text=text,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
        }
        static Button ActionButton(string name,string text){
            var b=Theme.Button(text);b.Name=name;b.Margin=new Padding(3);b.Padding=new Padding(7,0,7,0);b.MinimumSize=new Size(0,32);return b;
        }
        static TableLayoutPanel Table(int[] columns,int[] rows){
            var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,ColumnCount=columns.Length,RowCount=rows.Length};
            foreach(int v in columns)panel.ColumnStyles.Add(new ColumnStyle(v<0?SizeType.Percent:v>0?SizeType.Absolute:SizeType.AutoSize,Math.Abs(v)));
            foreach(int v in rows)panel.RowStyles.Add(new RowStyle(v<0?SizeType.Percent:v>0?SizeType.Absolute:SizeType.AutoSize,Math.Abs(v)));
            return panel;
        }
        static Control Row(params Control[] controls){
            var panel=Table(controls.Select(c=>c.Dock==DockStyle.Fill&&!(c is Label)?-100:0).ToArray(),new[]{-100});
            int index=0;
            foreach(var c in controls){
                var text=c as Label;
                if(text!=null){text.AutoSize=true;text.Dock=DockStyle.None;}
                if(c.Dock!=DockStyle.Fill)c.Anchor=AnchorStyles.Left;
                panel.Controls.Add(c,index++,0);
            }
            return panel;
        }
        static DataGridViewTextBoxColumn Column(string text,int weight,int min){
            return new DataGridViewTextBoxColumn{HeaderText=text,FillWeight=weight,MinimumWidth=min,SortMode=DataGridViewColumnSortMode.NotSortable};
        }
        void LayoutEditor(){
            Name="NativeDemoEditor";Dock=DockStyle.Fill;Padding=new Padding(12,5,10,6);
            BackColor=Theme.Panel;ForeColor=Theme.Text;
            steps.BackColor=buttons.BackColor=Theme.Background;
            steps.ForeColor=buttons.ForeColor=Theme.Text;
            counter.ForeColor=stepLabel.ForeColor=Theme.Mint;
            summary.ForeColor=Theme.Text;
            AutoScroll=true;
            var content=Table(new[]{-100},new[]{34,44,-100,26,38});
            content.MinimumSize=new Size(754,423);
            enabled.Margin=new Padding(3,3,14,3);shuffle.Margin=enabled.Margin;
            enabled.Paint+=Theme.DisabledCaption;shuffle.Paint+=Theme.DisabledCaption;
            content.Controls.Add(Row(enabled,shuffle,TextLine("","Title delay (s)"),idle),0,0);
            level.Margin=new Padding(5,6,6,3);level.DropDownWidth=310;
            content.Controls.Add(Row(TextLine("","Level"),level,capture,import,create,original),0,1);

            grid.Columns.Add(Column("#",8,30));grid.Columns.Add(Column("Level",18,64));grid.Columns.Add(Column("Recording",37,85));
            grid.Columns.Add(Column("Polls",17,56));grid.Columns.Add(Column("ROM (B)",20,77));
            grid.RowTemplate.Height=26;grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight=29;
            grid.Columns[3].DefaultCellStyle.Alignment=grid.Columns[4].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            var body=Table(new[]{-53,-47},new[]{-100});
            var left=Table(new[]{-100},new[]{26,-100,42,42});
            left.Padding=new Padding(0,0,6,0);
            left.Controls.Add(counter,0,0);left.Controls.Add(grid,0,1);
            left.Controls.Add(Row(TextLine("","Name"),nameBox,assign),0,2);
            left.Controls.Add(Row(up,down,remove,export),0,3);
            var right=Table(new[]{-100},new[]{26,-100,42,114});
            right.Padding=new Padding(6,0,0,0);
            right.Controls.Add(stepLabel,0,0);right.Controls.Add(steps,0,1);
            right.Controls.Add(Row(TextLine("","Polls"),duration,addStep,deleteStep),0,2);
            right.Controls.Add(buttons,0,3);buttons.Items.AddRange(Names);
            buttons.Resize+=delegate{buttons.ColumnWidth=Math.Max(126,(buttons.ClientSize.Width-3)/2);};
            buttons.FontChanged+=delegate{right.RowStyles[3].Height=buttons.ItemHeight*5+12;};
            right.RowStyles[3].Height=buttons.ItemHeight*5+12;
            body.Controls.Add(left,0,0);body.Controls.Add(right,1,0);content.Controls.Add(body,0,2);
            content.Controls.Add(summary,0,3);content.Controls.Add(notice,0,4);
            Controls.Add(content);
            tips.SetToolTip(level,"Choose the level for the next recording or import. Assign level changes just the selected entry.");
            tips.SetToolTip(shuffle,"Play every recording once in a random order, then reshuffle without repeating the last demo. Turn off to play in list order.");
            tips.SetToolTip(enabled,"Use the native title countdown. Turning this on disables the title menu, permanent title and XBAND level selection.");
            tips.SetToolTip(grid,"ROM bytes include the stream header and its directory entry. The player is shared by the whole list.");
            tips.SetToolTip(nameBox,"A project label. ROMs store the level and input data and reopen with numbered names.");
            tips.SetToolTip(assign,"Reassign this recording to the level above. Test again if the map layout has changed.");
            tips.SetToolTip(original,"Append the recovered DoomFX E1M1 recording from your local archive or select its DEMO file.");
            tips.SetToolTip(import,"Add a native DoomFX DEMO or .demo recording for the level above.");
            tips.SetToolTip(export,"Save the selected input stream as a native .demo file. Raw recordings carry no level metadata.");
            tips.SetToolTip(create,"Add a short input sequence to edit by hand.");
            tips.SetToolTip(duration,"Duration in native input polls. One poll can span several video frames.");
        }

        public NativeDemoEditor(Action onChanged){
            changed=onChanged??delegate{};
            LayoutEditor();
            enabled.CheckedChanged+=delegate{Guard(delegate{
                NativeDemoOptions.SetEnabled(settings,source.Bytes,enabled.Checked);
                changed();RefreshDraft(selected,steps.SelectedIndex);
                if(enabled.Checked)Info("A title button starts a normal game. Controller input or mouse motion cancels a demo. XBAND and the title menu are off.");
            });};
            idle.ValueChanged+=delegate{Guard(delegate{
                TitleBehavior.SetIdleFrames(settings,source.Bytes,(int)decimal.Round(idle.Value*60m,0,MidpointRounding.AwayFromZero));changed();
            });};
            shuffle.CheckedChanged+=delegate{Guard(delegate{Commit(items,selected,steps.SelectedIndex);});};
            level.SelectedIndexChanged+=delegate{if(!loading)UpdateActions();};
            grid.CurrentCellChanged+=delegate{
                if(!loading&&grid.CurrentCell!=null&&grid.CurrentCell.RowIndex!=selected)SelectRecording(grid.CurrentCell.RowIndex,0);
            };
            capture.Click+=delegate{Guard(RecordGameplay);};
            create.Click+=delegate{SetRecording(new byte[]{30,0,0,8,30,0,0,2,30,0,0,0},"New recording");};
            import.Click+=delegate{Guard(delegate{ChooseRecording(false);});};
            original.Click+=delegate{Guard(delegate{ChooseRecording(true);});};
            export.Click+=delegate{Guard(Export);};
            up.Click+=delegate{MoveRecording(-1);};
            down.Click+=delegate{MoveRecording(1);};
            assign.Click+=delegate{Guard(delegate{
                var choice=Choice();
                var copy=CopyItems();copy[selected].Slot=choice.Slot;copy[selected].Marker=choice.Marker;
                Commit(copy,selected,steps.SelectedIndex);
            });};
            remove.Click+=delegate{Guard(delegate{
                var copy=CopyItems();copy.RemoveAt(selected);
                Commit(copy,Math.Min(selected,copy.Count-1),0);
            });};
            nameBox.TextChanged+=delegate{Guard(delegate{
                if(!ValidSelection())return;
                items[selected].Name=nameBox.Text;
                settings.Demo=draft.Clone();grid.Rows[selected].Cells[2].Value=nameBox.Text;
                changed();
            });};
            steps.SelectedIndexChanged+=delegate{if(!loading)SelectStep();};
            duration.ValueChanged+=delegate{SaveStep(-1,false);};
            buttons.ItemCheck+=delegate(object sender,ItemCheckEventArgs e){SaveStep(e.Index,e.NewValue==CheckState.Checked);};
            addStep.Click+=delegate{Guard(delegate{
                var copy=CopyItems();
                var entry=copy[selected];
                Bin.Require(entry.Data.Length<NativeDemoRecording.MaximumBytes,"The selected recording has reached 1,024 steps.");
                entry.Data=entry.Data.Concat(new byte[]{30,0,0,0}).ToArray();
                Commit(copy,selected,entry.Data.Length/4-1);
            });};
            deleteStep.Click+=delegate{Guard(delegate{
                int index=steps.SelectedIndex;
                var copy=CopyItems();
                var entry=copy[selected];
                Bin.Require(index>=0&&entry.Data.Length>4,"Keep at least one step.");
                entry.Data=entry.Data.Take(index*4).Concat(entry.Data.Skip(index*4+4)).ToArray();
                Commit(copy,selected,index);
            });};
            ThemePreferences.Style(this);
        }

        protected override void Dispose(bool disposing){if(disposing)tips.Dispose();base.Dispose(disposing);}
        void Info(string text){
            notice.ForeColor=Theme.Text;notice.Text=text;tips.SetToolTip(notice,text);
        }
        void Error(Exception ex){
            notice.ForeColor=Theme.ErrorText;
            notice.Text=ex.Message;tips.SetToolTip(notice,notice.Text);
        }
        void Guard(Action action){
            if(loading||source==null||settings==null)return;
            try{action();}catch(Exception ex){
                loading=true;try{enabled.Checked=draft!=null&&draft.Enabled;}finally{loading=false;}
                Error(ex);
            }
        }
        List<NativeDemoEntry> CopyItems(){return items.Select(x=>x.Copy()).ToList();}
        void Commit(List<NativeDemoEntry> entries,int row,int step){
            var value=NativeDemoProject.From(entries,enabled.Checked,shuffle.Checked);
            settings.Demo=value;
            changed();
            RefreshDraft(row,step);
        }
        void MoveRecording(int delta){
            Guard(delegate{
                int next=selected+delta;
                if(next<0||next>=items.Count)return;
                var copy=CopyItems();var entry=copy[selected];copy.RemoveAt(selected);copy.Insert(next,entry);
                Commit(copy,next,steps.SelectedIndex);
            });
        }
        public void LoadSubject(Rom rom,EngineSettings state){
            bool same=source==rom&&settings==state;
            source=rom;settings=state;Enabled=!RomLayout.SourceBuilt(rom.Bytes);
            if(!Enabled){Info("Demo playback is unavailable for this relocated DoomFX engine.");return;}
            loading=true;
            try{
                var selectedLevels=SelectedLevels==null?null:SelectedLevels();
                levels=selectedLevels??NativeDemoLevel.Available(rom);
                level.BeginUpdate();level.Items.Clear();level.Items.AddRange(levels.Cast<object>().ToArray());
                if(level.Items.Count>0)level.SelectedIndex=0;
            }finally{level.EndUpdate();loading=false;}
            RefreshDraft(same?selected:0,same?steps.SelectedIndex:0);
        }

        NativeDemoLevel Choice(){
            var value=level.SelectedItem as NativeDemoLevel;
            Bin.Require(value!=null,"Enable a map in Maps and choose it here first.");
            return value;
        }
        void RecordGameplay(){
            var choice=Choice();
            using(var dialog=new NativeDemoCaptureDialog(RecordingSource,choice)){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                Append(dialog.Recording,"Gameplay "+(items.Count+1),new NativeDemoLevel(dialog.RecordedSlot,choice.Marker,choice.Label));
                Info("Recorded "+choice.Label+". "+dialog.StopReason+".");
            }
        }
        public void SetRecording(byte[] bytes,string name){
            Guard(delegate{Append(bytes,name,Choice());});
        }
        void Append(byte[] bytes,string name,NativeDemoLevel target){
            Bin.Require(items.Count<NativeDemoProject.Limit,"Remove a recording before adding another. The limit is 32.");
            var recording=NativeDemoRecording.Read(bytes,name);
            var copy=CopyItems();
            copy.Add(new NativeDemoEntry{Slot=target.Slot,Marker=target.Marker,Name=recording.Name,Data=recording.Bytes});
            Commit(copy,copy.Count-1,0);
        }
        void ChooseRecording(bool recovered){
            string reference=Environment.GetEnvironmentVariable("DOOMSNESTOOLS_E1M1_DEMO");
            var target=recovered?levels.FirstOrDefault(v=>v.Marker=="E1M1"||v.Slot==0&&string.IsNullOrEmpty(v.Marker)):Choice();
            Bin.Require(target!=null,"The original recording needs E1M1 in this campaign.");
            if(recovered&&File.Exists(reference)){
                Bin.Require(new FileInfo(reference).Length<=NativeDemoRecording.MaximumBytes,"A native recording must fit 4,096 bytes.");
                Append(File.ReadAllBytes(reference),"DoomFX E1M1",target);return;
            }
            using(var dialog=new OpenFileDialog{Title=recovered?"Locate the DoomFX E1M1 DEMO recording":"Import native DoomFX controller recording",Filter="Native DoomFX recording|DEMO;*.demo;*.bin|All files|*.*",FileName=recovered?"DEMO":""}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                Bin.Require(new FileInfo(dialog.FileName).Length<=NativeDemoRecording.MaximumBytes,"A native recording must fit 4,096 bytes.");
                Append(File.ReadAllBytes(dialog.FileName),Path.GetFileName(dialog.FileName),target);
            }
        }
        void Export(){
            if(!ValidSelection())return;
            var entry=items[selected];
            using(var dialog=new SaveFileDialog{Filter="Native DoomFX recording|*.demo",DefaultExt="demo",FileName="Doom-"+MapName(entry)+"-"+(selected+1)+".demo"}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                Bin.Require(Path.GetExtension(dialog.FileName).Equals(".demo",StringComparison.OrdinalIgnoreCase),"Choose a .demo filename.");
                Bin.Atomic(dialog.FileName,entry.Data);
                Info("Saved "+Path.GetFileName(dialog.FileName)+". When importing, choose "+MapName(entry)+" in the Level list.");
            }
        }

        bool ValidSelection(){return selected>=0&&selected<items.Count;}
        NativeDemoLevel Match(NativeDemoEntry entry){
            if(entry.Slot<0&&string.IsNullOrEmpty(entry.Marker)){
                if(levels.Length==0)return null;
                int startup=NativeStartupFlow.Get(settings,source.Bytes,2);
                return startup==0?levels[0]:levels.FirstOrDefault(v=>v.Slot==startup);
            }
            return levels.FirstOrDefault(v=>v.Matches(entry));
        }
        string MapName(NativeDemoEntry entry){
            if(!string.IsNullOrEmpty(entry.Marker))return entry.Marker;
            if(entry.Slot>=0)return NativeDemoLevel.MapId(entry.Slot);
            var first=Match(entry);
            return first==null?"Startup":first.Slot<0?first.Marker:NativeDemoLevel.MapId(first.Slot);
        }
        void RefreshDraft(int row,int step){
            if(source==null)return;
            loading=true;
            try{
                draft=NativeDemoOptions.Current(settings,source.Bytes)??new NativeDemoProject();
                items=draft.Entries();
                enabled.Checked=draft.Enabled;
                idle.Value=Math.Max(idle.Minimum,Math.Min(idle.Maximum,TitleBehavior.IdleFrames(settings,source.Bytes)/60m));
                shuffle.Checked=draft.Shuffle;
                playerBytes=items.Count==0?0:NativeDemoOptions.AllocationBytes(settings,source.Bytes)-items.Sum(e=>NativeDemoOptions.RecordingCost(draft,e));
                grid.SuspendLayout();
                grid.Rows.Clear();
                for(int i=0;i<items.Count;i++){
                    var entry=items[i];
                    bool present=Match(entry)!=null;
                    grid.Rows.Add(i+1,MapName(entry)+(present?"":" *"),entry.Name,entry.Read().TotalPolls.ToString("N0"),NativeDemoOptions.RecordingCost(draft,entry).ToString("N0"));
                    grid.Rows[i].Cells[1].ToolTipText=present?Match(entry).Label:"Missing map. Select a level and click Assign level.";
                    grid.Rows[i].Cells[4].ToolTipText=entry.Data.Length+" input bytes"+(draft.UsesPlaylist()?" plus 40 bytes for the header and directory entry.":".");
                }
                row=Math.Min(Math.Max(0,row),items.Count-1);
                if(row>=0)grid.CurrentCell=grid.Rows[row].Cells[0];
            }finally{grid.ResumeLayout();loading=false;}
            SelectRecording(row,step);
        }
        void UpdateActions(){
            bool valid=ValidSelection(),canAdd=levels.Length>0&&items.Count<NativeDemoProject.Limit;
            enabled.Enabled=items.Count!=0;
            shuffle.Enabled=items.Count>1;
            level.Enabled=levels.Length>0;
            create.Enabled=import.Enabled=canAdd;capture.Enabled=canAdd&&RecordingSource!=null;
            original.Enabled=canAdd&&levels.Any(v=>v.Marker=="E1M1"||v.Slot==0&&string.IsNullOrEmpty(v.Marker));
            assign.Enabled=valid&&level.SelectedItem!=null&&(Match(items[selected])!=level.SelectedItem||items[selected].Slot<0&&string.IsNullOrEmpty(items[selected].Marker));
            remove.Enabled=export.Enabled=nameBox.Enabled=valid;
            up.Enabled=valid&&selected>0;down.Enabled=valid&&selected+1<items.Count;
            addStep.Enabled=valid&&items[selected].Data.Length<NativeDemoRecording.MaximumBytes;
            deleteStep.Enabled=valid&&items[selected].Data.Length>4;
        }
        void SelectRecording(int row,int step){
            selected=row;
            loading=true;steps.BeginUpdate();
            try{
                steps.Items.Clear();
                counter.Text="Playlist   "+items.Count+" / "+NativeDemoProject.Limit;
                stepLabel.Text="Controller steps";
                summary.Text="ROM space   0 B     |     Each recording can hold 4096 input bytes.";
                nameBox.Text="";
                if(ValidSelection()){
                    var entry=items[row];
                    nameBox.Text=entry.Name;
                    var match=Match(entry);
                    if(match!=null)level.SelectedItem=match;
                    var rec=entry.Read();
                    foreach(var evt in rec.Events)steps.Items.Add(StepText(evt.Polls,evt.Buttons));
                    steps.SelectedIndex=Math.Min(Math.Max(step,0),steps.Items.Count-1);
                    stepLabel.Text="Controller steps   "+rec.Events.Count+" / 1024";
                    int total=playerBytes+items.Sum(v=>NativeDemoOptions.RecordingCost(draft,v));
                    summary.Text="ROM space   "+total.ToString("N0")+" B     |     Shared player   "+playerBytes.ToString("N0")+" B     |     Selected input   "+entry.Data.Length+" / 4096 B";
                }
                if(levels.Length==0)Info("Check at least one PWAD map in Maps, then return here to record it.");
                else if(items.Any(v=>Match(v)==null))Info("* Map unavailable. Enable it in Maps, assign a different level or remove the recording before building.");
                else if(!ValidSelection())Info("Choose a level and record gameplay, import a DoomFX recording or create input steps. Each new recording is added to the list.");
                else Info(!enabled.Checked?"Enable playback to run the list after the countdown. Disabled recordings stay in the ROM until removed.":
                    "A title button starts a normal game. Input during a demo returns to the title. Start and Select are ignored in imported steps.");
                UpdateActions();
            }finally{steps.EndUpdate();loading=false;}
            SelectStep();
        }
        static string StepText(int polls,int mask){
            return polls+(polls==1?" poll    ":" polls   ")+string.Join(" + ",Names.Where((name,index)=>(mask&Masks[index])!=0).DefaultIfEmpty("No buttons"));
        }
        void SelectStep(){
            loading=true;
            try{
                bool valid=ValidSelection()&&steps.SelectedIndex>=0;
                buttons.Enabled=duration.Enabled=valid;
                int at=steps.SelectedIndex*4;
                duration.Value=valid?Bin.U16(items[selected].Data,at):30;
                int mask=valid?Bin.U16(items[selected].Data,at+2):0;
                for(int i=0;i<Masks.Length;i++)buttons.SetItemChecked(i,(mask&Masks[i])!=0);
            }finally{loading=false;}
        }
        void SaveStep(int changedButton,bool check){
            if(loading||!ValidSelection()||steps.SelectedIndex<0)return;
            Guard(delegate{
                int index=steps.SelectedIndex,at=index*4;
                var entry=items[selected];
                int mask=Bin.U16(entry.Data,at+2)&NativeDemoRecording.MenuMask;
                for(int i=0;i<Masks.Length;i++)if(i==changedButton?check:buttons.GetItemChecked(i))mask|=Masks[i];
                Bin.W16(entry.Data,at,(int)duration.Value);Bin.W16(entry.Data,at+2,mask);
                settings.Demo=draft.Clone();
                loading=true;
                try{
                    steps.Items[index]=StepText((int)duration.Value,mask);
                    grid.Rows[selected].Cells[3].Value=entry.Read().TotalPolls.ToString("N0");
                }finally{loading=false;}
                changed();
            });
        }
    }
}
