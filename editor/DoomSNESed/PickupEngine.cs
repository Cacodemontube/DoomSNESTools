using System;using System.Collections.Generic;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public sealed class PickupField {
  public string Key,Name,Group,Description;public int Address,Opcode,Width=1,Minimum=1,Maximum=127;public bool Negative;
  public int Read(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b)&&b[Address-1]==Opcode,"Unmapped pickup instruction for "+Name+".");int raw=Width==1?b[Address]:Bin.U16(b,Address),value=Negative?256-raw:raw;Validate(value);return value;}
  public void Validate(int value){Bin.Require(value>=Minimum&&value<=Maximum,Name+" must be "+Minimum+".."+Maximum+".");}
 }
 public sealed class PickupDefinition {public string Name;public bool Ammo;public PickupField[] Fields;}
 public static class PickupEngine {
  static PickupField Field(string key,string name,int address,int opcode,int width=1,int max=127,bool negative=false,string description=null){return new PickupField{Key="pickup."+key,Name=name,Address=address,Opcode=opcode,Width=width,Maximum=max,Negative=negative,Group="Native pickup",Description=description??"Native pickup value. Difficulty scaling, pickup eligibility and inventory clamping remain native."};}
  public static readonly PickupDefinition[] Pickups={
   new PickupDefinition{Name="Bullets",Ammo=true,Fields=new[]{Field("clip","Clip grant",0x3231,0xa4),Field("bulletBox","Box grant",0x3236,0xa4),Field("bulletCapacity","Capacity without backpack",0x323f,0xf1,2,16383, false,"Shared bullet limit used by all pickups. Backpack doubles it. Weapon pickups also use this limit.")}},
   new PickupDefinition{Name="Shells",Ammo=true,Fields=new[]{Field("shells","Shells grant",0x3257,0xa4),Field("shellBox","Box grant",0x325c,0xa4),Field("shellCapacity","Capacity without backpack",0x3265,0xa1)}},
   new PickupDefinition{Name="Rockets",Ammo=true,Fields=new[]{Field("rocket","Single rocket grant",0x327c,0xa4),Field("rocketBox","Box grant",0x3281,0xa4),Field("rocketCapacity","Capacity without backpack",0x328a,0xa1)}},
   new PickupDefinition{Name="Cells",Ammo=true,Fields=new[]{Field("cells","Cell grant",0x32a3,0xa4),Field("cellPack","Pack grant",0x32a8,0xa4),Field("cellCapacity","Capacity without backpack",0x32b1,0xf1,2,16383)}},
   new PickupDefinition{Name="Backpack",Fields=new[]{Field("packBullets","Bullets",0x3213,0xa4),Field("packShells","Shells",0x321a,0xa4),Field("packRockets","Rockets",0x3221,0xa4),Field("packCells","Cells",0x3228,0xa4)}},
   new PickupDefinition{Name="Stimpack and medikit",Fields=new[]{Field("stimpack","Stimpack health",0x32dd,0xa4,1,128,true),Field("medikit","Medikit health",0x32e5,0xa4,1,128,true),Field("healthCap","Shared health limit",0x32ea,0xa1)}},
   new PickupDefinition{Name="Health bonus",Fields=new[]{Field("healthBonus","Health grant",0x32d4,0xa4,1,128,true),Field("healthBonusCap","Health limit",0x32d6,0xf1,2,32767)}},
   new PickupDefinition{Name="Soul sphere",Fields=new[]{Field("soulHealth","Health grant",0x32c9,0xa4,1,128,true),Field("soulCap","Health limit",0x32cb,0xf1,2,32767)}},
   new PickupDefinition{Name="Armor bonus",Fields=new[]{Field("armorBonus","Armor grant",0x3301,0xa4),Field("armorBonusCap","Armor limit",0x3303,0xf1,2,32767)}},
   new PickupDefinition{Name="Green armor",Fields=new[]{Field("greenArmor","Armor grant and limit",0x330a,0xa4)}},
   new PickupDefinition{Name="Blue armor",Fields=new[]{Field("blueArmor","Armor grant and limit",0x3310,0xf4,2,32767)}}};
  public static PickupField Resolve(string key){return Pickups.SelectMany(p=>p.Fields).FirstOrDefault(f=>f.Key==key);}
  public static int Get(EngineSettings s,byte[] b,PickupField f){int original=f.Read(b),value;return s.Values!=null&&s.Values.TryGetValue(f.Key,out value)?value:original;}
  public static void Set(EngineSettings s,byte[] b,PickupField f,int value){int original=f.Read(b);f.Validate(value);if(s.Values==null)s.Values=new Dictionary<string,int>();if(value==original)s.Values.Remove(f.Key);else s.Values[f.Key]=value;}
  public static void Apply(Rom rom,byte[] target){foreach(var change in rom.Project.Engine.Values){var field=Resolve(change.Key);if(field==null)continue;field.Read(rom.Bytes);field.Validate(change.Value);int raw=field.Negative?256-change.Value:change.Value;for(int i=0;i<field.Width;i++){byte value=(byte)(raw>>(i*8));if(target[field.Address+i]!=value)rom.Budget.EnginePatched++;target[field.Address+i]=value;}}}
 }
 public sealed class PickupProperties:ICustomTypeDescriptor {
  readonly EngineSettings settings;readonly byte[] bytes;readonly PickupDefinition pickup;
  public PickupProperties(EngineSettings s,byte[] b,PickupDefinition p){settings=s;bytes=b;pickup=p;foreach(var f in p.Fields)f.Read(b);}
  sealed class FieldDescriptor:PropertyDescriptor {
   readonly PickupProperties owner;readonly PickupField field;
   public FieldDescriptor(PickupProperties owner,PickupField field):base(field.Key,new Attribute[]{new DisplayNameAttribute(field.Name),new CategoryAttribute(field.Group),new DescriptionAttribute(field.Description)}){this.owner=owner;this.field=field;}
   public override Type ComponentType{get{return typeof(PickupProperties);}}public override Type PropertyType{get{return typeof(int);}}public override bool IsReadOnly{get{return false;}}
   public override object GetValue(object component){return PickupEngine.Get(owner.settings,owner.bytes,field);}public override void SetValue(object component,object value){PickupEngine.Set(owner.settings,owner.bytes,field,(int)value);OnValueChanged(component,EventArgs.Empty);}public override bool CanResetValue(object component){return owner.settings.Values!=null&&owner.settings.Values.ContainsKey(field.Key);}public override void ResetValue(object component){SetValue(component,field.Read(owner.bytes));}public override bool ShouldSerializeValue(object component){return CanResetValue(component);}
  }
  public PropertyDescriptorCollection GetProperties(){return new PropertyDescriptorCollection(pickup.Fields.Select(f=>(PropertyDescriptor)new FieldDescriptor(this,f)).ToArray());}public PropertyDescriptorCollection GetProperties(Attribute[] a){return GetProperties();}public AttributeCollection GetAttributes(){return AttributeCollection.Empty;}public string GetClassName(){return pickup.Name;}public string GetComponentName(){return pickup.Name;}public TypeConverter GetConverter(){return new TypeConverter();}public EventDescriptor GetDefaultEvent(){return null;}public PropertyDescriptor GetDefaultProperty(){return null;}public object GetEditor(Type t){return null;}public EventDescriptorCollection GetEvents(){return EventDescriptorCollection.Empty;}public EventDescriptorCollection GetEvents(Attribute[] a){return GetEvents();}public object GetPropertyOwner(PropertyDescriptor p){return this;}
 }
}
