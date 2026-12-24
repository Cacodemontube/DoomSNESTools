using System;using System.Linq;using System.Collections.Generic;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class MusicPartMeterValue {
  public int Peak;public string Notes="";
  public override string ToString(){return Peak==0?"":Notes+" "+Math.Round(Peak*100.0/127)+"%";}
 }
 public static class MusicPartMeters {
  public static MusicPartMeterValue Read(IEnumerable<MusicNote> notes,double seconds,MusicSettings settings){var result=new MusicPartMeterValue();var names=new List<string>();foreach(var note in notes)if(note.Start<=seconds&&note.End>seconds&&(settings==null||!MusicBank.Muted(settings,note))){result.Peak=Math.Max(result.Peak,note.Velocity);string name=new[]{"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"}[note.Key%12]+(note.Key/12-1);if(names.Count<3&&!names.Contains(name))names.Add(name);}result.Notes=string.Join(" ",names);return result;}
  public static void Paint(DataGridViewCellPaintingEventArgs e,MusicPartMeterValue value){e.PaintBackground(e.ClipBounds,true);var box=Rectangle.Inflate(e.CellBounds,-4,-4);using(var background=new SolidBrush(Theme.Raised))e.Graphics.FillRectangle(background,box);if(value!=null&&value.Peak>0){var fill=box;fill.Width=(int)(fill.Width*Math.Min(127,value.Peak)/127.0);using(var brush=new SolidBrush(value.Peak>=118?Color.DarkOrange:Color.SeaGreen))e.Graphics.FillRectangle(brush,fill);TextRenderer.DrawText(e.Graphics,value.ToString(),e.CellStyle.Font??SystemFonts.DefaultFont,box,Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}e.Paint(e.ClipBounds,DataGridViewPaintParts.Border);e.Handled=true;}
 }
}
