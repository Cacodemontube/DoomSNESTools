using System;using System.Collections.Generic;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class LineTextSettingsEditor:UserControl {
  readonly CheckBox enabled=new CheckBox{Name="EnableLineText",Text="Enable text-trigger linedefs",AutoSize=true,BackColor=Theme.Panel,ForeColor=Theme.Text};
  readonly ChoiceButton style=new ChoiceButton{Name="LineTextStyle",Width=260};
  readonly NumericUpDown duration=new NumericUpDown{Name="LineTextDuration",Minimum=1,Maximum=32767,Width=100};
  readonly CheckBox once=new CheckBox{Name="LineTextOnce",Text="Show once per linedef",AutoSize=true,BackColor=Theme.Panel,ForeColor=Theme.Text};readonly LineTextScene scene=new LineTextScene();
  EngineSettings settings;LineTextOptions draft;Action changed;bool loading;
  public LineTextSettingsEditor(){Dock=DockStyle.Fill;BackColor=Theme.Panel;ForeColor=Theme.Text;var tools=new FlowLayoutPanel{BackColor=Theme.Panel,ForeColor=Theme.Text,Dock=DockStyle.Top,Height=110,Padding=new Padding(8),AutoScroll=true};style.SetValues(new[]{"Small red text - upper left","Small red text - centered","Story text over gameplay"});tools.Controls.Add(enabled);tools.SetFlowBreak(enabled,true);tools.Controls.Add(style);tools.Controls.Add(new Label{Text="Hold after reveal (frames)",ForeColor=Theme.Text,AutoSize=true,Padding=new Padding(4,6,0,0)});tools.Controls.Add(duration);tools.Controls.Add(new Label{Text="Choose W1 / WR / S1 / SR per line in DoomSNESed",AutoSize=true,ForeColor=Theme.Muted});Controls.Add(scene);Controls.Add(tools);enabled.CheckedChanged+=Change;style.SelectedIndexChanged+=Change;duration.ValueChanged+=Change;once.CheckedChanged+=Change;ThemePreferences.Style(this);}
  public void LoadSubject(Rom rom,EngineSettings value,IEnumerable<GraphicReplacement> graphics,Action commit){loading=true;try{settings=value;changed=commit;draft=ProjectJson.Create().Deserialize<LineTextOptions>(ProjectJson.Create().Serialize(value.TextTriggers??rom.Project.Engine.TextTriggers??new LineTextOptions()));enabled.Checked=draft.Enabled;style.SelectedIndex=(int)draft.Style;duration.Value=draft.Duration;once.Checked=draft.Once;scene.LoadSubject(rom,value,graphics);scene.ShowText(LineTextLayout.Sample,draft.Style);}finally{loading=false;}}
  void Change(object sender,EventArgs e){if(loading||draft==null)return;draft.Enabled=enabled.Checked;draft.Style=(LineTextStyle)style.SelectedIndex;draft.Duration=(int)duration.Value;draft.Once=once.Checked;settings.TextTriggers=draft;scene.ShowText(LineTextLayout.Sample,draft.Style);if(changed!=null)changed();}
 }
}

