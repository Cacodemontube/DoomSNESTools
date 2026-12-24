using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace DoomSNESed {
    public static class ThemePreferences {
        public static int Mode {get;private set;}
        static bool clearAeroGlass=true;public static bool ClearAeroGlass{get{return clearAeroGlass;}}
        static int aeroFrostStrength=30;public static int AeroFrostStrength{get{return aeroFrostStrength;}}
        static string FrostSettingsPath{get{return Path.ChangeExtension(SettingsPath,"frost.txt");}}
        static string GlassSettingsPath{get{return Path.ChangeExtension(SettingsPath,"glass.txt");}}
        public static string SettingsPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoomSNESTools","theme.txt");
        static Color visualizerColor=Color.FromArgb(35,220,75);public static Color VisualizerColor{get{return visualizerColor;}}
        public static string VisualizerSettingsPath{get{return Path.ChangeExtension(SettingsPath,"visualizer.txt");}}
        public static void SetVisualizerColor(Color color){color=Color.FromArgb(color.R,color.G,color.B);if(visualizerColor==color)return;var old=Colors();visualizerColor=color;if(Mode==VisualizerAppearance.Mode){var next=VisualizerPalette();UsePalette(next);foreach(var form in LiveForms())RecolorVisualizerAccent(form,old,next);VisualizerComposition.RefreshAll(LiveForms());}VisualizerAppearance.ThemeChanged();}
        static Color[] VisualizerPalette(){var c=VisualizerColor;return new[]{Color.FromArgb(8,14,18),Color.FromArgb(14,22,28),Color.FromArgb(26,37,44),Color.FromArgb(49,70,82),Theme.Blend(c,Color.White,.45f),Theme.Blend(c,Color.White,.65f),Color.FromArgb(233,242,242),Color.FromArgb(158,183,187)};}
        static void LoadVisualizerColor(){Color color=Color.FromArgb(35,220,75);if(File.Exists(VisualizerSettingsPath)){var parts=File.ReadAllText(VisualizerSettingsPath).Trim().Split(',');int red,green,blue;if(parts.Length==3&&int.TryParse(parts[0],out red)&&int.TryParse(parts[1],out green)&&int.TryParse(parts[2],out blue)&&red>=0&&red<=255&&green>=0&&green<=255&&blue>=0&&blue<=255)color=Color.FromArgb(red,green,blue);}visualizerColor=color;}
#if TOOLS_UNIX
        // Mono uses the X11 backend. Keep the same IDs for the three standard
        // palettes and avoid activating any Windows-only composition hooks.
        static readonly string[] Names={"Classic green","Light - black text on white / light gray","Dark - white text on black / dark gray","Windows Media Player Visualizer (animated header)"};
        static readonly int[] ModeIds={0,1,2,VisualizerAppearance.Mode};
#else
        static readonly string[] Names={"Classic green","Light - black text on white / light gray","Dark - white text on black / dark gray","Windows 98 Classic","Windows XP Luna","Windows Vista Aero","Windows 7 Aero","Amiga Workbench 1.0","Amiga Workbench 3.0","Mac OS 9 Platinum","Mac OS X Aqua","Windows Media Player Visualizer"};
        static readonly int[] ModeIds=Enumerable.Range(0,Names.Length).ToArray();
#endif
        internal static void GridSplitter(PropertyGrid grid,Color color){
#if TOOLS_UNIX
            // Mono paints grid labels in SystemColors.ControlText and fills
            // the header with CategoryForeColor. Match that text in every
            // palette, including when a dark GTK theme supplies light text.
            bool lightInk=SystemColors.ControlText.GetBrightness()>.5f;
            grid.ViewForeColor=SystemColors.ControlText;
            grid.ViewBackColor=lightInk ? Color.FromArgb(29,35,33) : Color.FromArgb(248,250,249);
            grid.CategoryForeColor=lightInk ? Color.FromArgb(50,64,59) : Color.FromArgb(211,224,218);
            grid.LineColor=lightInk ? Color.FromArgb(68,78,74) : Color.FromArgb(194,204,200);
#else
            grid.CategorySplitterColor=color;
#endif
        }
        // WinForms can temporarily omit a live form from OpenForms while its
        // HWND is recreated. Keep only weak references so later theme changes
        // still restore that window without retaining closed dialogs.
        static readonly List<WeakReference> TrackedForms=new List<WeakReference>();
        static void Track(Form form){TrackedForms.RemoveAll(r=>{var f=r.Target as Form;return f==null||f.IsDisposed;});if(!TrackedForms.Any(r=>ReferenceEquals(r.Target,form)))TrackedForms.Add(new WeakReference(form));}
        static Form[] LiveForms(){return Application.OpenForms.Cast<Form>().Concat(TrackedForms.Select(r=>r.Target as Form)).Where(f=>f!=null&&!f.IsDisposed).Distinct().ToArray();}
        static Color[] Colors(){return new[]{Theme.Background,Theme.Panel,Theme.Raised,Theme.Border,Theme.Accent,Theme.Mint,Theme.Text,Theme.Muted,Theme.ErrorText};}
        static void UsePalette(Color[] next){Theme.ErrorText=AeroClientStyle.Readable(Color.Salmon,next[1]);Theme.Background=next[0];Theme.Panel=next[1];Theme.Raised=next[2];Theme.Border=next[3];Theme.Accent=next[4];Theme.Mint=next[5];Theme.Text=next[6];Theme.Muted=next[7];}
        static void Save(int mode){Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));File.WriteAllText(VisualizerSettingsPath,VisualizerColor.R+","+VisualizerColor.G+","+VisualizerColor.B);File.WriteAllText(SettingsPath,mode.ToString(System.Globalization.CultureInfo.InvariantCulture));}
        // RGB dragging only changes colors. Re-running frame/font/alpha setup
        // for every slider tick causes unnecessary native layout and repaints.
        // RGB dragging changes the animation and accents,not native control backgrounds.
        static void RecolorVisualizerAccent(Control c,Color[] old,Color[] next){if(c.ForeColor==old[4])c.ForeColor=next[4];else if(c.ForeColor==old[5])c.ForeColor=next[5];foreach(Control child in c.Controls)RecolorVisualizerAccent(child,old,next);if(c.Visible&&(c is Button||c is ListBox||c is TreeView||c is TabControl||c is EditorBanner))c.Invalidate();}
        public static void SetMode(int mode,bool save){
            if(Array.IndexOf(ModeIds,mode)<0)throw new ArgumentOutOfRangeException("mode");
            if(mode==Mode&&mode==VisualizerAppearance.Mode){if(save)Save(mode);VisualizerComposition.RefreshAll(LiveForms());return;}
            VisualizerComposition.PrepareThemeChange(mode);try{
            Color[] old=Colors();
            int[][] rgb=mode==0?new[]{new[]{9,19,16},new[]{16,32,27},new[]{24,46,37},new[]{46,78,61},new[]{154,218,109},new[]{132,224,174},new[]{223,236,225},new[]{146,173,154}}:
                mode==1?new[]{new[]{255,255,255},new[]{242,242,242},new[]{226,226,226},new[]{130,130,130},new[]{0,82,140},new[]{0,72,100},new[]{16,16,16},new[]{70,70,70}}:
                mode==9?new[]{new[]{221,221,221},new[]{221,221,221},new[]{255,255,255},new[]{112,112,112},new[]{64,80,160},new[]{48,64,128},new[]{0,0,0},new[]{90,90,90}}:
                mode==10?new[]{new[]{245,245,245},new[]{240,240,240},new[]{255,255,255},new[]{145,149,156},new[]{51,121,207},new[]{24,83,151},new[]{0,0,0},new[]{96,96,96}}:
                mode==7?new[]{new[]{255,255,255},new[]{255,255,255},new[]{255,255,255},new[]{0,85,170},new[]{0,85,170},new[]{0,85,170},new[]{0,85,170},new[]{85,85,85}}:
                mode==8?new[]{new[]{170,170,170},new[]{170,170,170},new[]{187,187,187},new[]{0,0,0},new[]{68,102,170},new[]{0,0,0},new[]{0,0,0},new[]{60,60,60}}:
                mode==5?new[]{new[]{240,240,240},new[]{240,240,240},new[]{232,232,232},new[]{137,148,158},new[]{51,102,153},new[]{0,90,150},new[]{0,0,0},new[]{80,80,80}}:
                mode==6?new[]{new[]{240,240,240},new[]{240,240,240},new[]{236,236,236},new[]{145,156,169},new[]{0,103,177},new[]{0,80,140},new[]{0,0,0},new[]{80,80,80}}:
                mode==4?new[]{new[]{236,233,216},new[]{236,233,216},new[]{255,255,255},new[]{127,157,185},new[]{34,103,203},new[]{0,60,116},new[]{0,0,0},new[]{80,80,74}}:
                mode==3?new[]{new[]{192,192,192},new[]{192,192,192},new[]{192,192,192},new[]{128,128,128},new[]{0,0,128},new[]{0,0,128},new[]{0,0,0},new[]{64,64,64}}:
                new[]{new[]{12,12,12},new[]{28,28,28},new[]{43,43,43},new[]{98,98,98},new[]{145,200,255},new[]{190,215,240},new[]{245,245,245},new[]{185,185,185}};
            var next=mode==VisualizerAppearance.Mode?VisualizerPalette():rgb.Select(c=>Color.FromArgb(c[0],c[1],c[2])).ToArray();
            if(save)Save(mode);
            bool changeFonts=ClassicAppearance.Enabled;
            UsePalette(next);Mode=mode;
            foreach(Form form in LiveForms()){
                var paused=new List<Control>();
                try{
                    // Font changes propagate into hidden pages too. Coalesce
                    // nested auto-size passes until all their children agree.
                    PauseLayout(form,paused,changeFonts||ClassicAppearance.Enabled);
                    if(ClassicAppearance.Enabled)ClassicAppearance.Prepare(form);
                    Recolor(form,old,next);
                }finally{
                    for(int i=paused.Count-1;i>=0;i--)
                        if(!paused[i].IsDisposed)paused[i].ResumeLayout(true);
                }
            }
            VisualizerAppearance.ThemeChanged();}finally{VisualizerComposition.EndThemeChange();}VisualizerComposition.RefreshAll(LiveForms());
        }
        static void PauseLayout(Control container,List<Control> paused,bool nested){
            container.SuspendLayout();
            paused.Add(container);
            if(nested)foreach(Control child in container.Controls)
                if(child.HasChildren)PauseLayout(child,paused,true);
        }
        // Classic palettes reuse black/white for both borders and text. Prefer the
        // text role when recoloring foregrounds so a live preview keeps contrast.
        static Color MapText(Color value,Color[] old,Color[] next){if(value.ToArgb()==old[8].ToArgb())return Theme.ErrorText;if(value.ToArgb()==old[6].ToArgb())return next[6];if(value.ToArgb()==old[7].ToArgb())return next[7];return Map(value,old,next);}
        static Color Map(Color value,Color[] old,Color[] next){for(int i=0;i<8;i++)if(value.ToArgb()==old[i].ToArgb())return next[i];return value;}
        public static void Style(Control control){var colors=Colors();if(ClassicAppearance.Enabled)ClassicAppearance.Prepare(control);Recolor(control,colors,colors);var form=control as Form;if(form!=null)VisualizerComposition.StyleForm(form);}
        static void Items(ToolStripItemCollection items,Color[] old,Color[] next){foreach(ToolStripItem item in items){AeroClientStyle.RestoreItem(item);item.BackColor=Map(item.BackColor,old,next);item.ForeColor=MapText(item.ForeColor,old,next);AeroClientStyle.ApplyItem(item);var drop=item as ToolStripDropDownItem;if(drop!=null)Items(drop.DropDownItems,old,next);}}
        static void DrawList(object sender,DrawItemEventArgs e){var list=(ListBox)sender;if(e.Index<0||e.Index>=list.Items.Count)return;bool selected=(e.State&DrawItemState.Selected)!=0;using(var fill=new SolidBrush(selected?Theme.Selected:list.BackColor))e.Graphics.FillRectangle(fill,e.Bounds);string text=list.GetItemText(list.Items[e.Index]);if(list.HorizontalScrollbar){int width=TextRenderer.MeasureText(e.Graphics,text,list.Font).Width+20;if(width>list.HorizontalExtent)list.HorizontalExtent=width;}var r=e.Bounds;r.X+=8;r.Width=Math.Max(1,r.Width-12);TextRenderer.DrawText(e.Graphics,text,list.Font,r,list.Enabled?(selected?Theme.SelectionText:Theme.Text):Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.NoClipping);if(selected&&list.Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(e.Bounds,-2,-2),Theme.Accent,Theme.Selected);}
        static void DrawChoice(object sender,DrawItemEventArgs e){var box=(ComboBox)sender;bool selected=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;using(var fill=new SolidBrush(selected?Theme.Selected:Mode==4||ClassicAppearance.Aero||MacAppearance.Enabled?Color.White:Theme.Panel))e.Graphics.FillRectangle(fill,e.Bounds);string text=e.Index>=0&&e.Index<box.Items.Count?box.GetItemText(box.Items[e.Index]):box.Text;var r=Rectangle.Inflate(e.Bounds,-5,0);TextRenderer.DrawText(e.Graphics,text,box.Font,r,box.Enabled?(selected?Theme.SelectionText:Theme.Text):Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}
        static void Recolor(Control control,Color[] old,Color[] next){
            AeroClientStyle.Restore(control);if(control is NativeTextPreview)control.BackColor=Color.Black;else control.BackColor=Map(control.BackColor,old,next);control.ForeColor=MapText(control.ForeColor,old,next);
            if(control.ForeColor==SystemColors.ControlText||control.ForeColor==SystemColors.WindowText)control.ForeColor=Theme.Text;
            var split=control as SplitContainer;if(split!=null){split.BackColor=Theme.Border;split.Panel1.BackColor=Theme.Panel;split.Panel2.BackColor=Theme.Panel;}
            var input=control as TextBoxBase;if(input!=null&&(input.BackColor==SystemColors.Window||input.BackColor==SystemColors.Control))input.BackColor=input.ReadOnly?Theme.Background:Theme.Raised;
            if(input!=null&&(input.Name=="RomInput"||input.Name=="PWADInput")){input.BackColor=Mode>=3&&Mode<=6||MacAppearance.Enabled?Color.White:Theme.Raised;input.ForeColor=Theme.Text;}
            var number=control as NumericUpDown;if(number!=null){number.BackColor=Theme.Raised;number.ForeColor=Theme.Text;number.BorderStyle=BorderStyle.FixedSingle;}
            var cells=control as DataGridView;if(cells!=null){cells.BackgroundColor=Theme.Background;cells.GridColor=Theme.Raised;cells.DefaultCellStyle.BackColor=Theme.Panel;cells.DefaultCellStyle.ForeColor=Theme.Text;cells.DefaultCellStyle.SelectionBackColor=Theme.Selected;cells.DefaultCellStyle.SelectionForeColor=Theme.SelectionText;cells.ColumnHeadersDefaultCellStyle.BackColor=Theme.Raised;cells.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Text;cells.RowHeadersDefaultCellStyle.BackColor=Theme.Raised;cells.RowHeadersDefaultCellStyle.ForeColor=Theme.Text;cells.EnableHeadersVisualStyles=false;}
            var list=control as ListBox;if(list!=null&&!(list is CheckedListBox)&&list.DrawMode==DrawMode.Normal){list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=Math.Max(24,list.ItemHeight);list.BorderStyle=BorderStyle.None;list.DrawItem+=DrawList;}if(list!=null&&(Mode==4||MacAppearance.Enabled))list.BackColor=Color.White;
            var box=control as ComboBox;if(box!=null&&box.DrawMode==DrawMode.Normal){box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=Math.Max(24,box.ItemHeight);box.FlatStyle=FlatStyle.Flat;box.BackColor=Theme.Panel;box.ForeColor=Theme.Text;box.DrawItem+=DrawChoice;}
            var grid=control as PropertyGrid;if(grid!=null){grid.ViewBackColor=Mode==4||MacAppearance.Enabled?Color.White:Theme.Panel;grid.ViewForeColor=Theme.Text;grid.HelpBackColor=Theme.Background;grid.HelpForeColor=Theme.Text;grid.CategoryForeColor=Theme.Text;grid.LineColor=Theme.Raised;GridSplitter(grid,Theme.Raised);
#if TOOLS_UNIX
                // The Mono PropertyGrid owns its internal text and edit controls.
                return;
#endif
            }
            var strip=control as ToolStrip;if(strip!=null)Items(strip.Items,old,next);
            ClassicAppearance.Apply(control);AeroClientStyle.Apply(control);
#if !TOOLS_UNIX
            GreenInputBorder.Apply(input);
#endif
            foreach(Control child in control.Controls)Recolor(child,old,next);var form=control as Form;if(form!=null){ToolWindowBranding.Apply(form);Track(form);ClassicAppearance.Window(form);}control.Invalidate();
        }
        public static void Initialize(bool firstRunDialog){LoadVisualizerColor();int frost;if(File.Exists(FrostSettingsPath)&&int.TryParse(File.ReadAllText(FrostSettingsPath).Trim(),out frost)&&frost>=5&&frost<=100)aeroFrostStrength=frost;clearAeroGlass=true;int mode;string preview=Environment.GetEnvironmentVariable("DOOMSNESTOOLS_THEME_PREVIEW");if(int.TryParse(preview,out mode)&&Array.IndexOf(ModeIds,mode)>=0){SetMode(mode,false);return;}
            if(File.Exists(SettingsPath)){if(int.TryParse(File.ReadAllText(SettingsPath).Trim(),out mode)&&Array.IndexOf(ModeIds,mode)>=0)SetMode(mode,false);else if(firstRunDialog)Choose(null);}
            else if(firstRunDialog)Choose(null);
        }
        public static void Choose(IWin32Window owner){
            int previous=Mode;Color previousColor=VisualizerColor;bool applied=false;
            using(var form=new Form{Text="DoomSNESTools appearance",Name="ThemeChooser",ClientSize=new Size(570,previous==11?500:280),BackColor=Theme.Panel,ForeColor=Theme.Text,Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false})
            using(var previewSession=new VisualizerComposition.ThemePreview())
            using(var colorTimer=new Timer{Interval=50}){
                var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(14),BackColor=Theme.Panel,ForeColor=Theme.Text};
                var help=new Label{Name="ThemeHelp",Text="Choose the appearance for both tools. Selecting a theme previews it immediately.",Dock=DockStyle.Top,Height=48,ForeColor=Theme.Text};
                var choice=new ComboBox{Name="ThemeChoice",Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};choice.Items.AddRange(Names);choice.SelectedIndex=Array.IndexOf(ModeIds,previous);
                var note=new Label{Name="ThemeNote",Text="Apply saves the appearance for both tools. Cancel or close this window to restore the previous appearance.",Dock=DockStyle.Bottom,Height=48,ForeColor=Theme.Muted};
                var rgbPanel=new TableLayoutPanel{Name="VisualizerRGB",Dock=DockStyle.Top,Height=200,ColumnCount=3,RowCount=4,Padding=new Padding(0,10,0,0),BackColor=Theme.Panel,Visible=previous==11};
                rgbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,52));rgbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));rgbPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,76));
                for(int row=0;row<3;row++)rgbPanel.RowStyles.Add(new RowStyle(SizeType.Absolute,38));rgbPanel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                var sliders=new TrackBar[3];var values=new NumericUpDown[3];bool updating=false;string[] channels={"Red","Green","Blue"};
                Action flushColor=delegate{colorTimer.Stop();SetVisualizerColor(Color.FromArgb((int)values[0].Value,(int)values[1].Value,(int)values[2].Value));};
                colorTimer.Tick+=delegate{flushColor();};
                int[] initial={VisualizerColor.R,VisualizerColor.G,VisualizerColor.B};
                for(int channel=0;channel<3;channel++){
                    int index=channel;var label=new Label{Text=channels[channel],AutoSize=true,Anchor=AnchorStyles.Left,ForeColor=Theme.Text};
                    var slider=new TrackBar{Name="Visualizer"+channels[channel],AccessibleName=channels[channel]+" 0 to 255",Minimum=0,Maximum=255,TickFrequency=32,SmallChange=1,LargeChange=16,Dock=DockStyle.Fill,Value=initial[channel]};
                    var value=new NumericUpDown{Name="Visualizer"+channels[channel]+"Value",AccessibleName=channels[channel]+" RGB value",Minimum=0,Maximum=255,Dock=DockStyle.Fill,Value=initial[channel]};sliders[channel]=slider;values[channel]=value;
                    slider.ValueChanged+=delegate{if(updating)return;updating=true;try{values[index].Value=slider.Value;}finally{updating=false;}if(!colorTimer.Enabled)colorTimer.Start();};
                    value.ValueChanged+=delegate{if(updating)return;updating=true;try{sliders[index].Value=(int)value.Value;}finally{updating=false;}if(!colorTimer.Enabled)colorTimer.Start();};
                    rgbPanel.Controls.Add(label,0,channel);rgbPanel.Controls.Add(slider,1,channel);rgbPanel.Controls.Add(value,2,channel);
                }
                var preview=new VisualizerThemePreview();rgbPanel.Controls.Add(preview,0,3);rgbPanel.SetColumnSpan(preview,3);
                var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(4),BackColor=Theme.Panel};
                var apply=Theme.Button("Apply");apply.Name="ThemeApply";apply.DialogResult=DialogResult.OK;
                var cancel=Theme.Button("Cancel");cancel.Name="ThemeCancel";cancel.DialogResult=DialogResult.Cancel;
                actions.Controls.Add(cancel);actions.Controls.Add(apply);body.Controls.Add(rgbPanel);body.Controls.Add(choice);body.Controls.Add(help);body.Controls.Add(note);form.Controls.Add(body);form.Controls.Add(actions);form.AcceptButton=apply;form.CancelButton=cancel;
                choice.SelectedIndexChanged+=delegate{if(choice.SelectedIndex<0)return;flushColor();SetMode(ModeIds[choice.SelectedIndex],false);rgbPanel.Visible=Mode==VisualizerAppearance.Mode;form.ClientSize=new Size(570,rgbPanel.Visible?500:280);};
                Style(form);
                try{if(ThemeDialogHost.Show(form,owner,LiveForms().Where(f=>f!=form).ToArray())==DialogResult.OK){flushColor();SetMode(ModeIds[choice.SelectedIndex],true);applied=true;}}
                finally{colorTimer.Stop();if(!applied){SetVisualizerColor(previousColor);SetMode(previous,false);}}
            }
        }
    }
}
