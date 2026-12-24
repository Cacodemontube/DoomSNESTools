using System;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class ActorTargetPicker:Form {
  sealed class Choice {public int Type;public string Name;public override string ToString(){return Type+" / "+Name;}}
  readonly CheckedListBox list=new CheckedListBox{Name="ActorTargetChoices",Dock=DockStyle.Fill,CheckOnClick=true};readonly ActorProjectDraft draft;readonly byte[] source;readonly int actor;
  public ActorTargetPicker(byte[] source,ActorProjectDraft draft,int actor){Bin.Require(draft!=null&&actor>=70&&actor<70+draft.Actors.Count,"Choose an added actor first.");this.source=source;this.draft=draft;this.actor=actor;Name="ActorTargetPicker";Text="Targets for "+draft.Actors[actor-70].Name;Width=620;Height=520;StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
   var state=draft.Behavior??ActorBehaviorState.FromSource(source);foreach(int type in Enumerable.Range(6,9).Concat(Enumerable.Range(70,draft.Actors.Count)).Where(t=>t!=actor))list.Items.Add(new Choice{Type=type,Name=type<70?EnemyEngine.Enemies[type-6].Name:draft.Actors[type-70].Name},state.HasTarget(actor,type));
   var label=new Label{Dock=DockStyle.Top,Height=56,Padding=new Padding(8),Text="Choose the enemies this actor may attack in Friendly mode.\r\nThe player and the actor itself are excluded."};var presets=new FlowLayoutPanel{Dock=DockStyle.Top,Height=40};foreach(string name in new[]{"All enemies","None","Non-friendly"}){var button=Theme.Button(name);button.Name="Targets"+name.Replace("-","").Replace(" ","");string preset=name;button.Click+=delegate{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,preset=="All enemies"||preset=="Non-friendly"&&state.Modes[((Choice)list.Items[i]).Type]!=2);};presets.Controls.Add(button);}
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=42,FlowDirection=FlowDirection.RightToLeft};var cancel=Theme.Button("Cancel");cancel.DialogResult=DialogResult.Cancel;cancel.Name="CancelTargets";var save=Theme.Button("Apply targets");save.DialogResult=DialogResult.OK;save.Name="ApplyTargets";buttons.Controls.Add(cancel);buttons.Controls.Add(save);Controls.Add(list);Controls.Add(presets);Controls.Add(label);Controls.Add(buttons);AcceptButton=save;CancelButton=cancel;ThemePreferences.Style(this);
  }
  public int[] SelectedTypes {get{return list.CheckedItems.Cast<Choice>().Select(c=>c.Type).ToArray();}}
  public void Apply(){var state=draft.EnsureBehavior(source);var bits=new byte[32];foreach(int type in SelectedTypes)bits[type/8]|=(byte)(1<<(type&7));state.Targets[actor]=bits;}
 }
}
