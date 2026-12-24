using System;using System.IO;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  void ExportDoomWad(){try{Bin.Require(File.Exists(romPath.Text),"Choose a Doom SNES ROM first.");var source=DoomWadExportInput.Open(romPath.Text,resources);var snapshot=graphicChanges.Select(g=>new GraphicReplacement{Id=g.Id,Sprite=g.Sprite,Screen=g.Screen,Width=g.Width,Height=g.Height,Pixels=g.Pixels==null?null:(byte[])g.Pixels.Clone()}).ToList();using(var window=new DoomWadExportWindow(source,snapshot))window.ShowDialog(this);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Doom 1 PWAD export",MessageBoxButtons.OK,MessageBoxIcon.Information);}}
 }
}
