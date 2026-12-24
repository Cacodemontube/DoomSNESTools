using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
 public static class EngineTreeSearch {
  static IEnumerable<TreeNode> Walk(TreeNodeCollection nodes) {
   foreach(TreeNode node in nodes) {
    yield return node;
    foreach(var child in Walk(node.Nodes))yield return child;
   }
  }
  static string SearchText(TreeNode node){
   string keywords=node.Tag as string=="newGameChoices"?" New Game skill level difficulty selection lock unlock continuous campaign skip episode menu":"";
   return node.FullPath+" "+node.Name+keywords;
  }
  public static TreeNode[] Matches(TreeView tree,string query) {
   var words=(query??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
   if(words.Length==0)return new TreeNode[0];
   return Walk(tree.Nodes).Where(n=>n.Tag!=null&&words.All(w=>SearchText(n).IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
  }
  public static Control Create(TreeView tree) {
   var panel=new TableLayoutPanel{Dock=DockStyle.Top,Height=76,Padding=new Padding(4),ColumnCount=2,RowCount=2};
   panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   var query=new TextBox{Name="EngineSearch",AccessibleName="Find Engine behavior folders",Dock=DockStyle.Fill,BackColor=Theme.Background,ForeColor=Theme.Text};
   var next=Theme.Button("Find next");next.AutoSize=true;
   var result=new Label{AutoSize=true,ForeColor=Theme.Mint,Text="Find a behavior folder"};
   panel.Controls.Add(query,0,0);panel.Controls.Add(next,1,0);panel.Controls.Add(result,0,1);panel.SetColumnSpan(result,2);
   string previous=null;
   Action find=delegate {
    var matches=Matches(tree,query.Text);
    if(matches.Length==0){result.Text=string.IsNullOrWhiteSpace(query.Text)?"Find a behavior folder":"No matching behavior folders";previous=query.Text;return;}
    int index=previous==query.Text?Array.IndexOf(matches,tree.SelectedNode):-1;
    index=(index+1)%matches.Length;previous=query.Text;
    tree.SelectedNode=matches[index];tree.SelectedNode.EnsureVisible();
    result.Text="Match "+(index+1)+" of "+matches.Length;
   };
   next.Click+=delegate{find();};
   query.KeyDown+=delegate(object sender,KeyEventArgs e) {
    if(e.KeyCode==Keys.Enter){find();e.SuppressKeyPress=true;}
    else if(e.KeyCode==Keys.Escape){query.Clear();previous=null;result.Text="Find a behavior folder";tree.Focus();e.SuppressKeyPress=true;}
   };
   query.TextChanged+=delegate{previous=null;result.Text="Enter to find; Escape to clear";};
   return panel;
  }
 }
}
