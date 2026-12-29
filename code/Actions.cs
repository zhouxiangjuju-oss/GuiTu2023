using System;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using CadHost=Autodesk.AutoCAD.ApplicationServices.Application;

[assembly:CommandClass(typeof(GuiTu.Actions))]
[assembly:CommandClass(typeof(GuiTu.Workbench))]
[assembly:ExtensionApplication(typeof(GuiTu.Entry))]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyTitle("柜体绘图 · GuiTu 2023")]

namespace GuiTu {
    public static class Session {
        internal static Preferences Settings=new Preferences();
        internal static string LastText="活动层板";
        internal static int SpaceMode=1, PostMode=1;
        internal static string Warning;
        public static void Change(Preferences value) {
            PersonalFile.Save(PersonalFile.Location,value);
            Settings=value.Duplicate();
            Warning=null;
        }
    }
    public sealed class Entry : IExtensionApplication {
        public void Initialize() {
            try{Session.Settings=PersonalFile.Load(PersonalFile.Location);}
            catch(System.Exception){Session.Warning="读取设置失败，已采用默认值。保存会重建配置。";}
            if(Session.Settings.Phrases.Length!=0)Session.LastText=Session.Settings.Phrases[0];
            if(!InConsole()){
                try{Workbench.Watch();}
                catch(System.Exception ex){Tell("顶部功能区未就绪，可输入 GTH 打开面板。"+ex.Message);}
            }
            Tell("柜体绘图已加载。GTH 打开面板，GTHK 画结构，GTH4 生成四视图。");
        }
        internal static bool InConsole(){
            using(var process=System.Diagnostics.Process.GetCurrentProcess())
                return process.ProcessName.Equals("accoreconsole",StringComparison.OrdinalIgnoreCase);
        }
        internal static void Tell(string info) {
            var doc=CadHost.DocumentManager.MdiActiveDocument;
            if(doc!=null)doc.Editor.WriteMessage("\n"+info+"\n");
        }
        public void Terminate(){if(!InConsole())Workbench.Unwatch();}
    }

    public sealed class Actions {
        readonly Document drawing=CadHost.DocumentManager.MdiActiveDocument;
        Editor Input {get{return drawing.Editor;}}
        Preferences cfg;
        Sheet sheet;
        void Start(Action task) {
            try {
                Database db=drawing.Database;
                Preferences.Require(Input.CurrentUserCoordinateSystem.IsEqualTo(Matrix3d.Identity),
                    "请先切回世界坐标系，再按平面俯视绘制。");
                Preferences.Require(db.TileMode || Convert.ToInt16(CadHost.GetSystemVariable("CVPORT"))>1,
                    "请先进入模型空间。");
                Preferences.Require(db.Insunits==UnitsValue.Millimeters || db.Insunits==UnitsValue.Undefined,
                    "请使用毫米制图纸。不会自动调整当前图纸单位。");
                cfg=Session.Settings.Duplicate();
                sheet=new Sheet();
                task();
                DrawingStore.Write(db,sheet);
                if(sheet.Report!="")Entry.Tell(sheet.Report);
            }
            catch(OperationCanceledException){Entry.Tell("已取消，本次没有写入。");}
            catch(System.Exception e){Entry.Tell("柜体绘图 · "+e.Message);}
        }
        static void Confirm(PromptStatus status) {
            if(status!=PromptStatus.OK)throw new OperationCanceledException();
        }
        XY Locate(string hint,XY? from=null){
            var settings=new PromptPointOptions("\n"+hint+" ");
            if(from.HasValue){
                settings.UseBasePoint=true;
                settings.BasePoint=new Point3d(from.Value.X,from.Value.Y,0);
            }
            var response=Input.GetPoint(settings);
            Confirm(response.Status);
            return new XY(response.Value.X,response.Value.Y);
        }
        Span2 Window(string what) {
            var start=Locate(what+" · 第一角");
            var q=Input.GetCorner(new PromptCornerOptions("\n指定另一对角 ",new Point3d(start.X,start.Y,0)));
            Confirm(q.Status);
            return Span2.Between(start,new XY(q.Value.X,q.Value.Y));
        }
        double Millimetres(string title,double preset,bool zero=false){
            var ask=new PromptDoubleOptions("\n"+title+" (mm) "){
                AllowNegative=false,AllowZero=zero,AllowNone=true,DefaultValue=preset,UseDefaultValue=true
            };
            var reply=Input.GetDouble(ask);
            if(reply.Status==PromptStatus.None)return preset;
            Confirm(reply.Status);return reply.Value;
        }
        int Number(string title,int preset,int lo=1,int hi=100) {
            var ask=new PromptIntegerOptions("\n"+title+" "){
                AllowNone=true,DefaultValue=preset,UseDefaultValue=true,LowerLimit=lo,UpperLimit=hi,
                AllowNegative=false,AllowZero=lo==0
            };
            var reply=Input.GetInteger(ask);
            if(reply.Status==PromptStatus.None)return preset;
            Confirm(reply.Status);return reply.Value;
        }
        Cabinet NewBox(bool detail){
            double width=Millimetres("含见光、收口的总宽",cfg.Width);
            double height=Millimetres("含顶封、踢脚的总高",cfg.Height);
            if(detail){
                int side=Number("见光板  0 无 / 1 左 / 2 右 / 3 两侧",(cfg.FinishL?1:0)+(cfg.FinishR?2:0),0,3);
                cfg.FinishL=(side&1)>0;cfg.FinishR=(side&2)>0;
                cfg.ScribeL=Millimetres("左收口宽，0 取消",cfg.ScribeL,true);
                cfg.ScribeR=Millimetres("右收口宽，0 取消",cfg.ScribeR,true);
                cfg.Cap=Millimetres("顶封板高，0 取消",cfg.Cap,true);
                cfg.Kick=Millimetres("踢脚板高，0 取消",cfg.Kick,true);
            }
            var preview=new Cabinet(cfg,new Span2(0,0,width,height));
            var at=Locate(preview.Summary()+"，点整体左下角");
            return new Cabinet(cfg,new Span2(at.X,at.Y,width,height));
        }
        [CommandMethod("GTHK")] public void Quick(){Start(()=>NewBox(false).Frame(sheet));}
        [CommandMethod("GTHG")] public void Stamp(){Start(()=>{
            XY o=Locate("点预设柜体左下角");
            new Cabinet(cfg,new Span2(o.X,o.Y,cfg.Width,cfg.Height)).Frame(sheet);
        });}
        [CommandMethod("GTHKD")] public void ByPrompt(){Start(()=>NewBox(true).Frame(sheet));}
        [CommandMethod("GTHB")] public void Back(){Start(()=>{
            Preferences.Require(cfg.Rear>0,"无背板模式。请先在参数里填写背板厚度。");
            var r=Window("背板实际范围");
            sheet.Put(Role.Back,r);
            sheet.Text(r.Mid,Preferences.Num(cfg.Rear)+" mm 背板",Math.Min(cfg.PrintHeight,Math.Min(r.W/10,r.H/3)));
        });}
        [CommandMethod("GTH4")] public void Bundle(){Start(()=>{
            Cabinet cab=NewBox(false);
            cfg.Depth=Millimetres("柜体总深，含背板不含门",cfg.Depth);
            sheet=ViewSource.Four(cfg,cab.Envelope,Number("门数",2));
        });}
        [CommandMethod("GTHF")] public void Front(){Start(()=>NewBox(false).Facade(sheet,Number("门数",2)));}
        [CommandMethod("GTHM")] public void Doors(){Start(()=>{
            var area=Window("门板覆盖范围");
            int count=Number("门数",2);
            double top=Millimetres("门板上预留高度",cfg.DoorTop,true);
            double bottom=Millimetres("门板下预留高度",cfg.DoorBottom,true);
            PanelWork.Fronts(sheet,cfg,area,count,Role.Door,top,bottom);
            Session.Settings.DoorTop=top;Session.Settings.DoorBottom=bottom;
        });}
        Span2 PickSpace(string what,out XY at) {
            at=Locate("点"+what+"空间内一点");
            return Measure.SpaceAround(DrawingStore.Edges(drawing.Database),at);
        }
        // 1 pick a point inside the compartment, 2 frame its two corners.
        Span2 Space(string what,out XY at) {
            int mode=Number("净空输入方式  1 拾取空间 / 2 框选净空",Session.SpaceMode,1,2);
            Session.SpaceMode=mode;
            if(mode==1)return PickSpace(what,out at);
            at=new XY(0,0);
            return Window(what+"安装净空");
        }
        [CommandMethod("GTHDIM",CommandFlags.UsePickSet)] public void OneClickDim(){Start(()=>{
            var pick=Input.SelectImplied();
            if(pick.Status!=PromptStatus.OK)
                pick=Input.GetSelection(new PromptSelectionOptions{
                    MessageForAdding="\n框选要标注的柜体结构，选哪标哪，选完回车 ",
                    RejectObjectsFromNonCurrentSpace=true});
            Confirm(pick.Status);
            var edges=DrawingStore.Edges(drawing.Database,pick.Value.GetObjectIds());
            Preferences.Require(edges.Count>0,"所选图形里没有可标注的结构线，请框选柜体板件。");
            double loX=edges.Min(e=>Math.Min(e.A.X,e.B.X)),hiX=edges.Max(e=>Math.Max(e.A.X,e.B.X));
            double loY=edges.Min(e=>Math.Min(e.A.Y,e.B.Y)),hiY=edges.Max(e=>Math.Max(e.A.Y,e.B.Y));
            var area=new Span2(loX,loY,hiX-loX,hiY-loY);
            var at=Locate("点选标注方向（点上方只标横向，点左/右侧只标纵向）");
            double dx=(at.X-(area.X+area.EndX)/2)/Math.Max(area.W/2,1);
            double dy=(at.Y-(area.Y+area.EndY)/2)/Math.Max(area.H/2,1);
            int side=Math.Abs(dy)>=Math.Abs(dx)?(dy>=0?0:1):(dx<0?2:3);
            Measure.Annotate(sheet,cfg,area,edges,side);
        });}
        [CommandMethod("GTHA")] public void Drawer(){Start(()=>PanelWork.Fronts(sheet,cfg,Window("外抽覆盖范围"),Number("抽面数量",3),Role.Drawer));}
        [CommandMethod("GTHN")] public void Inner(){Start(()=>{
            XY at;var r=PickSpace("内抽",out at);
            int n=Number("内抽数量",3);
            int side=Number("铰链挡板  0 无 / 1 左 / 2 右 / 3 两侧",cfg.Guards,0,3);
            double dist=side==0?0:Millimetres("每个选中侧的避让总宽，含一块挡板",Math.Max(cfg.Board,cfg.HingeReserve));
            PanelWork.Inner(sheet,cfg,r,n,side,dist);
        });}
        [CommandMethod("GTHP")] public void SplitH(){Start(()=>{
            XY at;var space=Space("层板",out at);
            PanelWork.Split(sheet,cfg,space,Number("层板块数（净空格数多一格）",3,1,99),false);
        });}
        [CommandMethod("GTHV")] public void SplitV(){Start(()=>{
            XY at;var space=Space("竖板",out at);
            int mode=Number("竖板方式  1 均分竖板 / 2 单块立板定距",Session.PostMode,1,2);
            Session.PostMode=mode;
            if(mode==2){
                double clear=Millimetres("从空间左边到立板左沿"+(Session.SpaceMode==1?"，回车按点击位置":""),
                    Session.SpaceMode==1?Math.Max(0,at.X-space.X):350,true);
                PanelWork.Post(sheet,cfg,space,clear);
            }else PanelWork.Split(sheet,cfg,space,Number("中竖板块数",1,1,99),true);
        });}
        [CommandMethod("GTHH")] public void ByBottom(){Start(()=>{
            XY at;var space=Space("层板",out at);
            double clear=Millimetres("从净空底边到层板下沿"+(Session.SpaceMode==1?"，回车按点击位置":""),
                Session.SpaceMode==1?Math.Max(0,at.Y-space.Y):350,true);
            PanelWork.Shelf(sheet,cfg,space,clear,false);
        });}
        [CommandMethod("GTHU")] public void ByTop(){Start(()=>{
            XY at;var space=Space("层板",out at);
            double clear=Millimetres("从净空顶边到层板上沿"+(Session.SpaceMode==1?"，回车按点击位置":""),
                Session.SpaceMode==1?Math.Max(0,space.EndY-at.Y):350,true);
            PanelWork.Shelf(sheet,cfg,space,clear,true);
        });}

        [CommandMethod("GTHT",CommandFlags.UsePickSet)] public void Plan(){Project(true,false);}
        [CommandMethod("GTHS",CommandFlags.UsePickSet)] public void EndView(){Project(false,false);}
        [CommandMethod("GTHTC",CommandFlags.UsePickSet)] public void PlanCut(){Project(true,true);}
        [CommandMethod("GTHSC",CommandFlags.UsePickSet)] public void EndCut(){Project(false,true);}
        void Project(bool plan,bool slice) {
            Start(()=>{
                var pick=Input.SelectImplied();
                if(pick.Status!=PromptStatus.OK)
                    pick=Input.GetSelection(new PromptSelectionOptions{MessageForAdding="\n框选同一柜体的正视结构，回车确认 ",RejectObjectsFromNonCurrentSpace=true});
                Confirm(pick.Status);
                var source=DrawingStore.Collect(drawing.Database,pick.Value.GetObjectIds(),cfg.Board);
                double? cut=null;
                if(slice)cut=Locate(plan?"点取横剖高度":"点取竖剖位置").Along(!plan);
                cfg.Depth=Millimetres("拉深总尺寸，含背板不含门",cfg.Depth);
                cfg.Check();
                XY dest=Locate(plan?"点顶视前沿，沿原图 X 对齐，向上拉深":"点侧视前沿，沿原图 Y 对齐，向右拉深");
                source.Draw(sheet,cfg,plan,dest.Along(!plan),cut);
            });
        }
        [CommandMethod("GTHX")] public void Horizontal(){Guides(1);}
        [CommandMethod("GTHY")] public void Vertical(){Guides(2);}
        void Guides(int mode){
            Start(()=>{
                XY o=Locate("点构造线通过点");
                if(mode==0)sheet.Guide(o,Locate("点方向",o));
                if((mode&1)>0)sheet.Guide(o,new XY(o.X+1,o.Y));
                if((mode&2)>0)sheet.Guide(o,new XY(o.X,o.Y+1));
            });
        }
        [CommandMethod("GTHZ")] public void Place(){Annotate(false);}
        [CommandMethod("GTHZI")] public void FreeText(){Annotate(true);}
        void Annotate(bool type) {
            Start(()=>{
                string msg=Session.LastText;
                if(type){
                    var line=Input.GetString(new PromptStringOptions("\n常用说明 "){AllowSpaces=true});
                    Confirm(line.Status);msg=line.StringResult.Trim();
                }
                XY at=Locate("放置「"+msg+"」的中心");
                sheet.Text(at,msg,cfg.PrintHeight);
                while(sheet.Captions.Count<500){
                    var answer=Input.GetPoint(new PromptPointOptions("\n继续点放，回车写入，Esc 取消整批 "){AllowNone=true});
                    if(answer.Status==PromptStatus.None)break;
                    Confirm(answer.Status);
                    sheet.Text(new XY(answer.Value.X,answer.Value.Y),msg,cfg.PrintHeight);
                }
                Session.LastText=msg;
            });
        }
    }
}
