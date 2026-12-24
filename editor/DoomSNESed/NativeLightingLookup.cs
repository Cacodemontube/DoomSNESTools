using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace DoomSNESed {
 // rlcolour.a: 33 colour maps plus the duplicated final map. Native drawing
 // routines select an indexed colour; this changes neither palettes nor code.
 public static class NativeLightingLookup {
  public const int Address=0x1cde00,Rows=34,Columns=256;const string Prefix="lighting.lookup.";
  public static bool Resolve(string key){int n;return key!=null&&key.StartsWith(Prefix,StringComparison.Ordinal)&&int.TryParse(key.Substring(Prefix.Length),out n)&&n>=0&&n<Rows*Columns&&key==Prefix+n;}
  public static void Validate(byte[] b){EnvironmentEngine.VerifyClock(b);Bin.Require(b.Length>=Address+Rows*Columns,"Incomplete native lighting lookup.");foreach(int p in new[]{0x4d44,0x514a,0x5456})Bin.Require(Bin.Matches(b,p,new byte[]{0xa1,0xde,0x51}),"This engine variant uses a different address for its lighting lookup.");PaletteEffectSettings.Verify(b);}
  public static int Get(EngineSettings s,byte[] b,int row,int column){Bin.Require(row>=0&&row<Rows&&column>=0&&column<Columns,"Choose a native lookup row and colour.");int value;return s!=null&&s.Values!=null&&s.Values.TryGetValue(Prefix+(row*Columns+column),out value)?Checked(value):b[Address+row*Columns+column];}
  static int Checked(int value){Bin.Require(value>=0&&value<=255,"Choose a destination color from 0 to 255.");return value;}
  public static void Set(EngineSettings s,byte[] b,int row,int column,int value){Get(s,b,row,column);Checked(value);if(s.Values==null)s.Values=new Dictionary<string,int>();string key=Prefix+(row*Columns+column);if(value==b[Address+row*Columns+column])s.Values.Remove(key);else s.Values[key]=value;}
  public static byte[] Table(EngineSettings s,byte[] b){Validate(b);return Enumerable.Range(0,Rows*Columns).Select(n=>(byte)Get(s,b,n/Columns,n%Columns)).ToArray();}
  public static void Preset(EngineSettings s,byte[] b,int preset){Validate(b);Bin.Require(preset>=0&&preset<=3,"Unknown lookup preset.");for(int r=0;r<32;r++)for(int c=0;c<Columns;c++){int source=preset==2?Math.Min(31,r*5/4):preset==3?r*3/4:r;Set(s,b,r,c,preset==1?c:b[Address+source*Columns+c]);}}
  public static void Apply(Rom rom,byte[] target){if(rom.Project.Engine.Values==null||!rom.Project.Engine.Values.Keys.Any(Resolve))return;Validate(rom.Bytes);foreach(var v in rom.Project.Engine.Values.Where(v=>Resolve(v.Key))){int p=Address+int.Parse(v.Key.Substring(Prefix.Length));byte next=(byte)Checked(v.Value);if(target[p]!=next){target[p]=next;rom.Budget.EnginePatched++;}}}
  public sealed class FileData {public string Format="DoomSNESTools native lighting lookup v1";public int[] Colours;}
  public static void Export(EngineSettings s,byte[] b,string path){File.WriteAllText(path,new JavaScriptSerializer().Serialize(new FileData{Colours=Table(s,b).Select(v=>(int)v).ToArray()}));}
  public static void Import(EngineSettings s,byte[] b,string path){Validate(b);var data=new JavaScriptSerializer().Deserialize<FileData>(File.ReadAllText(path));Bin.Require(data!=null&&data.Format=="DoomSNESTools native lighting lookup v1"&&data.Colours!=null&&data.Colours.Length==Rows*Columns,"Not a native lighting lookup preset.");foreach(int v in data.Colours)Checked(v);for(int n=0;n<data.Colours.Length;n++)Set(s,b,n/Columns,n%Columns,data.Colours[n]);}
 }
 internal sealed class NativeLightingLookupDialog : Form {
    internal readonly NativeLightingLookupEditor Editor;
    internal NativeLightingLookupDialog(EngineSettings settings, Rom rom, IList<GraphicReplacement> graphics) {
        Text = "Native lighting and shading lookup";
        Size = new Size(960, 715);
        MinimumSize = new Size(690, 445);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10);
        BackColor = Theme.Panel;
        ForeColor = Theme.Text;
        ToolWindowBranding.Apply(this);
        Editor = new NativeLightingLookupEditor();
        Controls.Add(Editor);
        Editor.Bind(settings, rom, graphics);
        ThemePreferences.Style(this);
    }
 }

 // The Engine page and its enlarged window share the same staged settings.
 // The 16 x 16 grid is one painted control, so changing a row never creates
 // 256 windows or asks the visualizer to rebuild its layout per cell.
 internal sealed class NativeLightingLookupEditor : UserControl {
    readonly ComboBox row = Choice("LightingRow", "Darkness or special row");
    readonly ComboBox asset = Choice("LightingAsset", "Wall or sprite for the preview");
    readonly ComboBox presets = Choice("LightingPresets", "Shadow preset");
    readonly LookupSwatches swatches = new LookupSwatches();
    readonly LookupArtwork art = new LookupArtwork();
    readonly NumericUpDown target = new NumericUpDown { Name="LightingDestination", Minimum=0, Maximum=255,
        AccessibleName="Destination palette index", TextAlign=HorizontalAlignment.Center };
    readonly LookupMapping sourceLabel = new LookupMapping { Name="LightingSource" };
    readonly Label message = new Label { Name="LightingMessage", TextAlign=ContentAlignment.MiddleCenter,
        BackColor=Theme.Panel, ForeColor=Theme.Text, Padding=new Padding(16), Dock=DockStyle.Fill, Visible=false };
    readonly Label help = new Label { ForeColor=Theme.Muted, TextAlign=ContentAlignment.MiddleLeft,
        Text="Pick a cell or a pixel, then change its destination color." };
    readonly Button reset = Command("Reset cell", "ResetLightingCell");
    readonly Button apply = Command("Apply preset", "ApplyLightingPreset");
    readonly Button open = Command("Open...", "OpenLightingPreset");
    readonly Button save = Command("Save...", "SaveLightingPreset");
    readonly Panel body = new Panel { BackColor=Theme.Panel };
    readonly ToolTip tips = new ToolTip();
    EngineSettings settings;
    Rom rom;
    IList<GraphicReplacement> graphics;
    bool binding;
    internal event Action Changed;

    static ComboBox Choice(string name, string label) {
        return new ComboBox { Name=name, AccessibleName=label, DropDownStyle=ComboBoxStyle.DropDownList,
            IntegralHeight=false, DropDownHeight=330 };
    }
    static Button Command(string text, string name) {
        var b=Theme.Button(text);
        b.Name=name;
        b.AutoSize=false;
        b.Padding=Padding.Empty;
        return b;
    }
    internal NativeLightingLookupEditor() {
        Name="NativeLightingEditor";
        Dock=DockStyle.Fill;
        BackColor=Theme.Panel;
        ForeColor=Theme.Text;
        AutoScroll=true;
        body.Controls.AddRange(new Control[]{row,asset,swatches,art,sourceLabel,target,reset,presets,apply,open,save,help});
        Controls.Add(body);
        Controls.Add(message);
        message.BringToFront();
        for(int i=0;i<32;i++)row.Items.Add("Darkness row "+i+(i==0?"  (brightest)":i==31?"  (darkest)":""));
        row.Items.Add("Invulnerability");
        row.Items.Add("Final duplicated row");
        row.SelectedIndex=12;
        asset.FormattingEnabled=true;
        asset.Format+=delegate(object sender,ListControlConvertEventArgs e) {
            var a=e.ListItem as NativeGraphic;
            if(a==null)return;
            var change=Replacement(a);
            var effective=GraphicsAssets.Effective(a,change);
            e.Value=(a.Sprite?"Sprite ":"Wall ")+a.Id+"     "+effective.Width+" x "+effective.Height+" px"+(change==null?"":"   (staged)");
        };
        presets.Items.AddRange(new object[]{"Loaded ROM shadows","Full bright","Stronger shadows","Softer shadows"});
        presets.SelectedIndex=0;
        tips.SetToolTip(presets,"Presets affect rows 0 to 31. Both special rows stay unchanged.");
        tips.SetToolTip(open,"Open all 34 rows from a lighting preset.");
        tips.SetToolTip(save,"Save all 34 rows in a JSON preset.");
        tips.SetToolTip(reset,"Restore this cell from the loaded ROM.");
        tips.SetToolTip(swatches,"Choose a source color with the mouse or arrow keys. Press Enter to edit its destination.");
        tips.SetToolTip(art,"Click either image to select that pixel's source color.");
        tips.SetToolTip(target,"Set the destination palette index from 0 to 255. Changes are staged in this project.");
        swatches.Selected+=SelectColor;
        swatches.Edit+=delegate {target.Focus();target.Select(0,target.Text.Length);};
        art.Picked+=delegate(int index) {swatches.SelectIndex(index);swatches.Focus();};
        row.SelectedIndexChanged+=delegate {if(!binding)RefreshRow();};
        asset.SelectedIndexChanged+=delegate {if(!binding)LoadArtwork();};
        target.ValueChanged+=delegate {if(!binding)SetDestination((int)target.Value);};
        reset.Click+=delegate {SetDestination(NativeLightingLookup.Get(null,rom.Bytes,row.SelectedIndex,swatches.Index));};
        apply.Click+=delegate {NativeLightingLookup.Preset(settings,rom.Bytes,presets.SelectedIndex);Stage();};
        open.Click+=delegate {FilePreset(false);};
        save.Click+=delegate {FilePreset(true);};
        body.Resize+=delegate {ArrangeBody();};
        Resize+=delegate {FitBody();};
        FontChanged+=delegate {FitBody();};
        FitBody();
    }
    void FitBody() {
        int line=Math.Max(34,Font.Height+15);
        body.Size=new Size(Math.Max(532,ClientSize.Width),Math.Max(2*line+16*7+18,ClientSize.Height));
        ArrangeBody();
    }
    void ArrangeBody() {
        int w=body.ClientSize.Width, h=body.ClientSize.Height, line=Math.Max(34,Font.Height+15);
        int pad=h<265?6:8;
        int right=Math.Max(268,(w-pad*3)/2), left=w-right-3*pad, x=pad*2+left;
        int bottom=h-line-pad;
        row.SetBounds(pad,pad,left,line);
        asset.SetBounds(x,pad,right,line);
        swatches.SetBounds(pad,pad+line,left,bottom-line-pad*2);
        int valueWidth=Math.Max(62,target.PreferredSize.Width), resetWidth=Math.Max(86,TextRenderer.MeasureText(reset.Text,reset.Font).Width+14);
        int editY=bottom-line-6;
        int cellWidth=Math.Min(155,right-valueWidth-resetWidth-10);
        sourceLabel.SetBounds(x+Math.Max(0,(right-cellWidth-valueWidth-resetWidth-10)/2),editY,cellWidth,line);
        target.SetBounds(sourceLabel.Right+4,editY+(line-target.Height)/2,valueWidth,line);
        reset.SetBounds(target.Right+6,editY,resetWidth,line-2);
        art.SetBounds(x,pad+line,right,editY-line-pad-5);
        int applyWidth=Math.Max(107,TextRenderer.MeasureText(apply.Text,apply.Font).Width+20);
        int fileWidth=Math.Max(78,Math.Max(TextRenderer.MeasureText(open.Text,open.Font).Width,TextRenderer.MeasureText(save.Text,save.Font).Width)+18);
        int field=Math.Min(215,w-5*pad-applyWidth-2*fileWidth);
        presets.SetBounds(pad,bottom+(line-presets.Height)/2,field,line);
        apply.SetBounds(presets.Right+pad,bottom,applyWidth,line);
        open.SetBounds(apply.Right+pad,bottom,fileWidth,line);
        save.SetBounds(open.Right+pad,bottom,fileWidth,line);
        int remainder=w-save.Right-3*pad;
        help.Visible=remainder>=TextRenderer.MeasureText(help.Text,help.Font).Width;
        help.SetBounds(save.Right+2*pad,bottom,Math.Max(0,remainder),line);
    }
    internal void Unavailable(string reason) {
        settings=null;
        graphics=null;
        rom=null;
        art.ClearArtwork();
        body.Visible=false;
        message.Text=reason;
        message.Visible=true;
    }
    internal void Bind(EngineSettings s, Rom source, IList<GraphicReplacement> staged) {
        NativeLightingLookup.Validate(source.Bytes);
        bool changedSource=rom!=source;
        settings=s;
        graphics=staged;
        rom=source;
        if(changedSource){
            var choices=GraphicsAssets.World(rom.Bytes);
            binding=true;
            asset.BeginUpdate();
            try{
                asset.Items.Clear();
                asset.Items.AddRange(choices);
                asset.SelectedIndex=choices.Length>0?0:-1;
                for(int n=0;n<256;n++)swatches.Palette[n]=AssetPreview.Palette(rom,n);
            }finally{asset.EndUpdate();binding=false;}
        }
        message.Visible=false;
        body.Visible=true;
        ReadRow();
        LoadArtwork();
        if(changedSource)swatches.SelectIndex(art.FirstColor);
        SelectColor();
        FitBody();
    }
    internal void CopySelection(NativeLightingLookupEditor from) {
        binding=true;
        try{
            row.SelectedIndex=from.row.SelectedIndex;
            asset.SelectedIndex=from.asset.SelectedIndex;
            presets.SelectedIndex=from.presets.SelectedIndex;
        }finally{binding=false;}
        ReadRow();
        LoadArtwork();
        swatches.SelectIndex(from.swatches.Index);
        SelectColor();
    }
    internal void Enlarge(Form owner) {
        if(rom==null)return;
        using(var window=new NativeLightingLookupDialog(settings,rom,graphics)){
            window.Editor.CopySelection(this);
            window.Editor.Changed+=Notify;
            window.ShowDialog(owner);
            CopySelection(window.Editor);
        }
    }
    void FilePreset(bool export) {
        try{
            using(FileDialog dialog=export?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
                dialog.Filter="Lighting preset (*.json)|*.json";
                dialog.DefaultExt="json";
                if(dialog.ShowDialog(FindForm())!=DialogResult.OK)return;
                if(export)NativeLightingLookup.Export(settings,rom.Bytes,dialog.FileName);
                else {NativeLightingLookup.Import(settings,rom.Bytes,dialog.FileName);Stage();}
            }
        }catch(Exception ex){MessageBox.Show(FindForm(),ex.Message,"Lighting preset",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void Notify(){if(Changed!=null)Changed();}
    void Stage(){RefreshRow();Notify();}
    void SetDestination(int index) {
        if(rom==null||index==swatches.Values[swatches.Index])return;
        NativeLightingLookup.Set(settings,rom.Bytes,row.SelectedIndex,swatches.Index,index);
        Stage();
    }
    void ReadRow() {
        for(int n=0;n<256;n++)swatches.Values[n]=NativeLightingLookup.Get(settings,rom.Bytes,row.SelectedIndex,n);
        swatches.Invalidate();
    }
    void RefreshRow() {
        if(rom==null)return;
        ReadRow();
        SelectColor();
        art.Recolor(swatches);
    }
    void SelectColor() {
        if(rom==null)return;
        int n=swatches.Index;
        int dest=swatches.Values[n];
        binding=true;
        try{target.Value=dest;}finally{binding=false;}
        sourceLabel.ShowColors(n,swatches.Palette[n],swatches.Palette[dest]);
        reset.Enabled=dest!=NativeLightingLookup.Get(null,rom.Bytes,row.SelectedIndex,n);
        swatches.AccessibleDescription="Source "+n+", destination "+dest;
    }
    GraphicReplacement Replacement(NativeGraphic a) {
        return graphics==null?null:graphics.LastOrDefault(g=>g!=null&&g.Screen==0&&g.Sprite==a.Sprite&&g.Id==a.Id);
    }
    void LoadArtwork() {
        var a=asset.SelectedItem as NativeGraphic;
        if(a==null||rom==null){art.ClearArtwork();return;}
        try{
            var staged=Replacement(a);
            var effective=GraphicsAssets.Effective(a,staged);
            var pixels=staged==null?GraphicsAssets.Decode(rom.Bytes,a):staged.Pixels;
            art.SetArtwork(effective,pixels,swatches);
        }catch(Exception ex){art.ClearArtwork();art.Error=ex.Message;}
    }
    protected override void Dispose(bool disposing) {
        if(disposing)tips.Dispose();
        base.Dispose(disposing);
    }
 }

 internal sealed class LookupMapping : Control {
    Color source, destination;
    internal LookupMapping(){DoubleBuffered=true;ResizeRedraw=true;AccessibleRole=AccessibleRole.StaticText;}
    internal void ShowColors(int n,Color from,Color to) {
        source=from;
        destination=to;
        Text="Color "+n+" to";
        AccessibleName=Text;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        int labelWidth=TextRenderer.MeasureText(Text,Font).Width;
        int side=Math.Min(Height-8,Math.Min(23,(Width-labelWidth-10)/2));
        if(side>=10){
            var r=new Rectangle((Width-labelWidth)/2-side-4,(Height-side)/2,side,side);
            using(var border=new Pen(Theme.Muted)){
                using(var brush=new SolidBrush(source))e.Graphics.FillRectangle(brush,r);
                e.Graphics.DrawRectangle(border,r);
                r.X=(Width+labelWidth)/2+4;
                using(var brush=new SolidBrush(destination))e.Graphics.FillRectangle(brush,r);
                e.Graphics.DrawRectangle(border,r);
            }
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Theme.Text,TextFormatFlags.HorizontalCenter|
            TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
    }
 }

 internal sealed class LookupSwatches : Control {
    internal readonly int[] Values=new int[256];
    internal readonly Color[] Palette=new Color[256];
    internal int Index { get; private set; }
    internal event Action Selected, Edit;
    internal LookupSwatches() {
        Name="LightingColors";
        AccessibleName="Lighting lookup colors";
        AccessibleRole=AccessibleRole.Table;
        TabStop=true;
        Cursor=Cursors.Hand;
        DoubleBuffered=true;
        ResizeRedraw=true;
    }
    internal void SelectIndex(int index) {
        Index=Math.Max(0,Math.Min(255,index));
        Invalidate();
        if(Selected!=null)Selected();
    }
    protected override bool IsInputKey(Keys key) {
        switch(key&Keys.KeyCode) {
            case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
            case Keys.Home: case Keys.End: case Keys.Enter:return true;
        }
        return base.IsInputKey(key);
    }
    protected override void OnKeyDown(KeyEventArgs e) {
        base.OnKeyDown(e);
        int n=Index;
        switch(e.KeyCode){
            case Keys.Left:n--;break;
            case Keys.Right:n++;break;
            case Keys.Up:if(n>=16)n-=16;break;
            case Keys.Down:if(n<240)n+=16;break;
            case Keys.Home:n=0;break;
            case Keys.End:n=255;break;
            case Keys.Enter:if(Edit!=null)Edit();break;
            default:return;
        }
        if(n!=Index)SelectIndex(n);
        e.Handled=e.SuppressKeyPress=true;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left||!ClientRectangle.Contains(e.Location))return;
        Focus();
        SelectIndex(((e.Y+1)*16-1)/Height*16+((e.X+1)*16-1)/Width);
    }
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Theme.Border);
        if(Width<16||Height<16)return;
        var size=TextRenderer.MeasureText("255",Font,System.Drawing.Size.Empty,TextFormatFlags.NoPadding);
        bool showNumbers=Width/16>=size.Width+3&&Height/16>=size.Height+1;
        for(int i=0;i<256;i++){
            int x=i%16,y=i/16;
            var bounds=Rectangle.FromLTRB(x*Width/16,y*Height/16,(x+1)*Width/16-1,(y+1)*Height/16-1);
            Color c=Palette[Values[i]];
            using(var fill=new SolidBrush(c))e.Graphics.FillRectangle(fill,bounds);
            if(showNumbers)TextRenderer.DrawText(e.Graphics,Values[i].ToString(),Font,bounds,
                c.R*299+c.G*587+c.B*114>=135000?Color.Black:Color.White,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
            if(i==Index){
                e.Graphics.DrawRectangle(Pens.Black,bounds);
                e.Graphics.DrawRectangle(Pens.White,Rectangle.Inflate(bounds,-1,-1));
                if(Focused)using(var pen=new Pen(Theme.Accent))e.Graphics.DrawRectangle(pen,Rectangle.Inflate(bounds,-2,-2));
            }
        }
    }
 }

 internal sealed class LookupArtwork : Control {
    internal event Action<int> Picked;
    internal string Error;
    internal int FirstColor {get; private set;}
    Bitmap picture;
    byte[] pixels;
    int w,h;
    bool sprite;
    internal LookupArtwork() {
        Name="LightingPreview";
        AccessibleName="Original and shaded artwork";
        DoubleBuffered=true;
        ResizeRedraw=true;
        Cursor=Cursors.Hand;
    }
    internal void SetArtwork(NativeGraphic a,byte[] data,LookupSwatches colors) {
        Bin.Require(data!=null&&a.Width>0&&a.Height>0&&data.Length==a.Width*a.Height,"This preview has invalid dimensions.");
        ClearArtwork();
        w=a.Width;h=a.Height;sprite=a.Sprite;pixels=data;
        var histogram=new int[256];
        foreach(byte index in data)if(!sprite||index!=0)histogram[index]++;
        FirstColor=Array.IndexOf(histogram,histogram.Max());
        Recolor(colors);
    }
    internal void ClearArtwork() {
        if(picture!=null)picture.Dispose();
        picture=null;pixels=null;Error=null;
        Invalidate();
    }
    internal void Recolor(LookupSwatches colors) {
        if(pixels==null)return;
        if(picture==null)picture=new Bitmap(w*2,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var original=new int[256];
        var shaded=new int[256];
        for(int n=sprite?1:0;n<256;n++){
            original[n]=colors.Palette[n].ToArgb();
            shaded[n]=colors.Palette[colors.Values[n]].ToArgb();
        }
        var both=new int[pixels.Length*2];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int color=pixels[y*w+x],p=2*y*w+x;
            both[p]=original[color];
            both[p+w]=shaded[color];
        }
        var bits=picture.LockBits(new Rectangle(0,0,w*2,h),System.Drawing.Imaging.ImageLockMode.WriteOnly,picture.PixelFormat);
        try{System.Runtime.InteropServices.Marshal.Copy(both,0,bits.Scan0,both.Length);}
        finally{picture.UnlockBits(bits);}
        Invalidate();
    }
    Rectangle Area(int half) {
        int caption=Font.Height+7;
        double scale=Math.Min((Width/2-8)/(double)w,(Height-caption-8)/(double)h);
        if(scale<=0)return Rectangle.Empty;
        int rw=Math.Max(1,(int)(w*scale)),rh=Math.Max(1,(int)(h*scale));
        return new Rectangle(half*Width/2+(Width/2-rw)/2,caption+(Height-caption-rh)/2,rw,rh);
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left||picture==null)return;
        var r=Area(e.X>=Width/2?1:0);
        if(!r.Contains(e.Location))return;
        // Nearest-neighbor drawing samples pixel centers, including when a
        // large texture is reduced to a very small preview.
        int x=(2*(e.X-r.Left)+1)*w/(2*r.Width),y=(2*(e.Y-r.Top)+1)*h/(2*r.Height);
        byte index=pixels[y*w+x];
        if(Picked!=null&&(!sprite||index!=0))Picked(index);
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Theme.Background);
        if(picture==null){
            TextRenderer.DrawText(e.Graphics,Error??"Choose preview artwork.",Font,ClientRectangle,Theme.Muted,
                TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
            return;
        }
        e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        for(int half=0;half<2;half++){
            var rect=Area(half);
            if(rect.IsEmpty)continue;
            e.Graphics.DrawImage(picture,rect,new Rectangle(half*w,0,w,h),GraphicsUnit.Pixel);
            TextRenderer.DrawText(e.Graphics,half==0?"Original":"Shaded",Font,
                new Rectangle(half*Width/2,2,Width/2,Font.Height+5),half==0?Theme.Text:Theme.Mint,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
        using(var line=new Pen(Theme.Border))e.Graphics.DrawLine(line,Width/2,0,Width/2,Height);
    }
    protected override void Dispose(bool disposing) {
        if(disposing&&picture!=null){picture.Dispose();picture=null;}
        base.Dispose(disposing);
    }
 }
}
