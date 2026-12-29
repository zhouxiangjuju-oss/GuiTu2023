using System;
using System.Linq;
using System.Windows.Input;
using System.Windows.Controls;
using Autodesk.Windows;

namespace GuiTu {
    public static class TopBar {
        public const string Id="GuiTu_23_B0A2538C_DRAFT";
        sealed class Op : ICommand {
            readonly Action fire;
            public Op(Action start){fire=start;}
            public void Execute(object parameter){fire();}
            public bool CanExecute(object parameter){return true;}
            public event EventHandler CanExecuteChanged {add{} remove{}}
        }
        public static RibbonTab Create(Action<int> navigate,Action<string> run) {
            var tab=new RibbonTab{Id=Id,Title="柜体绘图",IsVisible=true};
            for(int i=0;i<Group.All.Length;i++){
                int page=i;Group g=Group.All[page];
                var panel=new RibbonPanelSource{Title=g.Label};
                var art=Symbols.Render(page);
                var main=new RibbonButton{
                    Id=Id+"_Page"+i,Text=g.Label,ShowText=true,ShowImage=true,
                    LargeImage=art,Image=art,Orientation=Orientation.Vertical,
                    Size=RibbonItemSize.Large,ToolTip="打开"+g.Label+"选项页",
                    CommandHandler=new Op(()=>navigate(page))
                };
                panel.Items.Add(main);
                if(g.Tools.Length>0) {
                    var stack=new RibbonRowPanel();
                    foreach(Tool t in g.Tools.Take(3)){
                        Tool action=t;
                        if(stack.Items.Count!=0)stack.Items.Add(new RibbonRowBreak());
                        stack.Items.Add(new RibbonButton{
                            Id=Id+"_"+t.Code,Text=t.Label,ShowText=true,ShowImage=false,
                            Size=RibbonItemSize.Standard,ToolTip=t.Code+"  "+t.Hint,CommandParameter=t.Code,
                            CommandHandler=new Op(()=>run(action.Code))
                        });
                    }
                    panel.Items.Add(stack);
                }
                tab.Panels.Add(new RibbonPanel{Source=panel});
            }
            return tab;
        }
    }
}
