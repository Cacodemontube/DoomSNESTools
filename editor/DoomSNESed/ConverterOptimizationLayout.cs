using System;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  void OrganizeOptimization(TabPage page,FlowLayoutPanel old){
   var categories=new WorkspaceTabs{Name="OptimizationCategories",Dock=DockStyle.Fill,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(127,32)};
   Action<string,string,string,Control[]> section=(title,name,intro,controls)=>{
    var tab=new TabPage(title){Name=name,BackColor=Theme.Panel,ForeColor=Theme.Text};var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14),BackColor=Theme.Panel};tab.Controls.Add(flow);categories.TabPages.Add(tab);
    var heading=new Label{Text=intro,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0,0,0,18)};flow.Controls.Add(heading);
    foreach(var control in controls){var card=new TableLayoutPanel{ColumnCount=1,RowCount=2,AutoSize=false,Padding=new Padding(12),Margin=new Padding(0,0,0,12),BackColor=Theme.Raised};card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));card.RowStyles.Add(control is FlowLayoutPanel?new RowStyle(SizeType.Absolute,40):new RowStyle(SizeType.AutoSize));card.RowStyles.Add(new RowStyle(SizeType.AutoSize));control.Margin=Padding.Empty;control.ForeColor=Theme.Text;control.BackColor=Theme.Raised;card.Controls.Add(control,0,0);var choice=control.Controls.OfType<ChoiceButton>().FirstOrDefault();string help=tips.GetToolTip(choice==null?control:choice);var explanation=new Label{Text=help,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0,7,0,0),UseMnemonic=false};card.Controls.Add(explanation,0,1);flow.Controls.Add(card);}
    // Auto-sizing tables nested in a scrolling flow panel cause repeated
    // preferred-size passes as the native tabs are created and shown. Size
    // each card once per available width and font, leaving scrolling native.
    int fittedWidth=-1;
    bool fitting=false;
    Action fit=delegate{
     if(fitting||!flow.Visible||!flow.IsHandleCreated)return;
     int width=Math.Max(300,flow.Width-flow.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-6);
     if(width==fittedWidth)return;
     fitting=true;flow.SuspendLayout();
     try{
      heading.MaximumSize=new Size(width,0);
      foreach(var card in flow.Controls.OfType<TableLayoutPanel>()){
       card.SuspendLayout();
       try{
        int inner=width-card.Padding.Horizontal;
        foreach(Control child in card.Controls){
         child.MaximumSize=new Size(inner,0);
         if(child is FlowLayoutPanel){
          int height=Math.Max(40,child.GetPreferredSize(new Size(inner,0)).Height);
          card.RowStyles[0].Height=height;
          child.Size=new Size(inner,height);
         }
        }
        card.Size=new Size(width,card.GetPreferredSize(new Size(width,0)).Height);
       }finally{card.ResumeLayout(true);}
      }
      fittedWidth=width;
     }finally{flow.ResumeLayout(true);fitting=false;}
    };
    flow.SizeChanged+=delegate{fit();};
    flow.VisibleChanged+=delegate{fit();};
    flow.HandleCreated+=delegate{fit();};
    flow.FontChanged+=delegate{fittedWidth=-1;fit();};
   };
   section("Geometry","OptimizationGeometry","Lossless map cleanup. These options preserve coordinates, linked actions and gameplay.",new Control[]{merge,weld,collapse,reject,tags});
   section("Compatibility","OptimizationCompatibility","Choose how to handle unsupported PC content. Check the report for substitutions.",new Control[]{closest,lossy});
   section("ROM fixes","OptimizationRomFixes","Simple leaves these four fixes off. Enhanced enables the three rendering fixes. Compact enemy sight is separate. Review your selection before building.",new Control[]{manualFixes,protectViews,adaptiveViews,longWalls,compactSight});
   section("Concessions","OptimizationConcessions","Both automatic methods can enable Fit oversized maps. Review changes to appearance and gameplay in the report.",new Control[]{fitOversized,fitScope.Parent,lighting.Parent,monsters.Parent,decorations});
   section("ROM space","OptimizationAllocation","Choose map count or detail. Use Compare sizes in Maps to check space and included levels.",new Control[]{bestFit,maximizeMaps,allowExpanded});
   page.Controls.Remove(old);old.Dispose();page.Controls.Add(categories);AddMapPresets(page);
  }
 }
}
