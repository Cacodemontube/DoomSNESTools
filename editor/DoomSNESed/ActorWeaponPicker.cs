using System;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class AdditionalActorEditor {
  readonly ComboBox rangedWeapon=new ComboBox{Name="ActorRangedWeapon",DropDownStyle=ComboBoxStyle.DropDownList,Width=165};
  readonly Label rangedSummary=new Label{Name="ActorWeaponDefaultsSummary",Dock=DockStyle.Fill,AutoSize=true,MaximumSize=new Size(780,0),Padding=new Padding(6)};
  readonly Button rangedDefaults=Theme.Button("Reset weapon defaults");bool syncingWeapon;Control weaponPanel;
  readonly Button firingOptions=Theme.Button("Firing...");
  readonly Label rangedLabel=new Label{Name="ActorRangedWeaponLabel",Text="Ranged weapon",AutoSize=true,Padding=new Padding(0,7,6,0),ForeColor=Theme.Text};
  sealed class WeaponChoice {internal ActorWeaponPreset Preset;internal string Text;public override string ToString(){return Text;}}
  Control BuildWeaponPicker(){
   var row=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(6,0,6,0)};
   row.Controls.Add(rangedLabel);row.Controls.Add(rangedWeapon);rangedDefaults.Name="ActorWeaponDefaults";rangedDefaults.Width=160;row.Controls.Add(rangedDefaults);firingOptions.Name="ActorFiringOptions";firingOptions.Width=90;row.Controls.Add(firingOptions);
   rangedWeapon.Items.Add(new WeaponChoice{Preset=ActorWeaponPreset.Custom,Text="Custom / melee"});foreach(var value in new[]{ActorWeaponPreset.Pistol,ActorWeaponPreset.Shotgun,ActorWeaponPreset.Chaingun,ActorWeaponPreset.Rocket,ActorWeaponPreset.Plasma,ActorWeaponPreset.BFG})rangedWeapon.Items.Add(new WeaponChoice{Preset=value,Text=value==ActorWeaponPreset.Rocket?"Rocket launcher":value==ActorWeaponPreset.Plasma?"Plasma rifle":value==ActorWeaponPreset.BFG?"BFG9000":value.ToString()});
   var panel=new TableLayoutPanel{Name="ActorWeaponPicker",Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,RowCount=2,Padding=new Padding(0,2,0,6)};panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));panel.Controls.Add(row,0,0);panel.Controls.Add(rangedSummary,0,1);weaponPanel=panel;
   rangedWeapon.SelectedIndexChanged+=delegate{if(!syncingWeapon)ApplyPickedWeapon();};rangedDefaults.Click+=delegate{ApplyPickedWeapon();};firingOptions.Click+=delegate{ShowFiringOptions();};return panel;
  }
  void SyncWeaponPicker(bool editable,int index){
   if(weaponPanel==null)return;syncingWeapon=true;try{weaponPanel.Visible=editable;rangedWeapon.Enabled=editable;rangedDefaults.Enabled=firingOptions.Enabled=false;if(!editable)return;
    var preset=ActorWeaponProfile.Read(state.Draft.Actors[index].Program);var selected=rangedWeapon.Items.Cast<WeaponChoice>().FirstOrDefault(c=>c.Preset==preset)??(WeaponChoice)rangedWeapon.Items[0];rangedWeapon.SelectedItem=selected;rangedDefaults.Enabled=firingOptions.Enabled=selected.Preset!=ActorWeaponPreset.Custom;rangedWeapon.BackColor=Theme.Background;rangedWeapon.ForeColor=Theme.Text;rangedLabel.ForeColor=Theme.Text;rangedSummary.ForeColor=Theme.Muted;
    rangedSummary.Text="Select a weapon to apply this ROM's recommended damage, firing sound and animation timing. Advanced properties stay editable.";
    if(selected.Preset!=ActorWeaponPreset.Custom){var settings=stagedEngine==null?source.Project.Engine:stagedEngine();var sounds=SoundChoiceCatalog.For(source.Bytes,addedSounds);var plan=ActorWeaponPlan.Read(source.Bytes,settings,(int)selected.Preset,sounds.Count,addedSounds);rangedSummary.Text="Preset defaults: full animation "+(plan.CycleTicks/60.0).ToString("0.00")+" s; "+(plan.Attack==ActorNativeAttack.Hitscan?"base damage "+(plan.Damage>>8)+"; ":"")+"sound "+sounds.Label(plan.Sound)+". Selecting a weapon applies its defaults; advanced properties remain editable.";}
    if(preset!=ActorWeaponPreset.Custom){var mode=ActorWeaponProfile.FiringMode(state.Draft.Actors[index].Program);rangedSummary.Text+=" Firing: "+(mode==ActorFiringMode.FixedBurst?ActorWeaponProfile.BurstCount(state.Draft.Actors[index].Program)+" attacks per burst":mode==ActorFiringMode.ContinuousWhileVisible?"continuous while visible":"weapon default")+".";}
   }catch(Exception ex){rangedDefaults.Enabled=firingOptions.Enabled=false;rangedSummary.Text="Preset defaults are unavailable for this ROM: "+ex.Message;}finally{syncingWeapon=false;}
  }
  void ApplyPickedWeapon(){
   var selected=rangedWeapon.SelectedItem as WeaponChoice;var target=properties.SelectedObject as AdditionalActorProperties;if(source==null||state==null||selected==null||target==null)return;
   try{int index=actors.SelectedIndex;target.WeaponPreset=selected.Preset;RefreshRows(index);changed();}catch(Exception ex){SyncWeaponPicker(true,actors.SelectedIndex);MessageBox.Show(this,ex.Message,"Actor weapon");}
  }
  void ShowFiringOptions(){var target=properties.SelectedObject as AdditionalActorProperties;if(target==null||ActorWeaponProfile.Read(state.Draft.Actors[actors.SelectedIndex].Program)==ActorWeaponPreset.Custom)return;try{using(var dialog=new ActorFiringDialog(target.FiringMode,target.BurstCount)){if(dialog.ShowDialog(this)!=DialogResult.OK)return;int index=actors.SelectedIndex;ActorWeaponProfile.ApplyFiring(source.Bytes,stagedEngine==null?source.Project.Engine:stagedEngine(),state.Draft,index,dialog.Mode,dialog.BurstCount,SoundChoiceCatalog.For(source.Bytes,addedSounds).Count,addedSounds);RefreshRows(index);changed();}}catch(Exception ex){MessageBox.Show(this,ex.Message,"Actor firing options");}}
 }
}
