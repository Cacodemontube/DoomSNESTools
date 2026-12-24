using System;using System.Drawing;using System.Linq;using System.Collections.Generic;using System.Windows.Forms;
namespace DoomSNESed {
 public static class WeaponFrameCanvas {
  public const int Width=320,Height=256;
  static int[] Map(Rom rom,NativeGraphic asset,int frame,out int[] palettes,WeaponCutData cut=null){
   int[] map=Enumerable.Repeat(-1,Width*Height).ToArray();palettes=new int[map.Length];
   foreach(var cell in WeaponTiles.Frame(rom.Bytes,asset.Screen-11,frame,cut))for(int y=0;y<8;y++)for(int x=0;x<8;x++){
    int sx=cell.X+x,sy=cell.Y+y;Bin.Require(sx>=0&&sx<Width&&sy>=0&&sy<Height,"Weapon image extends outside the CUT canvas.");
    int tx=cell.FlipX?7-x:x,ty=cell.FlipY?7-y:y,p=(cell.Tile/(asset.Width/8)*8+ty)*asset.Width+cell.Tile%(asset.Width/8)*8+tx;
    Bin.Require(p>=0&&p<asset.Width*(cut!=null&&cut.TileCount>0?((cut.TileCount+15)/16)*8:asset.Height),"Weapon image references a missing master tile.");map[sy*Width+sx]=p;palettes[sy*Width+sx]=cell.Palette;
   }return map;
  }
  public static Bitmap Render(Rom rom,NativeGraphic asset,int frame,GraphicReplacement staged){
   int[] palettes;var map=Map(rom,asset,frame,out palettes,staged==null?null:staged.WeaponCut);byte[] pixels=staged==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,asset.Screen),asset.Width,asset.Height):staged.Pixels;var image=new Bitmap(Width,Height);
   for(int p=0;p<map.Length;p++)if(map[p]>=0&&pixels[map[p]]!=0)image.SetPixel(p%Width,p/Width,AssetPreview.Palette(rom,palettes[p]+pixels[map[p]]));return image;
  }
  public static GraphicReplacement Import(Rom rom,NativeGraphic asset,int frame,GraphicReplacement staged,Bitmap image){
   Bin.Require(image.Width==Width&&image.Height==Height,"Weapon frames require exactly320 x256pixels. Use transparency or a flat background matching the top-left pixel.");
   int[] palettes;int[] map=Map(rom,asset,frame,out palettes,staged==null?null:staged.WeaponCut);byte[] original=staged==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,asset.Screen),asset.Width,asset.Height):staged.Pixels;var pixels=(byte[])original.Clone();var chosen=new Dictionary<int,int>();Color background=image.GetPixel(0,0);
   for(int p=0;p<map.Length;p++){
    Color color=image.GetPixel(p%Width,p/Width);if(background.A>=128&&color.ToArgb()==background.ToArgb())color=Color.Transparent;if(map[p]<0){Bin.Require(color.A<128,"Artwork extends outside this image's native tile footprint at("+(p%Width)+","+(p/Width)+"). The current frame editor preserves shared native tile layout; it cannot silently crop or add tiles.");continue;}
    int index=0;if(color.A>=128){index=Math.Max(1,(int)original[map[p]]);int preferred=index,best=int.MaxValue;for(int k=0;k<15;k++){int candidate=k==0?preferred:k<preferred?k:k+1;Color q=AssetPreview.Palette(rom,palettes[p]+candidate);int d=(color.R-q.R)*(color.R-q.R)+(color.G-q.G)*(color.G-q.G)+(color.B-q.B)*(color.B-q.B);if(d<best){best=d;index=candidate;}}}
    int previous;Bin.Require(!chosen.TryGetValue(map[p],out previous)||previous==index,"Two visible copies of a shared weapon tile disagree. Edit both copies consistently or use the master tile atlas.");chosen[map[p]]=index;pixels[map[p]]=(byte)index;
   }return new GraphicReplacement{Screen=asset.Screen,Id=asset.Id,Width=asset.Width,Height=staged==null?asset.Height:staged.Height,Pixels=pixels,WeaponCut=staged==null?null:staged.WeaponCut};
  }
 }
 public sealed class WeaponFrameWindow:Form {
  public WeaponFrameWindow(Rom rom,NativeGraphic asset,Func<GraphicReplacement> current,Action<GraphicReplacement> stage,Action<string> protect){
   Text=asset.Name+" — CUT frame 320 x 256";Width=850;Height=690;BackColor=Theme.Panel;ForeColor=Theme.Text;
   var preview=new NativeTextPreview{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(70,70,70)};var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44};var frames=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=160};for(int f=0;f<WeaponTiles.FrameCount(asset.Screen-11);f++)frames.Items.Add("Native image "+(f+1));top.Controls.Add(frames);
   var export=Theme.Button("Export 320 x 256 PNG...");var import=Theme.Button("Import 320 x 256 image...");top.Controls.Add(export);top.Controls.Add(import);var recut=new CheckBox{Text="Recut tile layout",Checked=true,AutoSize=true,ForeColor=Theme.Text};top.Controls.Add(recut);var note=new Label{Dock=DockStyle.Bottom,Height=100,Text="Transparent320 x256 canvas, original CUT origin(128,128). Import converts pixels back to native SNES4bpp tiles. Tiles and palettes are shared by other animation images. Opaque images use their top-left color as transparency. Recut rebuilds tile positions within native tile/OAM/stream budgets and preserves other images. Turn it off to preserve the existing footprint. Limits:224 unique8x8tiles,96sprites per combined frame,128character bytes and704OAM bytes. Analyze measures the net ROM cost.",Padding=new Padding(8)};
   Action show=delegate{var old=preview.Image;preview.Image=WeaponFrameCanvas.Render(rom,asset,frames.SelectedIndex,current());if(old!=null)old.Dispose();};frames.SelectedIndexChanged+=delegate{try{show();}catch(Exception e){MessageBox.Show(this,e.Message,Text);}};
   export.Click+=delegate{using(var dialog=new SaveFileDialog{Filter="PNG / BMP|*.png;*.bmp",FileName="weapon-image-"+(frames.SelectedIndex+1)+".png"})if(dialog.ShowDialog(this)==DialogResult.OK)try{protect(dialog.FileName);preview.Image.Save(dialog.FileName,System.Drawing.Imaging.ImageFormat.Png);}catch(Exception e){MessageBox.Show(this,e.Message,Text);}};
   import.Click+=delegate{using(var dialog=new OpenFileDialog{Filter="PNG / BMP|*.png;*.bmp"})if(dialog.ShowDialog(this)==DialogResult.OK)try{using(var image=new Bitmap(dialog.FileName))stage(recut.Checked?WeaponRecut.Import(rom,asset,frames.SelectedIndex,current(),image):WeaponFrameCanvas.Import(rom,asset,frames.SelectedIndex,current(),image));show();}catch(Exception e){MessageBox.Show(this,e.Message,Text);}};
   Controls.Add(preview);Controls.Add(top);Controls.Add(note);frames.SelectedIndex=0;FormClosed+=delegate{if(preview.Image!=null)preview.Image.Dispose();};
  }
 }
}
