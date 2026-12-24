using System;using System.Collections.Generic;using System.ComponentModel;using System.Drawing;using System.Linq;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace DoomSNESed {
 internal static class AeroClientStyle {
  sealed class State {internal bool Back,Fore;internal Color OriginalBack,AppliedBack,OriginalFore,AppliedFore;internal readonly Dictionary<string,Color[]> Extra=new Dictionary<string,Color[]>();}
  static readonly ConditionalWeakTable<Control,State> States=new ConditionalWeakTable<Control,State>();
  static readonly ConditionalWeakTable<ToolStripItem,State> ItemStates=new ConditionalWeakTable<ToolStripItem,State>();
  static double Channel(byte c){double v=c/255.0;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}
  static readonly double[] light=Enumerable.Range(0,256).Select(v=>Channel((byte)v)).ToArray();
  static double Light(Color c){return .2126*light[c.R]+.7152*light[c.G]+.0722*light[c.B];}
  static double Contrast(Color a,Color b){double x=Light(a),y=Light(b);return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);}
  internal static Color Readable(Color ink,Color background){
   if(Contrast(ink,background)>=4.5)return ink;
   // Compare both extremes. Mid-tone selection colors often need dark ink.
   Color target=Contrast(Color.Black,background)>=Contrast(Color.White,background)?Color.Black:Color.White;
   for(int step=1;step<=20;step++){
    Color next=Theme.Blend(ink,target,step/20f);
    if(Contrast(next,background)>=4.5)return next;
   }
   return target;
  }
  static bool Caption(Control c){for(;c!=null;c=c.Parent)if(c is ClassicCaption)return true;return false;}
  static Color Background(Control c){if(c==null)return Theme.Panel;Color own=c.BackColor;if(own.A==255)return own;Color parent=Background(c.Parent);return own.A==0?parent:Theme.Blend(parent,own,own.A/255f);}
  static bool Surface(Color c){return c==Color.White||c==SystemColors.Window||c==SystemColors.Control||c.ToArgb()==Theme.Background.ToArgb()||c.ToArgb()==Theme.Panel.ToArgb()||c.ToArgb()==Theme.Raised.ToArgb();}
  internal static void Restore(Control c){State state;if(!States.TryGetValue(c,out state))return;bool back=state.Back,fore=state.Fore;state.Back=state.Fore=false;var extra=state.Extra.ToArray();state.Extra.Clear();if(back&&c.BackColor==state.AppliedBack)c.BackColor=state.OriginalBack;if(fore&&c.ForeColor==state.AppliedFore)c.ForeColor=state.OriginalFore;foreach(var entry in extra){var property=TypeDescriptor.GetProperties(c)[entry.Key];if(property!=null&&property.PropertyType==typeof(Color)&&(Color)property.GetValue(c)==entry.Value[1])property.SetValue(c,entry.Value[0]);}}
  static void Back(Control c,Color value){if(c.BackColor==value)return;var state=States.GetValue(c,key=>new State());state.Back=true;state.OriginalBack=c.BackColor;state.AppliedBack=value;c.BackColor=value;}
  static void Fore(Control c,Color value){if(c.ForeColor==value)return;var state=States.GetValue(c,key=>new State());state.Fore=true;state.OriginalFore=c.ForeColor;state.AppliedFore=value;c.ForeColor=value;}
  static void Extra(Control c,string name,Color value){var property=TypeDescriptor.GetProperties(c)[name];if(property==null||property.IsReadOnly||property.PropertyType!=typeof(Color))return;Color current=(Color)property.GetValue(c);if(current==value)return;States.GetValue(c,key=>new State()).Extra[name]=new[]{current,value};property.SetValue(c,value);}
  internal static void Apply(Control c){
   if(Caption(c))return;
   if(ClassicAppearance.Aero){
   if(c is CombatPreview)foreach(Control child in c.Controls)if(child is FlowLayoutPanel){child.BackColor=Theme.Panel;child.ForeColor=Theme.Text;foreach(Control field in child.Controls)if(field is Label||field is CheckBox||field is RadioButton){field.BackColor=Theme.Panel;field.ForeColor=Theme.Text;}}
   var input=c as TextBoxBase;if(input!=null&&Surface(input.BackColor))Back(c,input.ReadOnly?Theme.Panel:Color.White);
   if((c is ComboBox||c is ListBox||c is TreeView||c is NumericUpDown)&&Surface(c.BackColor))Back(c,Color.White);
   var grid=c as PropertyGrid;if(grid!=null){grid.ViewBackColor=Color.White;grid.ViewForeColor=Theme.Text;grid.LineColor=Color.FromArgb(224,227,231);ThemePreferences.GridSplitter(grid,Theme.Panel);Extra(grid,"SelectedItemWithFocusBackColor",Theme.Selected);Extra(grid,"SelectedItemWithFocusForeColor",Theme.SelectionText);Extra(grid,"CommandsBackColor",Theme.Panel);Extra(grid,"CommandsForeColor",Theme.Text);Extra(grid,"CommandsBorderColor",Theme.Border);Extra(grid,"HelpBorderColor",Theme.Border);Extra(grid,"DisabledItemForeColor",Color.FromArgb(109,109,109));}
   var cells=c as DataGridView;if(cells!=null){cells.DefaultCellStyle.BackColor=Color.White;cells.DefaultCellStyle.ForeColor=Theme.Text;cells.DefaultCellStyle.SelectionBackColor=Theme.Selected;cells.DefaultCellStyle.SelectionForeColor=Theme.SelectionText;cells.GridColor=Color.FromArgb(214,218,223);}
   }
   // The foreground correction applies to every palette. Restore() records the
   // original role before a later theme switch, including custom status colors.
   bool imageOverlay=c.BackColor.A==0&&c.Parent!=null&&(c.Parent is PictureBox||c.Parent.BackgroundImage!=null);
   if(!imageOverlay&&(c is Label||c is ButtonBase||c is TextBoxBase||c is ListControl||c is TreeView||c is NumericUpDown))Fore(c,Readable(c.ForeColor,Background(c)));
  }
  internal static void RestoreItem(ToolStripItem item){State state;if(ItemStates.TryGetValue(item,out state)&&state.Fore){if(item.ForeColor==state.AppliedFore)item.ForeColor=state.OriginalFore;state.Fore=false;}}
  internal static void ApplyItem(ToolStripItem item){Color back=item.BackColor.A==255?item.BackColor:item.Owner==null?Theme.Panel:Background(item.Owner),next=Readable(item.ForeColor,back);if(next==item.ForeColor)return;var state=ItemStates.GetValue(item,key=>new State());state.Fore=true;state.OriginalFore=item.ForeColor;state.AppliedFore=next;item.ForeColor=next;}
 }
}
