using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GuiTu;
using Group=GuiTu.Group;

static class RunChecks {
    static int hits;
    static void Check(bool ok,string label) {
        if(!ok)throw new Exception(label);
        hits++;
    }
    static void Equal(double a,double b,string label){
        Check(Math.Abs(a-b)<1e-6,label+" expected "+b+" got "+a);
    }
    static void Invalid(Action test,string label){
        try{test();}catch(ArgumentException){hits++;return;}
        throw new Exception("Did not reject "+label);
    }
    static void Models(){
        Check(typeof(Preferences).Assembly.Location==Path.GetFullPath("output/GuiTu2023.dll"),"actual library under test");
        var p=new Preferences();
        var full=new Span2(-424,105,900,2400);
        var cab=new Cabinet(p,full);
        var s=new Sheet();cab.Frame(s);
        Check(s.Parts.Count==6,"two sides, caps, decks");
        Equal(cab.Opening.W,864,"clear width");
        Equal(cab.Opening.H,2234,"clear height");
        Equal(cab.Opening.Y,203,"offset");
        Equal(s.Parts.Sum(x=>x.Bounds.H*x.Bounds.W)+cab.Opening.W*cab.Opening.H,full.W*full.H,"frame coverage");
        Invalid(()=>new Cabinet(p,new Span2(0,0,36,2000)),"too narrow");
        Invalid(()=>new Cabinet(p,new Span2(0,0,900,150)),"too low");
        Invalid(()=>new Preferences{Depth=27}.Check(),"no depth");
        Invalid(()=>new Preferences{Board=double.NaN}.Check(),"nan");
        Invalid(()=>PanelWork.Shelf(s,p,cab.Opening,2217,false),"shelf overflow");
        Invalid(()=>PanelWork.Inner(s,p,cab.Opening,3,2,10),"insufficient reserve");
        Invalid(()=>PanelWork.Inner(s,p,new Span2(0,0,50,500),3,3,36),"guards overlap");
        Invalid(()=>PanelWork.Fronts(s,p,new Span2(0,0,30,30),30,Role.Door),"gap");
        Invalid(()=>PanelWork.Split(s,p,new Span2(0,0,50,50),3,false),"too many shelves");
        Invalid(()=>s.Guide(full.Mid,full.Mid),"coincident");
        var r=Span2.Between(new XY(800,1200),new XY(200,300));
        for(int g=0;g<4;g++){
            var inside=new Sheet();
            PanelWork.Inner(inside,p,r,3,g,36);
            int expected=(g&1)+((g&2)/2);
            Check(inside.Parts.Count(a=>a.Job==Role.Guard)==expected,"guard count");
            Check(inside.Captions.Count==3,"inside texts");
            foreach(var f in inside.Parts.Where(x=>x.Job==Role.Inside)){
                Equal(f.Bounds.W,596-36*expected,"inner width");
                Equal(f.Bounds.X,202+36*(g&1),"inner start");
                Equal(f.Bounds.H,(900-8)/3.0,"inner height");
            }
            foreach(var f in inside.Parts.Where(x=>x.Job==Role.Guard))Equal(f.Bounds.W,18,"guard thickness");
        }
        var shelf=new Sheet();
        PanelWork.Shelf(shelf,p,r,250,true);PanelWork.Shelf(shelf,p,r,350,false);
        Equal(shelf.Parts[0].Bounds.EndY,950,"top clearance");
        Equal(shelf.Parts[1].Bounds.Y,650,"bottom clearance");
        var generator=new Random(42);
        for(int i=0;i<140;i++){
            var q=new Preferences{FinishL=(i&1)!=0,FinishR=(i&2)!=0,Board=generator.Next(12,26),Gap=i%5,
                Cap=generator.Next(0,101),Kick=generator.Next(0,131),ScribeL=generator.Next(0,61),ScribeR=generator.Next(0,61)};
            var area=new Span2(generator.Next(-800,0),generator.Next(-100,500),generator.Next(700,3000),generator.Next(850,2800));
            var frame=new Cabinet(q,area);var drawing=new Sheet();frame.Frame(drawing);
            Equal(drawing.Parts.Sum(x=>x.Bounds.W*x.Bounds.H)+frame.Opening.W*frame.Opening.H,area.W*area.H,"area conservation");
            Check(drawing.Parts.All(x=>x.Bounds.X>=area.X && x.Bounds.EndX<=area.EndX && x.Bounds.Y>=area.Y && x.Bounds.EndY<=area.EndY),"bounds");
            int n=generator.Next(1,11);
            foreach(bool horizontal in new[]{true,false}){
                var test=new Sheet();
                double unit=PanelWork.Split(test,q,frame.Opening,n,horizontal);
                Equal(n*q.Board+unit*(n+1),horizontal?frame.Opening.W:frame.Opening.H,"subdivision");
                double panel=PanelWork.Fronts(test,q,frame.Body,n,horizontal?Role.Door:Role.Drawer);
                Equal(panel*n+(n+1)*q.Gap,horizontal?frame.Body.W:frame.Body.H,"gap sum");
            }
        }
        var four=ViewSource.Four(p,full,2);
        Check(four.Captions.Count==4 && four.Parts.Count(x=>x.Job==Role.Door)==2,"four views");
        var raw=new ViewSource();raw.RawLine(new XY(10,0),new XY(10,800));raw.RawLine(new XY(28,150),new XY(28,1300));
        raw.RawRectangle(new Span2(888,0,18,800),18);
        var plan=new Sheet();raw.Draw(plan,p,true,2220,400);
        Check(plan.Parts.Count==3,"raw line match");
        Equal(plan.Parts[0].Bounds.H,541,"net depth");
        Equal(plan.Parts.Last().Bounds.H,9,"back thickness");
        Equal(plan.Parts.Last().Bounds.EndY,2770,"total depth");
        var end=new Sheet();var source=new ViewSource();source.Boards.AddRange(s.Parts);
        source.Boards.Add(new Part(Role.Deck,new Span2(-200,400,300,18)));
        source.Draw(end,p,false,1600,-100);
        Equal(end.Parts.Count,6,"side shelf");
        Equal(end.Parts.Last().Bounds.W,9,"side rear");
        Equal(end.Parts.Last().Bounds.EndX,2150,"side depth");
        var other=new Sheet();source.Draw(other,p,false,0,150);
        Equal(other.Parts.Count,5,"other bay missing shelf");
        Invalid(()=>source.Draw(other,p,false,0,3000),"off cut");
        var noBack=new Sheet();source.Draw(noBack,new Preferences{Rear=0},true,0,null);
        Check(noBack.Parts.Count==2 && noBack.Strokes.Count==2,"no back plan");
        Invalid(()=>new ViewSource().Draw(s,p,false,0,null),"empty");
        var none=new ViewSource();none.RawLine(new XY(0,0),new XY(0,100));none.RawLine(new XY(18,101),new XY(18,200));
        Invalid(()=>none.Draw(s,p,true,0,null),"edges with no common run");
        var prefsFile=Path.GetFullPath("tests/persistence.xml");
        var words=new Preferences{FinishL=true,Guards=1,Phrases=new[]{"背板 09","甲 & 乙","A < B"}};
        PersonalFile.Save(prefsFile,words);
        words.Gap=3.5;PersonalFile.Save(prefsFile,words);
        var copy=PersonalFile.Load(prefsFile);
        Check(copy.Phrases.SequenceEqual(words.Phrases) && copy.Gap==3.5 && copy.Guards==1 && copy.FinishL,"prefs round trip");
        Invalid(()=>PersonalFile.Save(prefsFile,new Preferences{Gap=-1}),"bad settings");
        Check(PersonalFile.Load(prefsFile).Gap==3.5,"failed settings do not overwrite");
        Console.WriteLine("Geometry, view projection and settings passed: "+hits);
    }
    static void Example() {
        var p=new Preferences{Width=1800,Height=2400,FinishL=true,ScribeR=30};
        var original=new Span2(0,0,p.Width,p.Height);
        var cab=new Cabinet(p,original);
        var frame=new Sheet();cab.Frame(frame);
        var space=cab.Opening;
        double clear=PanelWork.Split(frame,p,space,2,true);
        Equal(clear,560,"sample bay");
        var left=new Span2(space.X,space.Y,clear,space.H);
        var mid=new Span2(space.X+clear+18,space.Y,clear,space.H);
        var right=new Span2(mid.EndX+18,space.Y,clear,space.H);
        Equal(PanelWork.Split(frame,p,left,3,false),545,"sample shelves");
        PanelWork.Shelf(frame,p,mid,600,false);
        PanelWork.Shelf(frame,p,right,400,true);
        PanelWork.Inner(frame,p,new Span2(mid.X,mid.Y,mid.W,600),3,3,36);
        Equal(frame.Parts.First(f=>f.Job==Role.Inside).Bounds.W,484,"sample drawers");
        var source=new ViewSource();source.Boards.AddRange(frame.Parts);
        source.Draw(frame,p,true,2700,1050);
        source.Draw(frame,p,false,2100,left.Mid.X);
        new Cabinet(p,new Span2(2950,0,1800,2400)).Facade(frame,3);
        frame.Text(new XY(900,-133),"正视结构图",54);
        frame.Text(new XY(2375,-133),"侧视图",54);
        frame.Text(new XY(3850,-133),"正视门板图",54);
        frame.Text(new XY(900,2562),"顶视图",54);
        frame.Text(new XY(3850,3060),"1800 × 2400 × 550 mm",68);
        frame.Text(new XY(3850,2880),"18 mm 柜板   /   9 mm 背板",46);
        var lines=new List<string>();
        foreach(var part in frame.Parts){
            var b=part.Bounds;lines.Add(String.Join("\t","P",part.Job,b.X,b.Y,b.EndX,b.EndY));
        }
        foreach(var l in frame.Strokes)lines.Add(String.Join("\t","L",l.Projection?Role.View:Role.Swing,l.A.X,l.A.Y,l.B.X,l.B.Y));
        foreach(var t in frame.Captions)lines.Add(String.Join("\t","T","Text",t.At.X,t.At.Y,t.Height,t.Content));
        File.WriteAllLines("tests/specimen.tsv",lines,Encoding.UTF8);
        File.WriteAllLines("tests/commands.tsv",Group.All.SelectMany(g=>g.Tools.Select(t=>String.Join("\t",g.Label,t.Code,t.Label,t.Hint))),Encoding.UTF8);
        Console.WriteLine("Sample drawing records: "+lines.Count);
    }
    static IEnumerable<DependencyObject> Walk(DependencyObject root){
        yield return root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var e in Walk(VisualTreeHelper.GetChild(root,i)))yield return e;
    }
    static void Snapshot(FrameworkElement element,string file,int width,int height) {
        element.Measure(new Size(width,height));element.Arrange(new Rect(0,0,width,height));element.UpdateLayout();
        var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        image.Render(element);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using(var save=File.Create(file))png.Save(save);
    }
    static void Press(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    static void UserInterface(){
        var module=Assembly.ReflectionOnlyLoadFrom(Path.GetFullPath("output/GuiTu2023.dll"));
        var entries=module.GetCustomAttributesData();
        Check(entries.Single(a=>a.AttributeType.Name=="ExtensionApplicationAttribute").ConstructorArguments[0].Value.ToString()=="GuiTu.Entry","extension registered");
        var registered=entries.Where(a=>a.AttributeType.Name=="CommandClassAttribute")
            .SelectMany(a=>((Type)a.ConstructorArguments[0].Value).GetMethods())
            .SelectMany(m=>m.GetCustomAttributesData()).Where(a=>a.AttributeType.Name=="CommandMethodAttribute")
            .Select(a=>(string)a.ConstructorArguments[0].Value).ToList();
        var visible=Group.All.SelectMany(g=>g.Tools.Select(t=>t.Code)).ToList();
        Check(registered.Count==registered.Distinct().Count(),"duplicate command");
        Check(visible.Concat(new[]{"GTH","GTHSET","GTHRB"}).OrderBy(t=>t).SequenceEqual(registered.OrderBy(t=>t)),"all commands available");
        Console.WriteLine("Command registrations: "+registered.Count);
        var saved=new Preferences();
        string last="",phrase="";
        var desk=new Desk(saved,p=>saved=p,(cmd,word)=>{last=cmd;phrase=word;});
        for(int i=0;i<Group.All.Length;i++){
            desk.Select(i);
            Snapshot(desk,"tests/screen"+i+".png",390,824);
            var items=Walk(desk).OfType<Button>().ToList();
            Check(items.Count(b=>Convert.ToString(b.Tag).StartsWith("nav"))==8,"navigation");
            foreach(var tool in Group.All[i].Tools){
                var control=items.Single(b=>Convert.ToString(b.Tag)==tool.Code);
                last="";Press(control);Check(last==tool.Code,"dispatch "+tool.Code);
            }
            if(i==0){
                var width=Walk(desk).OfType<TextBox>().Single(b=>(string)b.Tag=="总宽");
                var save=items.First(b=>Convert.ToString(b.Tag)=="save");
                width.Text="25";Press(save);Check(saved.Width==900,"bad width not saved");
                width.Text="1800";Press(save);Check(saved.Width==1800,"width update");
            }
            if(i==6){
                Walk(desk).OfType<TextBox>().Single(b=>b.AcceptsReturn).Text="防潮板\n防潮板\n隐藏拉手";
                Press(items.Single(b=>Convert.ToString(b.Tag)=="save"));
                desk.UpdateLayout();Check(saved.Phrases.Length==2,"phrase update");
                Press(Walk(desk).OfType<Button>().Last(b=>Convert.ToString(b.Tag)=="phrase"));
                Check(phrase=="隐藏拉手" && last=="GTHZ","phrase dispatch");
            }
        }
        Console.WriteLine("WPF palette, all eight sections and button routing passed: "+hits);
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Ribbon(){
        string code="";int page=-1;
        var bar=TopBar.Create(k=>page=k,t=>code=t);
        Check(bar.Panels.Count==8,"ribbon panels");
        for(int i=0;i<8;i++){
            var controls=bar.Panels[i].Source.Items;
            var large=(Autodesk.Windows.RibbonButton)controls[0];
            large.CommandHandler.Execute(null);Check(page==i && large.LargeImage!=null,"ribbon navigation");
            if(controls.Count<2)continue;
            var panel=(Autodesk.Windows.RibbonRowPanel)controls[1];
            int j=0;
            foreach(var b in panel.Items.OfType<Autodesk.Windows.RibbonButton>()){
                b.CommandHandler.Execute(b.CommandParameter);
                Check(code==Group.All[i].Tools[j++].Code,"ribbon command");
            }
            Check(j==Math.Min(3,Group.All[i].Tools.Length),"button count");
        }
        Console.WriteLine("AutoCAD AdWindows ribbon object and click handlers passed.");
    }
    [STAThread]
    static int Main(string[] args){
        try{
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=(obj,a)=>{
                string full=Path.Combine(args[0],new AssemblyName(a.Name).Name+".dll");
                return File.Exists(full)?Assembly.ReflectionOnlyLoadFrom(full):Assembly.ReflectionOnlyLoad(a.Name);
            };
            AppDomain.CurrentDomain.AssemblyResolve+=(obj,a)=>{
                string name=new AssemblyName(a.Name).Name;
                string full=Path.Combine(name=="GuiTu2023"?Path.GetFullPath("output"):args[0],name+".dll");
                return File.Exists(full)?Assembly.LoadFrom(full):null;
            };
            Models();Example();UserInterface();Ribbon();
            Console.WriteLine("PASS "+hits);
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
