using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    internal sealed class NewGameEditor:UserControl {
        readonly Action changed;
        readonly CheckBox custom=new CheckBox{Name="CustomizeNewGame",Text="Customize New Game",Dock=DockStyle.Fill};
        readonly CheckBox continuous=new CheckBox{Name="ContinuousCampaign",Text="Continuous campaign",Dock=DockStyle.Fill};
        readonly Label routeTitle=TextLine("CampaignTitle"),routeStart=TextLine("CampaignStart"),
            routeInfo=TextLine("CampaignRouteSummary"),routeEnd=TextLine("CampaignEnd");
        readonly Control episodeCard,routeCard;
        readonly CheckBox[] entries=new CheckBox[8];
        readonly Button[] only=new Button[8];
        readonly Label[] maps=new Label[3];
        readonly Label help=TextLine("NewGameHelp"),notice=TextLine("NewGameStatus");
        readonly Label skillCount=TextLine("NewGameSkillCount"),episodeCount=TextLine("NewGameEpisodeCount");
        readonly NewGamePreview skills=new NewGamePreview(true),episodes=new NewGamePreview(false);
        readonly Button all=Theme.Button("Enable all");
        byte[] source;
        EngineSettings settings;
        int[] slots=new int[0];
        int value,draft=NewGameChoices.All,skill,episode;
        bool loading;

        static Label TextLine(string name){
            return new Label{Name=name,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Theme.Text,UseMnemonic=false,Margin=new Padding(8,0,6,0)};
        }
        static TableLayoutPanel Table(int[] columns,int[] rows){
            var t=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=rows.Length,ColumnCount=columns.Length,
                Margin=Padding.Empty,Padding=Padding.Empty};
            foreach(int n in columns)t.ColumnStyles.Add(new ColumnStyle(n<0?SizeType.Percent:SizeType.Absolute,Math.Abs(n)));
            foreach(int n in rows)t.RowStyles.Add(new RowStyle(n<0?SizeType.Percent:SizeType.Absolute,Math.Abs(n)));
            return t;
        }
        static void Wide(TableLayoutPanel t,Control c,int row){
            t.Controls.Add(c,0,row);t.SetColumnSpan(c,t.ColumnCount);
        }
        TableLayoutPanel Card(bool isSkill){
            var card=Table(new[]{-100,75},isSkill?new[]{30,35,35,35,35,35,-100}:new[]{30,58,58,59,-100});
            card.BackColor=Theme.Background;
            card.Margin=new Padding(isSkill?0:5,2,isSkill?5:0,3);
            var title=isSkill?skillCount:episodeCount;
            title.ForeColor=Theme.Mint;
            Wide(card,title,0);
            int count=isSkill?5:3;
            for(int i=0;i<count;i++){
                int bit=isSkill?i:i+5;
                string name=isSkill?NewGameChoices.Skills[i]:"E"+(i+1)+"   "+NewGameChoices.Episodes[i];
                var box=entries[bit]=new CheckBox{Name=(isSkill?"NewGameSkill":"NewGameEpisode")+(i+1),
                    AccessibleName=name,Text=name,Dock=DockStyle.Fill,Margin=new Padding(9,1,1,0)};
                box.Paint+=Theme.DisabledCaption;
                box.CheckedChanged+=delegate{if(!loading)Choose(bit,box.Checked,false);};
                var button=only[bit]=Theme.Button("Only");
                button.Name="Only"+box.Name;
                button.AccessibleName="Only "+name;
                button.Padding=Padding.Empty;
                button.AutoSize=false;
                button.MinimumSize=Size.Empty;
                button.Dock=DockStyle.Fill;
                button.Margin=new Padding(3,isSkill?3:14,8,isSkill?3:15);
                button.Click+=delegate{Choose(bit,true,true);};
                if(isSkill)card.Controls.Add(box,0,i+1);
                else{
                    var stack=Table(new[]{-100},new[]{30,-100});
                    var line=maps[i]=TextLine("NewGameStart"+(i+1));
                    line.Margin=new Padding(28,0,0,3);
                    line.TextAlign=ContentAlignment.TopLeft;
                    line.ForeColor=Theme.Muted;
                    stack.Controls.Add(box,0,0);stack.Controls.Add(line,0,1);
                    card.Controls.Add(stack,0,i+1);
                }
                card.Controls.Add(button,1,i+1);
            }
            Wide(card,isSkill?skills:episodes,count+1);
            return card;
        }
        Control RouteCard(){
            var card=Table(new[]{-100},new[]{34,38,-100,62});
            card.BackColor=Theme.Background;
            card.Padding=new Padding(8,3,8,5);
            routeTitle.ForeColor=Theme.Mint;
            routeTitle.Text="One campaign";
            routeInfo.TextAlign=ContentAlignment.TopLeft;
            routeEnd.ForeColor=Theme.Muted;
            routeEnd.Text="Carry health, armor, weapons and ammo across episodes. Keys reset on each map.";
            card.Controls.Add(routeTitle,0,0);
            card.Controls.Add(routeStart,0,1);
            card.Controls.Add(routeInfo,0,2);
            card.Controls.Add(routeEnd,0,3);
            return card;
        }
        internal NewGameEditor(Action onChange){
            changed=onChange;
            Name="NewGameEditor";Dock=DockStyle.Fill;AutoScroll=true;
            Padding=new Padding(10,4,10,5);
            ForeColor=Theme.Text;BackColor=Theme.Panel;
            var content=Table(new[]{-50,-50},new[]{39,43,-100,24,44});
            AutoScrollMinSize=new Size(626,365);
            var options=Table(new[]{-50,-50,126},new[]{-100});
            custom.Margin=new Padding(8,2,2,2);
            custom.CheckedChanged+=delegate{if(!loading)Commit(custom.Checked?draft:0);};
            all.Name="EnableAllNewGame";
            all.Dock=DockStyle.Fill;all.AutoSize=false;all.MinimumSize=Size.Empty;all.Padding=Padding.Empty;
            all.Margin=new Padding(3,3,4,3);
            all.Click+=delegate{Commit(NewGameChoices.All);};
            continuous.Margin=new Padding(4,2,2,2);
            continuous.CheckedChanged+=delegate{
                if(loading)return;
                int mask=value==0?NewGameChoices.All:value;
                Commit(continuous.Checked?(mask|NewGameChoices.Continuous):(mask&NewGameChoices.All));
            };
            options.Controls.Add(custom,0,0);options.Controls.Add(continuous,1,0);options.Controls.Add(all,2,0);
            Wide(content,options,0);Wide(content,help,1);
            var right=new Panel{Dock=DockStyle.Fill,Margin=new Padding(5,2,0,3)};
            episodeCard=Card(false);routeCard=RouteCard();routeCard.Visible=false;
            right.Controls.Add(episodeCard);right.Controls.Add(routeCard);
            content.Controls.Add(Card(true),0,2);content.Controls.Add(right,1,2);
            var instruction=TextLine("NewGamePreviewHelp");
            instruction.Text="Click a preview or use Up and Down to move the skull without changing settings.";
            instruction.ForeColor=Theme.Muted;
            Wide(content,instruction,3);Wide(content,notice,4);
            Controls.Add(content);
            ClientSizeChanged+=delegate{FitWindow(content);};
            FitWindow(content);
            skills.Moved=direction=>MoveSkull(true,direction);
            episodes.Moved=direction=>MoveSkull(false,direction);
        }
        bool? compact;
        void FitWindow(TableLayoutPanel content){
            bool small=ClientSize.Height<476;
            if(compact==small)return;
            compact=small;
            content.SuspendLayout();
            try{
                content.RowStyles[0].Height=small?32:39;
                content.RowStyles[1].Height=small?36:43;
                content.RowStyles[3].Height=small?21:24;
                content.RowStyles[4].Height=small?28:44;
                for(int i=0;i<8;i++){
                    var table=(TableLayoutPanel)only[i].Parent;
                    table.RowStyles[0].Height=small?22:30;
                    table.RowStyles[i<5?i+1:i-4].Height=i<5?(small?25:35):(small?42:58);
                    int gap=i<5?(small?1:3):(small?9:14);
                    only[i].Margin=new Padding(3,gap,8,gap);
                    if(i>=5){
                        ((TableLayoutPanel)entries[i].Parent).RowStyles[0].Height=small?22:30;
                        maps[i-5].Margin=new Padding(28,0,0,small?0:3);
                    }
                }
            }finally{content.ResumeLayout(true);}
        }
        internal void LoadSubject(Rom rom,EngineSettings engine,int[] levels){
            int selected=NewGameChoices.Get(engine,rom.Bytes);
            skills.LoadArt(rom.Bytes);
            episodes.LoadArt(rom.Bytes);
            if(source!=rom.Bytes||settings!=engine)draft=NewGameChoices.All;
            settings=engine;source=rom.Bytes;slots=levels;
            value=selected;
            if(value!=0)draft=value;
            RefreshChoices(null);
        }
        int[] VisibleSkills(){
            return NewGameChoices.SkillIds(value==0?NewGameChoices.All:value);
        }
        int[] VisibleEpisodes(){
            if(NewGameChoices.IsContinuous(value))return new int[0];
            if(value==0)return Enumerable.Range(0,skill<2?1:skill==2?2:3).ToArray();
            return NewGameChoices.Starts(value,slots).Select(s=>s/9).ToArray();
        }
        void Choose(int bit,bool check,bool single){
            int mask=value==0?NewGameChoices.All:value,group=bit<5?31:224;
            if(single)mask&=~group;
            mask=check?mask|(1<<bit):mask&~(1<<bit);
            if((mask&group)==0){
                RefreshChoices(bit<5?"Keep at least one difficulty enabled.":"Keep at least one episode enabled.");
                return;
            }
            if(bit>=5&&slots.Length>0&&NewGameChoices.Starts(mask,slots).Length==0){
                RefreshChoices("Keep at least one episode with an included map enabled.");
                return;
            }
            Commit(mask);
        }
        void Commit(int mask){
            NewGameChoices.Set(settings,source,mask);
            value=mask;
            if(mask!=0)draft=mask;
            RefreshChoices(null);
            if(changed!=null)changed();
        }
        void MoveSkull(bool isSkill,int direction){
            if(source==null)return;
            int[] rows=isSkill?VisibleSkills():VisibleEpisodes();
            if(rows.Length==0)return;
            int cursor=Array.IndexOf(rows,isSkill?skill:episode);
            int next=rows[(cursor+rows.Length+direction)%rows.Length];
            if(isSkill){skill=next;episode=VisibleEpisodes().DefaultIfEmpty(-1).First();}
            else episode=next;
            RefreshPreview();
        }
        void RefreshPreview(){
            int[] rows=VisibleSkills(),shown=VisibleEpisodes();
            skills.ShowChoices(rows.Sum(i=>1<<i),skill);
            episodes.ShowChoices(shown.Sum(i=>1<<i),episode);
            skillCount.Text="Difficulties    "+rows.Length+" of 5";
            episodeCount.Text="Episodes    "+shown.Length+" of 3 shown";
        }
        void RefreshChoices(string error){
            loading=true;
            try{
                custom.Checked=value!=0;
                bool oneRoute=NewGameChoices.IsContinuous(value);
                continuous.Checked=oneRoute;
                episodeCard.Visible=!oneRoute;
                routeCard.Visible=oneRoute;
                if(oneRoute){
                    routeStart.Text=slots.Length==0?"No maps selected":"New Game starts at "+MapNames.Slot(slots[0]);
                    routeInfo.Text=string.Join("\r\n\r\n",slots.GroupBy(s=>s/9).Select(group=>
                        "Episode "+(group.Key+1)+"   /   "+group.Count()+(group.Count()==1?" map":" maps")+
                        "   /   "+MapNames.Slot(group.First())));
                }
                int mask=value==0?NewGameChoices.All:value;
                for(int i=0;i<8;i++){
                    int[] inEpisode=i<5?null:slots.Where(s=>s/9==i-5).ToArray();
                    bool exists=i<5||inEpisode.Length>0;
                    entries[i].Enabled=only[i].Enabled=exists&&(i<5||!oneRoute);
                    entries[i].Checked=(value==0||exists)&&(mask&(1<<i))!=0;
                    if(i>=5)maps[i-5].Text=exists?
                        (inEpisode.Length==1?"1 map":inEpisode.Length+" maps")+"   /   Starts at "+MapNames.Slot(inEpisode[0]):
                        value==0?"No maps in selection":"No maps   /   Hidden";
                }
                int[] rows=VisibleSkills();
                skill=NewGameChoices.Preferred(rows,NewGameChoices.InitialSkill(source));
                episode=VisibleEpisodes().DefaultIfEmpty(-1).First();
                RefreshPreview();
                help.Text=oneRoute?
                    "Choose a difficulty at startup. All skills can continue through every included episode.":value==0?
                    "The original game unlocks episodes by difficulty. Edit any choice to customize the menu.":
                    "All checked difficulties can start any checked episode with maps. Exits and XBAND stay unchanged.";
                int[] starts=NewGameChoices.Starts(mask,slots);
                if(value!=0&&starts.Length==0)error=slots.Length==0?"Select at least one map on the Maps tab before building.":
                    "No checked episode contains a map. Enable an episode with maps before building.";
                notice.ForeColor=error!=null?Theme.ErrorText:Theme.Mint;
                if(error!=null)notice.Text=error;
                else if(oneRoute)notice.Text="No episode menu   /   "+slots.Length+(slots.Length==1?" map":" maps")+
                    "   /   Default difficulty   "+NewGameChoices.Skills[skill];
                else if(value==0)notice.Text="Original menu   /   Turn on Customize New Game to hide empty episodes.";
                else{
                    int original;
                    if(settings.Values==null||!settings.Values.TryGetValue(NativeStartupFlow.Keys[2],out original))
                        original=NewGameChoices.InitialMap(source);
                    int start=NewGameChoices.FirstMap(starts,slots,original);
                    notice.Text="Normal start   /   "+MapNames.Slot(start)+"   /   "+NewGameChoices.Skills[skill]
                        +"     •     "+rows.Length+(rows.Length==1?" difficulty":" difficulties")+"   /   "
                        +starts.Length+(starts.Length==1?" episode":" episodes");
                }
            }finally{loading=false;}
        }
    }
}
