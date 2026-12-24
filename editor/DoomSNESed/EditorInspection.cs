using System;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class EditorForm {
        MapInspectionPanel checks;
        Control normalTabs;
        ToolStripButton inspectButton;
        ToolStripMenuItem focusItem,detailsToggle,inspectorToggle,openDoorsToggle;
        MapCheck lastCheck;
        bool previouslyHadInspector;
        void AddChecks(ToolStripMenuItem parent){
            var menu=new ToolStripMenuItem("Map inspection");parent.DropDownItems.Add(menu);
            Add(menu,"Show / hide inspection",ToggleChecks,Keys.F8);
            menu.DropDownItems.Add(new ToolStripSeparator());
            foreach(MapCheck k in Enum.GetValues(typeof(MapCheck))){
                var chosen=k;
                Add(menu,InspectionSession.Titles[(int)chosen],delegate{ShowChecks(chosen);},Keys.None);
            }
        }
        void ToggleChecks(){
            if(canvas.Inspecting)CloseChecks();else ShowChecks(lastCheck);
        }
        void ShowChecks(MapCheck kind){
            NeedRom();Bin.Require(map!=null,"Select a map.");
            Bin.Require(!canvas.Drawing,"Finish your outline or cancel it with Esc before inspecting the map.");
            if(scene.Visible)Toggle3D();
            var state=new InspectionSession(rom,map,kind,mode=="Objects"?canvas.Selected:-1,openDoorsToggle.Checked);
            if(focusItem.Checked)focusItem.Checked=false;
            if(checks==null){
                checks=new MapInspectionPanel(canvas,CloseChecks,EditCheckResult){Visible=false};
                inspectorSplit.Panel2.Controls.Add(checks);
                canvas.InspectionChanged=checks.RefreshFromMap;
            }
            if(!canvas.Inspecting)previouslyHadInspector=inspectorToggle.Checked;
            inspectorToggle.Checked=true;normalTabs.Visible=false;selection.Visible=false;contextDetails.Visible=false;
            checks.Bind(state);checks.Visible=true;checks.BringToFront();
            inspectButton.Checked=true;canvas.Focus();canvas.FitTest();
            Status("Map inspection is read-only. Double-click a result to edit it. F8 or Esc returns to editing.");
        }
        void RefreshChecks(){
            if(checks==null||checks.State==null)return;
            var old=checks.State;
            if(rom==null||map==null){CloseChecks();return;}
            var state=new InspectionSession(rom,map,old.Kind,-1,old.Doors);
            if(old.Rom==rom){
                state.Skill=old.Skill;state.Mode=old.Mode;state.Filter=old.Filter;
                state.Explosion=old.Explosion;state.Radius=old.Radius;
                if(old.Map.Slot==map.Slot){
                    state.Actor=old.Actor;
                    if(old.Source<0)state.A=old.A;
                    else if(old.Source<map.Things.Count){state.Source=old.Source;state.A=new Point(map.Things[old.Source].X,map.Things[old.Source].Y);}
                    if(old.Target<0)state.B=old.B;
                    else if(old.Target<map.Things.Count){state.Target=old.Target;state.B=new Point(map.Things[old.Target].X,map.Things[old.Target].Y);}
                }
                state.Refresh(true);
            }
            checks.Bind(state);
            if(old.Map.Slot!=map.Slot||old.Rom!=rom)canvas.FitTest();
        }
        void CloseChecks(){
            if(checks==null||checks.State==null)return;
            lastCheck=checks.State.Kind;checks.Visible=false;checks.State=null;canvas.Inspection=null;
            normalTabs.Visible=true;selection.Visible=true;contextDetails.Visible=detailsToggle.Checked;
            inspectButton.Checked=false;inspectorToggle.Checked=previouslyHadInspector;
            canvas.Invalidate();canvas.Focus();Status("Returned to map editing.");
        }
        void EditCheckResult(InspectionRow row){
            Guard(delegate{
                CloseChecks();inspectorToggle.Checked=true;
                SelectMode(row.Line?"Walls":"Objects");
                var tabs=normalTabs as TabControl;if(tabs!=null)tabs.SelectedIndex=0;
                items.ClearSelected();items.SelectedIndex=row.Id;canvas.FocusResult(row);
                Status("Selected "+row.Text);
            });
        }
    }
}
