using System;using System.ComponentModel;using System.Drawing;using System.Drawing.Design;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class WeaponCycleOrderConverter:TypeConverter {
  public override bool CanConvertTo(ITypeDescriptorContext context,Type type){return type==typeof(string)||base.CanConvertTo(context,type);}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type type){if(type==typeof(string)&&value is int)return string.Join(" > ",WeaponCycleOrder.Decode((int)value).Select(i=>WeaponEngine.Weapons[i].Name));return base.ConvertTo(context,culture,value,type);}
 }
 public sealed class WeaponCycleOrderDialog:Form {
  readonly ListBox list=new ListBox{Name="WeaponOrderList",Dock=DockStyle.Fill,BackColor=Theme.Background,ForeColor=Theme.Text,IntegralHeight=false,AllowDrop=true,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=30};
  readonly Button up=Theme.Button("Move up"),down=Theme.Button("Move down");
  readonly NumericUpDown position=new NumericUpDown{Name="WeaponOrderPosition",Minimum=1,Maximum=8,Width=110};
  bool updating;System.Drawing.Point dragStart;int dragIndex=-1;
  public int[] SelectedOrder{get{return list.Items.Cast<WeaponDefinition>().Select(w=>w.Index).ToArray();}}
  public WeaponCycleOrderDialog(int[] order,int[] loaded):this(order,loaded,WeaponEngine.Weapons){}
  public WeaponCycleOrderDialog(int[] order,int[] loaded,WeaponDefinition[] available){
   Bin.Require(available!=null&&available.Length>=8&&available.Length<=10&&available.Select(w=>w.Index).Distinct().Count()==available.Length,"Choose each available weapon once.");position.Maximum=available.Length;
   list.DrawItem+=delegate(object sender,DrawItemEventArgs e){if(e.Index<0)return;e.DrawBackground();var weapon=(WeaponDefinition)list.Items[e.Index];TextRenderer.DrawText(e.Graphics,(e.Index+1)+".  "+weapon.Name,list.Font,new Rectangle(e.Bounds.X+8,e.Bounds.Y,e.Bounds.Width-12,e.Bounds.Height),e.ForeColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);e.DrawFocusRectangle();};
   Text="Weapon cycle order";Name="WeaponCycleOrderDialog";StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(560,480);MinimumSize=new Size(480,420);BackColor=Theme.Panel;ForeColor=Theme.Text;ShowInTaskbar=false;MinimizeBox=false;MaximizeBox=false;
   var caption=new Label{Dock=DockStyle.Top,Height=72,Padding=new Padding(10),Text="Drag a weapon to its new position, or select it and enter its position number. The order loops; unowned weapons are skipped. Fist anchors position 1 and remains the fallback."};
   var actions=new FlowLayoutPanel{Dock=DockStyle.Right,Width=145,Padding=new Padding(8),FlowDirection=FlowDirection.TopDown};up.Name="WeaponOrderUp";down.Name="WeaponOrderDown";actions.Controls.Add(up);actions.Controls.Add(down);
   actions.Controls.Add(new Label{Text="Position",AutoSize=true,Margin=new Padding(3,14,3,3)});actions.Controls.Add(position);
   var presets=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,Padding=new Padding(8)};var standard=Theme.Button("Standard order");standard.Name="WeaponOrderStandard";standard.Width=145;var original=Theme.Button("Loaded ROM order");original.Name="WeaponOrderLoaded";original.Width=160;presets.Controls.Add(standard);presets.Controls.Add(original);
   var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,Padding=new Padding(8),FlowDirection=FlowDirection.RightToLeft};var cancel=Theme.Button("Cancel");cancel.Name="WeaponOrderCancel";cancel.DialogResult=DialogResult.Cancel;var ok=Theme.Button("OK");ok.Name="WeaponOrderOK";ok.DialogResult=DialogResult.OK;footer.Controls.Add(cancel);footer.Controls.Add(ok);AcceptButton=ok;CancelButton=cancel;
   Controls.Add(list);Controls.Add(actions);Controls.Add(presets);Controls.Add(footer);Controls.Add(caption);
   Action<int[]> load=items=>{list.Items.Clear();Bin.Require(items!=null&&items.Length==available.Length&&items.Distinct().Count()==items.Length&&items.All(id=>available.Any(w=>w.Index==id)),"Include every available weapon in the order.");int fist=Array.IndexOf(items,0);Bin.Require(fist>=0,"Fist is required as the fallback.");foreach(int id in items.Skip(fist).Concat(items.Take(fist)))list.Items.Add(available.Single(w=>w.Index==id));list.SelectedIndex=0;};
   Action<int> moveTo=next=>{int at=list.SelectedIndex;if(at<=0||next<=0||next>=list.Items.Count||next==at)return;updating=true;try{object item=list.Items[at];list.Items.RemoveAt(at);list.Items.Insert(next,item);list.SelectedIndex=next;}finally{updating=false;}position.Value=next+1;up.Enabled=next>1;down.Enabled=next<list.Items.Count-1;list.Invalidate();};
   up.Click+=delegate{moveTo(list.SelectedIndex-1);};down.Click+=delegate{moveTo(list.SelectedIndex+1);};
   list.SelectedIndexChanged+=delegate{if(updating)return;int at=list.SelectedIndex;up.Enabled=at>1;down.Enabled=at>0&&at<list.Items.Count-1;position.Enabled=at>0;updating=true;try{position.Minimum=1;position.Value=Math.Max(1,at+1);position.Minimum=at>0?2:1;}finally{updating=false;}};
   position.ValueChanged+=delegate{if(!updating)moveTo((int)position.Value-1);};
   list.MouseDown+=delegate(object sender,MouseEventArgs e){dragStart=e.Location;dragIndex=e.Button==MouseButtons.Left?list.IndexFromPoint(e.Location):-1;};
   list.MouseMove+=delegate(object sender,MouseEventArgs e){if(e.Button!=MouseButtons.Left||dragIndex<=0)return;Size size=SystemInformation.DragSize;if(Math.Abs(e.X-dragStart.X)<size.Width/2&&Math.Abs(e.Y-dragStart.Y)<size.Height/2)return;var item=(WeaponDefinition)list.Items[dragIndex];dragIndex=-1;list.DoDragDrop(item,DragDropEffects.Move);};
   list.DragOver+=delegate(object sender,DragEventArgs e){var item=e.Data.GetData(typeof(WeaponDefinition)) as WeaponDefinition;int at=list.IndexFromPoint(list.PointToClient(new System.Drawing.Point(e.X,e.Y)));e.Effect=item!=null&&list.Items.Contains(item)&&item.Index!=0&&at>0?DragDropEffects.Move:DragDropEffects.None;};
   list.DragDrop+=delegate(object sender,DragEventArgs e){var item=e.Data.GetData(typeof(WeaponDefinition)) as WeaponDefinition;int at=list.IndexFromPoint(list.PointToClient(new System.Drawing.Point(e.X,e.Y)));if(item==null||!list.Items.Contains(item)||item.Index==0||at<=0)return;list.SelectedItem=item;moveTo(at);};
   standard.Click+=delegate{load(available.OrderBy(w=>w.Index).Select(w=>w.Index).ToArray());};original.Click+=delegate{load(loaded);};load(order);ToolWindowBranding.Apply(this);
  }
 }
 // The main Engine page and additional-weapon tab host WeaponOrderTiles.
 // Keep the property-editor type for compatibility without exposing a popup.
 public sealed class WeaponCycleOrderEditor:UITypeEditor {
  public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context){return UITypeEditorEditStyle.None;}
 }
 public sealed class WeaponCycleProperties {
  readonly EngineSettings settings;readonly byte[] bytes;[Browsable(false)]public int[] LoadedOrder{get{return WeaponCycleOrder.Original(bytes);}}
  [Browsable(false)]public AdditionalWeaponProject AddedWeapons{get{if(settings.Weapons==null){var source=AdditionalWeaponCatalog.Find(bytes);if(source!=null){settings.Weapons=ProjectJson.Create().Deserialize<AdditionalWeaponProject>(ProjectJson.Create().Serialize(source.Project));settings.Weapons.SourceSha256=Bin.Hex(Bin.Hash(bytes));}}return settings.Weapons;}}
  [Browsable(false)]public int[] LoadedAvailableOrder{get{var added=AddedWeapons;var visible=added.VisibleOrder();var source=AdditionalWeaponCatalog.Find(bytes);var order=source==null?Enumerable.Range(0,10).ToArray():source.Project.Order;return order.Where(visible.Contains).Concat(visible.Where(slot=>!order.Contains(slot))).ToArray();}}
  public WeaponCycleProperties(EngineSettings settings,byte[] bytes){this.settings=settings;this.bytes=bytes;WeaponCycleOrder.Original(bytes);}
  [Category("Weapon cycling"),DisplayName("Cycle order"),TypeConverter(typeof(WeaponCycleOrderConverter)),Editor(typeof(WeaponCycleOrderEditor),typeof(UITypeEditor)),Description("Use the inline weapon tiles under Controls / Weapon cycle order to drag a weapon or type its position. Added weapons are included. Applies to gameplay and the pause-menu weapon shortcut. Unowned weapons are skipped, with Fist as fallback. The cycle is displayed starting at Fist. Adds a shared 144-byte ROM reservation; an existing reservation remains counted after resetting the order. Automatic out-of-ammo selection retains its native priority.")]
  public int Order{get{var added=AddedWeapons;return WeaponCycleOrder.Encode(added!=null&&added.Entries.Count>0?added.Order.Where(slot=>slot<8).ToArray():WeaponCycleOrder.Get(settings,bytes));}set{WeaponCycleOrder.Set(settings,bytes,WeaponCycleOrder.Decode(value));}}
 }
}


