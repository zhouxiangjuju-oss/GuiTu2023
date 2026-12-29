using System;
using System.Linq;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Ribbon;
using Autodesk.AutoCAD.Windows;
using Autodesk.Windows;
using CadHost=Autodesk.AutoCAD.ApplicationServices.Application;

namespace GuiTu {
    public sealed class Workbench {
        static RibbonPaletteSet bound;
        static PaletteSet dock;
        static Desk ui;
        static bool activate;
        public static void Watch() {
            RibbonServices.RibbonPaletteSetCreated+=Request;
            activate=true;
            Request(null,EventArgs.Empty);
        }
        public static void Unwatch() {
            CadHost.Idle-=Install;
            RibbonServices.RibbonPaletteSetCreated-=Request;
            if(bound!=null)bound.WorkspaceLoaded-=Request;
        }
        static void Request(object sender,EventArgs args) {
            CadHost.Idle-=Install;
            CadHost.Idle+=Install;
        }
        static void Install(object sender,EventArgs args) {
            CadHost.Idle-=Install;
            try{
                var host=RibbonServices.RibbonPaletteSet;
                if(host!=bound){
                    if(bound!=null)bound.WorkspaceLoaded-=Request;
                    bound=host;
                    if(bound!=null)bound.WorkspaceLoaded+=Request;
                }
                var ribbon=ComponentManager.Ribbon;
                if(ribbon==null){Entry.Tell("功能区未显示。可用 RIBBON 打开功能区，再输入 GTHRB。");return;}
                RibbonTab mine=ribbon.Tabs.FirstOrDefault(t=>t.Id==TopBar.Id);
                if(mine==null){
                    mine=TopBar.Create(Open,cmd=>{
                        try{Dispatch(cmd,null);}catch(System.Exception ex){Entry.Tell(ex.Message);}
                    });
                    ribbon.Tabs.Add(mine);
                }
                mine.IsVisible=true;
                if(activate)mine.IsActive=true;
                activate=false;
            }catch(System.Exception e){Entry.Tell("功能区加载失败，可用 GTH 打开面板。"+e.Message);}
        }
        static void Dispatch(string code,string phrase) {
            var doc=CadHost.DocumentManager.MdiActiveDocument;
            Preferences.Require(doc!=null,"先打开一张图。");
            Preferences.Require(Convert.ToInt32(CadHost.GetSystemVariable("CMDACTIVE"))==0,"请先结束当前绘图命令。");
            if(phrase!=null)Session.LastText=phrase;
            doc.Window.Focus();
            doc.SendStringToExecute(code+"\n",true,false,false);
        }
        static void Open(int page) {
            try{
                if(dock==null){
                    ui=new Desk(Session.Settings,Session.Change,Dispatch);
                    var view=new PaletteSet("柜体绘图",new Guid("B0A2538C-FEB7-4EDB-8F0A-8608FE28F322"));
                    view.Style=PaletteSetStyles.ShowAutoHideButton|PaletteSetStyles.ShowCloseButton|PaletteSetStyles.ShowPropertiesMenu;
                    view.DockEnabled=DockSides.Right|DockSides.Left;
                    var keepFocus=view.GetType().GetProperty("KeepFocus");
                    if(keepFocus!=null)keepFocus.SetValue(view,false,null);
                    view.AddVisual("家具制图",ui,true);
                    view.DeviceIndependentMinimumSize=new System.Drawing.Size(338,420);
                    view.DeviceIndependentSize=new System.Windows.Size(392,805);
                    dock=view;
                }
                ui.Select(page);
                if(Session.Warning!=null)ui.SetStatus(Session.Warning,true);
                dock.Visible=true;
            }catch(System.Exception ex){Entry.Tell("面板未能打开。"+ex.Message);}
        }
        [CommandMethod("GTH")] public void Home(){Open(0);}
        [CommandMethod("GTHSET")] public void Settings(){Open(7);}
        [CommandMethod("GTHRB")] public void ShowTab(){activate=true;Request(null,EventArgs.Empty);}
    }
}
