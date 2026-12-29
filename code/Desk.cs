using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Data;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace GuiTu {
    public static class Symbols {
        public static SolidColorBrush Brush(string hex){
            var value=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            value.Freeze();return value;
        }
        public static DrawingImage Render(int number) {
            var pic=new DrawingGroup();
            using(var pen=pic.Open()){
                pen.DrawRoundedRectangle(Brush(number==0?"#00786E":"#235169"),new Pen(Brush("#5CBEB8"),.8),
                    new Rect(.5,.5,31,31),5,5);
                var stroke=new Pen(Brush("#F4FEFF"),1.55){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                pen.DrawGeometry(null,stroke,Geometry.Parse(Group.All[number].Symbol));
            }
            var image=new DrawingImage(pic);image.Freeze();return image;
        }
    }
    public sealed class Desk : UserControl {
        static readonly Brush Ink=Symbols.Brush("#173347"),Teal=Symbols.Brush("#006F64"),Pale=Symbols.Brush("#EFF4F6"),
            Hint=Symbols.Brush("#526B79"),Light=Symbols.Brush("#CBDBE2"),Paper=Brushes.White;
        readonly List<Button> nav=new List<Button>();
        readonly List<StackPanel> pages=new List<StackPanel>();
        readonly Dictionary<string,TextBox> fields=new Dictionary<string,TextBox>();
        readonly Dictionary<string,CheckBox> ticks=new Dictionary<string,CheckBox>();
        readonly ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly TextBlock status=Para("",Hint,12), sizes=Para("",Brushes.White,12), readout=Para("",Ink,12);
        readonly WrapPanel library=new WrapPanel();
        readonly Canvas figure=new Canvas{Width=96,Height=134};
        readonly TextBox lines=new TextBox{Height=156,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(6)};
        readonly Action<Preferences> apply;
        readonly Action<string,string> launch;
        bool dirty;
        public int Selected {get;private set;}
        public Desk(Preferences p,Action<Preferences> save,Action<string,string> invoke) {
            apply=save;launch=invoke;
            FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=13;
            Background=Pale;Foreground=Ink;UseLayoutRounding=true;
            var layout=new DockPanel();Content=layout;
            var head=new StackPanel{Margin=new Thickness(15,11,10,11)};
            head.Children.Add(Para("柜体绘图",Paper,20,true));
            sizes.Margin=new Thickness(0,4,0,0);head.Children.Add(sizes);
            var band=new Border{Background=Ink,Child=head};DockPanel.SetDock(band,Dock.Top);layout.Children.Add(band);
            var tabs=new UniformGrid{Rows=2,Columns=4,Margin=new Thickness(8,8,8,3)};
            DockPanel.SetDock(tabs,Dock.Top);layout.Children.Add(tabs);
            var foot=new StackPanel{Margin=new Thickness(10,6,10,8)};
            DockPanel.SetDock(foot,Dock.Bottom);layout.Children.Add(foot);
            var submit=ButtonFor("保存参数和词库",()=>Remember(),true);
            submit.Tag="save";foot.Children.Add(submit);
            status.Margin=new Thickness(4,4,4,0);status.MinHeight=32;foot.Children.Add(status);
            layout.Children.Add(scroll);
            for(int i=0;i<Group.All.Length;i++){
                int index=i;
                var link=ButtonFor(Group.All[i].Label,()=>Select(index),false);
                link.FontSize=12;link.Padding=new Thickness(0,4,0,4);link.Tag="nav"+i;
                tabs.Children.Add(link);nav.Add(link);
                pages.Add(Build(i,p));
            }
            foreach(var f in fields.Values)f.TextChanged+=(s,e)=>Changed();
            lines.TextChanged+=(s,e)=>Changed();
            foreach(var check in ticks.Values)check.Click+=(s,e)=>Changed();
            Select(0);ShowValues(p);Refresh();SetStatus("点功能按钮后，按 CAD 命令行提示操作。");
        }
        public void SetStatus(string message,bool error=false) {
            status.Text=message;status.Foreground=error?Symbols.Brush("#9A3715"):Hint;
        }
        public void Select(int i){
            Selected=i;scroll.Content=pages[i];scroll.ScrollToTop();
            for(int n=0;n<nav.Count;n++){
                nav[n].Background=n==i?Teal:Paper;nav[n].Foreground=n==i?Paper:Ink;
                nav[n].BorderBrush=n==i?Teal:Light;
            }
        }
        static TextBlock Para(string label,Brush color,double size,bool strong=false) {
            return new TextBlock{Text=label,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap,
                FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
        }
        static ControlTemplate ButtonSkin(){
            var frame=new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));
            foreach(var x in new[]{Border.BackgroundProperty,Border.BorderBrushProperty,Border.BorderThicknessProperty,Border.PaddingProperty})
                frame.SetBinding(x,new Binding(x.Name){RelativeSource=RelativeSource.TemplatedParent});
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
            content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
            frame.AppendChild(content);
            var template=new ControlTemplate(typeof(Button)){VisualTree=frame};
            var hover=new Trigger{Property=IsMouseOverProperty,Value=true};
            hover.Setters.Add(new Setter(BorderBrushProperty,Symbols.Brush("#16ADA1")));
            hover.Setters.Add(new Setter(OpacityProperty,.87));template.Triggers.Add(hover);
            var down=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};
            down.Setters.Add(new Setter(OpacityProperty,.65));template.Triggers.Add(down);
            return template;
        }
        static readonly ControlTemplate Buttons=ButtonSkin();
        Button ButtonFor(object text,Action run,bool accent) {
            var b=new Button{Template=Buttons,Content=text,Padding=new Thickness(6,5,6,5),Margin=new Thickness(2),
                Background=accent?Teal:Paper,Foreground=accent?Paper:Ink,MinHeight=33,Cursor=System.Windows.Input.Cursors.Hand,
                BorderThickness=new Thickness(1),BorderBrush=accent?Teal:Light,HorizontalContentAlignment=HorizontalAlignment.Center};
            b.Click+=(s,e)=>{try{run();}catch(Exception ex){SetStatus(ex.Message,true);}};
            return b;
        }
        void Header(StackPanel target,string text) {
            var title=Para(text,Teal,13,true);title.Margin=new Thickness(3,12,3,4);target.Children.Add(title);
        }
        void Value(Panel target,string key,double initial) {
            var result=new StackPanel{Margin=new Thickness(3,2,3,4)};
            var label=Para(key,Hint,12);label.Margin=new Thickness(0,0,0,3);result.Children.Add(label);
            var editor=new TextBox{Text=Preferences.Num(initial),Padding=new Thickness(6,4,6,4),
                FontSize=14,Foreground=Ink,Background=Paper,BorderBrush=Light,MaxLength=12,Tag=key};
            fields.Add(key,editor);result.Children.Add(editor);target.Children.Add(result);
        }
        void Toggle(Panel target,string key,bool initial) {
            var b=new CheckBox{Content=key,IsChecked=initial,Margin=new Thickness(4,8,0,7),Foreground=Ink,VerticalContentAlignment=VerticalAlignment.Center};
            target.Children.Add(b);ticks.Add(key,b);
        }
        UniformGrid Two(StackPanel target) {
            var pair=new UniformGrid{Columns=2};target.Children.Add(pair);return pair;
        }
        StackPanel Build(int i,Preferences p) {
            var g=Group.All[i];
            var page=new StackPanel{Margin=new Thickness(9,6,9,10)};
            var title=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(3,3,0,8)};
            title.Children.Add(new Image{Source=Symbols.Render(i),Width=26,Height=26});
            title.Children.Add(Para("  "+g.Label,Ink,16,true));page.Children.Add(title);
            var desc=Para(g.Help,Hint,12);desc.Margin=new Thickness(3,1,3,8);desc.LineHeight=19;page.Children.Add(desc);
            if(i==0){
                var dims=Two(page);
                Value(dims,"总宽",p.Width);Value(dims,"总高",p.Height);
                Value(dims,"顶封高",p.Cap);Value(dims,"踢脚高",p.Kick);
                Value(dims,"左收口宽",p.ScribeL);Value(dims,"右收口宽",p.ScribeR);
                Toggle(dims,"左见光板",p.FinishL);Toggle(dims,"右见光板",p.FinishR);
                var preview=new DockPanel{Margin=new Thickness(6)};
                DockPanel.SetDock(figure,Dock.Left);preview.Children.Add(figure);readout.Margin=new Thickness(10,0,2,0);
                preview.Children.Add(readout);
                page.Children.Add(new Border{Background=Paper,CornerRadius=new CornerRadius(4),Child=preview,Margin=new Thickness(2,2,2,7)});
            }
            if(i==1){
                Header(page,"门板上下预留默认值");
                var reserves=Two(page);
                Value(reserves,"门板上预留",p.DoorTop);Value(reserves,"门板下预留",p.DoorBottom);
                page.Children.Add(Para("画门板时还会再问一次，回车用这里的值；填 0 表示与覆盖范围齐平。",Hint,12));
            }
            if(i==3){
                Header(page,"默认铰链位置");
                var guards=Two(page);Toggle(guards,"加左挡板",(p.Guards&1)>0);Toggle(guards,"加右挡板",(p.Guards&2)>0);
                Value(page,"单侧避让总宽（含挡板）",p.HingeReserve);
                page.Children.Add(Para("挡板厚度等于柜体板厚。避让总宽可加大，实际尺寸请核对铰链和轨道。",Hint,12));
            }
            if(i==6){
                page.Children.Add(library);FillPhrases(p);
            }
            if(i==7){
                var dims=Two(page);
                Value(dims,"柜体板厚",p.Board);Value(dims,"背板厚（0 无）",p.Rear);
                Value(dims,"柜体总深",p.Depth);Value(dims,"门抽面缝",p.Gap);
                Value(dims,"文字高度",p.PrintHeight);
                Header(page,"参数保存在当前 Windows 用户下");
                page.Children.Add(Para("视图按柜深扣除一次背厚。绘图前请使用毫米制、世界坐标系和模型空间。",Hint,12));
            }
            if(g.Tools.Length>0){
                Header(page,"绘图命令");
                var buttons=Two(page);
                foreach(var tool in g.Tools){
                    var t=tool;
                    var action=ButtonFor(t.Label,()=>Dispatch(t.Code,null,t.Hint),tool==g.Tools[0]);
                    action.Tag=t.Code;action.ToolTip=t.Code+"   "+t.Hint;buttons.Children.Add(action);
                }
            }
            if(i==6){
                Header(page,"编辑常用说明  ·  每行一句");
                lines.Text=String.Join(Environment.NewLine,p.Phrases);page.Children.Add(lines);
            }
            if(i==2 || i==4 || i==5 || i==1){
                foreach(var t in g.Tools){
                    Header(page,t.Label+"    "+t.Code);
                    var note=Para(t.Hint,Hint,12);note.Margin=new Thickness(3,0,3,4);page.Children.Add(note);
                }
            }
            return page;
        }
        void FillPhrases(Preferences p) {
            library.Children.Clear();
            foreach(string entry in p.Phrases){
                string word=entry;
                var b=ButtonFor(new TextBlock{Text=word,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=238},
                    ()=>Dispatch("GTHZ",word,"点文字中心，回车完成。"),false);
                b.Tag="phrase";b.ToolTip=entry;library.Children.Add(b);
            }
        }
        double Parse(string key) {
            double n;
            Preferences.Require(Double.TryParse(fields[key].Text.Trim(),NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out n),"请用数字填写“"+key+"”。");
            return n;
        }
        bool On(string id){return ticks[id].IsChecked==true;}
        Preferences Snapshot() {
            var p=new Preferences{
                Width=Parse("总宽"),Height=Parse("总高"),Cap=Parse("顶封高"),Kick=Parse("踢脚高"),
                ScribeL=Parse("左收口宽"),ScribeR=Parse("右收口宽"),FinishL=On("左见光板"),FinishR=On("右见光板"),
                Board=Parse("柜体板厚"),Rear=Parse("背板厚（0 无）"),Depth=Parse("柜体总深"),Gap=Parse("门抽面缝"),
                PrintHeight=Parse("文字高度"),DoorTop=Parse("门板上预留"),DoorBottom=Parse("门板下预留"),HingeReserve=Parse("单侧避让总宽（含挡板）"),Guards=(On("加左挡板")?1:0)+(On("加右挡板")?2:0),
                Phrases=lines.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Select(s=>s.Trim()).Where(s=>s.Length>0).Distinct().ToArray()};
            p.Check();
            return p;
        }
        void ShowValues(Preferences p){
            sizes.Text="板 "+Preferences.Num(p.Board)+"     背 "+Preferences.Num(p.Rear)+"     深 "+Preferences.Num(p.Depth)+"     缝 "+Preferences.Num(p.Gap)+"   mm";
        }
        void Changed(){
            dirty=true;
            SetStatus("有改动。点保存或使用面板绘图按钮后生效。");
            Refresh();
        }
        void Refresh(){
            figure.Children.Clear();
            try {
                var p=Snapshot();
                var cab=new Cabinet(p,new Span2(0,0,p.Width,p.Height));
                var draft=new Sheet();cab.Frame(draft);
                double factor=Math.Min(88/p.Width,126/p.Height),ox=(96-factor*p.Width)/2,oy=(134-factor*p.Height)/2;
                foreach(var piece in draft.Parts){
                    var r=piece.Bounds;
                    var color=piece.Job==Role.Post || piece.Job==Role.Deck?Ink:piece.Job==Role.Finish?Teal:Symbols.Brush("#C4791A");
                    var block=new Rectangle{Width=Math.Max(1.2,r.W*factor),Height=Math.Max(1.2,r.H*factor),Fill=color};
                    Canvas.SetLeft(block,ox+r.X*factor);Canvas.SetTop(block,oy+(p.Height-r.EndY)*factor);figure.Children.Add(block);
                }
                readout.Text="柜身尺寸 / mm\n"+Preferences.Num(cab.Body.W)+" × "+Preferences.Num(cab.Body.H)+
                    "\n\n内部净空 / mm\n"+Preferences.Num(cab.Opening.W)+" × "+Preferences.Num(cab.Opening.H);
            } catch(ArgumentException e){readout.Text=e.Message;}
        }
        void Remember(){
            var p=Snapshot();
            var cab=new Cabinet(p,new Span2(0,0,p.Width,p.Height));
            apply(p);dirty=false;ShowValues(p);FillPhrases(p);
            SetStatus("已保存。"+cab.Summary());
        }
        void Dispatch(string cmd,string text,string note){
            if(dirty)Remember();
            launch(cmd,text);SetStatus(cmd+"  "+note);
        }
    }
}
