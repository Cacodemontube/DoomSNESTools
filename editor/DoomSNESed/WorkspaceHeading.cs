using System.Drawing;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed class WorkspaceHeading:Control {
        public string Caption,Description;
        public WorkspaceHeading(string caption,string description){Caption=caption;Description=description;Dock=DockStyle.Top;Height=56;DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Theme.Panel);
            if(Height<=34){
                using(var caption=new Font(Font,FontStyle.Bold)){
                    int width=TextRenderer.MeasureText(Caption,caption).Width+15;
                    var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
                    TextRenderer.DrawText(e.Graphics,Caption,caption,new Rectangle(13,0,width,Height),Theme.Text,flags);
                    TextRenderer.DrawText(e.Graphics,Description,Font,new Rectangle(13+width,0,System.Math.Max(1,Width-width-29),Height),Theme.Muted,flags);
                }
                return;
            }
            using(var title=new Font("Segoe UI Semibold",13))TextRenderer.DrawText(e.Graphics,Caption,title,new Rectangle(16,6,Width-32,25),Theme.Text,TextFormatFlags.EndEllipsis);TextRenderer.DrawText(e.Graphics,Description,Font,new Rectangle(17,32,Width-34,20),Theme.Muted,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);using(var pen=new Pen(Theme.Border))e.Graphics.DrawLine(pen,16,Height-1,Width-16,Height-1);}
    }
    public sealed partial class ConverterForm {
        void PolishNavigation(){
            foreach(TabPage page in tabs.TabPages){string description=page.Text=="Help"?"Tool information, credits and keyboard shortcuts.":page.Text=="Maps"?"Check maps to include. Both methods can simplify layouts or remove objects. Review changes before building.":page.Text=="Engine"?"Browse behavior categories. Select a setting to inspect or edit it.":page.Text=="Optimization"?"Choose a preset or fine-tune the options below. Use Analyze selection to test manual settings.":page.Text=="Music"?"Arrange tracks, import MIDI / MUS and tune the instrument mapping.":page.Text=="Sounds"?"Replace and audition game samples.":page.Text=="Skies"?"Edit the panoramas behind your levels.":page.Text=="Report"?"Review conversion results and allocation details.":"Browse assets, preview changes and stage replacements.";page.ToolTipText=description;page.Controls.Add(new WorkspaceHeading(page.Text,description));}
            tips.SetToolTip(analyze,"Analyze the current project (F5).");tips.SetToolTip(build,"Build a new ROM (Ctrl+Enter).");
        }
        protected override bool ProcessCmdKey(ref Message message,Keys keys){
            if(fittingLevels!=null){if(keys==Keys.Escape)CancelMapPlan();return keys!=Keys.Tab&&keys!=(Keys.Shift|Keys.Tab)&&keys!=Keys.Space&&keys!=Keys.Enter;}
            if(keys==(Keys.Control|Keys.Tab)||keys==(Keys.Control|Keys.Shift|Keys.Tab))return ((WorkspaceTabs)tabs).CycleTab((keys&Keys.Shift)!=0);
            if(keys==(Keys.Control|Keys.L)){romPath.Focus();romPath.SelectAll();return true;}
            if(keys==Keys.F5){if(analyze.Enabled)Run(true);return true;}
            if(keys==(Keys.Control|Keys.Enter)){if(build.Enabled)Run(false);return true;}
            if((keys&Keys.Modifiers)==Keys.Control){int number=(int)(keys&Keys.KeyCode)-(int)Keys.D1;if(number>=0&&number<9&&number<tabs.TabCount){tabs.SelectedIndex=number;return true;}}
            return base.ProcessCmdKey(ref message,keys);
        }
    }
}
