using System;
using System.Collections.Generic;
using System.Linq;

namespace GuiTu {
    // All distances are millimetres. A span always has an explicit origin and positive size.
    public struct XY {
        public readonly double X,Y;
        public XY(double x,double y){X=x;Y=y;}
        public double Along(bool horizontal){return horizontal ? X : Y;}
    }
    public struct Span2 {
        public readonly double X,Y,W,H;
        public double EndX { get {return X+W;} }
        public double EndY { get {return Y+H;} }
        public XY Mid { get {return new XY(X+W/2,Y+H/2);} }
        public Span2(double x,double y,double width,double height) {
            Preferences.Require(width>=.01 && height>=.01 && width<=1000000 && height<=1000000,
                "有效宽高必须为正，请检查选区、留缝和扣减。");
            X=x;Y=y;W=width;H=height;
        }
        public static Span2 Between(XY p,XY q){
            return new Span2(Math.Min(p.X,q.X),Math.Min(p.Y,q.Y),Math.Abs(p.X-q.X),Math.Abs(p.Y-q.Y));
        }
        public Span2 Trim(double l,double b,double r,double t) {
            return new Span2(X+l,Y+b,W-l-r,H-b-t);
        }
    }
    public enum Role {
        Post, Deck, Finish, Scribe, Cap, Kick, Back, Guard,
        Door, Drawer, Inside, Swing, View, Text, Construction, Dimension
    }
    public struct Part {
        public readonly Role Job;
        public readonly Span2 Bounds;
        public Part(Role role,Span2 bounds){Job=role;Bounds=bounds;}
    }
    public sealed class Stroke {
        public XY A,B;
        public bool Infinite,Projection;
    }
    public sealed class Dim {
        public XY A,B,At;
        public bool Horizontal;
        public double TextHeight;
    }
    public struct Edge {
        public readonly XY A,B;
        public Edge(XY a,XY b){A=a;B=b;}
    }
    public sealed class Caption {
        public XY At;
        public double Height;
        public string Content;
    }

    public sealed class Sheet {
        public readonly List<Part> Parts=new List<Part>();
        public readonly List<Stroke> Strokes=new List<Stroke>();
        public readonly List<Caption> Captions=new List<Caption>();
        public readonly List<Dim> Dims=new List<Dim>();
        public string Report="";
        public void Put(Role job,Span2 area){Parts.Add(new Part(job,area));}
        public void Text(XY at,string text,double height) {
            Preferences.Require(text!=null && text.Trim().Length>0 && text.Length<=100,"请提供 1 至 100 字的说明。");
            Captions.Add(new Caption{At=at,Content=text,Height=height});
        }
        public void Guide(XY origin,XY through) {
            Preferences.Require(Math.Abs(origin.X-through.X)+Math.Abs(origin.Y-through.Y)>.001,"构造线需要两个不同的点。");
            Strokes.Add(new Stroke{A=origin,B=through,Infinite=true});
        }
    }

    public class Cabinet {
        public readonly Span2 Envelope,Body,Opening;
        public readonly Preferences P;
        public Cabinet(Preferences options,Span2 total) {
            P=options.Duplicate(); P.Check();
            Envelope=total;
            double m=2*P.Board;
            Preferences.Require(total.W-P.LeftLoss-P.RightLoss>m+.01,"总宽不足以容纳两侧收口、见光板和侧板。");
            Preferences.Require(total.H-P.Kick-P.Cap>m+.01,"总高不足以容纳踢脚、顶封及顶底板。");
            Body=total.Trim(P.LeftLoss,P.Kick,P.RightLoss,P.Cap);
            Opening=Body.Trim(P.Board,P.Board,P.Board,P.Board);
        }
        public string Summary(){
            return "柜身 "+Preferences.Num(Body.W)+" × "+Preferences.Num(Body.H)+
                "    内空 "+Preferences.Num(Opening.W)+" × "+Preferences.Num(Opening.H)+" mm";
        }
        void Surround(Sheet target) {
            Span2 e=Envelope,b=Body;
            if(P.ScribeL>0)target.Put(Role.Scribe,new Span2(e.X,e.Y,P.ScribeL,e.H));
            if(P.ScribeR>0)target.Put(Role.Scribe,new Span2(e.EndX-P.ScribeR,e.Y,P.ScribeR,e.H));
            if(P.FinishL)target.Put(Role.Finish,new Span2(b.X-P.Board,e.Y,P.Board,e.H));
            if(P.FinishR)target.Put(Role.Finish,new Span2(b.EndX,e.Y,P.Board,e.H));
            if(P.Kick>0)target.Put(Role.Kick,new Span2(Opening.X,e.Y,Opening.W,P.Kick));
            if(P.Cap>0)target.Put(Role.Cap,new Span2(b.X,b.EndY,b.W,P.Cap));
        }
        public void Frame(Sheet target) {
            Surround(target);
            Span2 b=Body,e=Envelope;
            double t=P.Board;
            // Side panels run down to the floor, past the kick board.
            target.Put(Role.Post,new Span2(b.X,e.Y,t,b.EndY-e.Y));
            target.Put(Role.Post,new Span2(b.EndX-t,e.Y,t,b.EndY-e.Y));
            target.Put(Role.Deck,new Span2(Opening.X,b.Y,Opening.W,t));
            target.Put(Role.Deck,new Span2(Opening.X,Opening.EndY,Opening.W,t));
            target.Report=Summary();
        }
        public void Facade(Sheet target,int count) {
            Surround(target);
            PanelWork.Fronts(target,P,Body,count,Role.Door);
        }
    }

    public static class PanelWork {
        // top/bottom below zero mean "use the saved door reserve"; drawers keep the plain gap.
        public static double Fronts(Sheet target,Preferences p,Span2 area,int count,Role job,double top=-1,double bottom=-1) {
            Preferences.Limit(count,1,100,"面板数量");
            bool doors=job==Role.Door;
            double margin=p.Gap;
            double up=doors?(top>=0?top:p.DoorTop):margin;
            double down=doors?(bottom>=0?bottom:p.DoorBottom):margin;
            Preferences.Require(up>=0 && down>=0,"上下预留不能为负数。");
            Preferences.Require(area.H-up-down>=.01,"上下预留过大，门板没有高度。");
            double step=((doors ? area.W : area.H)-margin)/count;
            double size=step-margin;
            Preferences.Require(size>=.01 && (doors?area.H-up-down:area.W-2*margin)>=.01,"留缝后没有可用的面板尺寸。");
            for(int k=0;k<count;k++){
                double left=area.X+margin, baseY=area.Y+down;
                var f=doors?new Span2(left+step*k,baseY,size,area.H-up-down)
                           :new Span2(left,area.Y+margin+step*k,area.W-2*margin,size);
                target.Put(job,f);
                if(doors){
                    bool hingeAtLeft=(k%2==0);
                    var hinge=new XY(hingeAtLeft?f.X:f.EndX,f.Mid.Y);
                    double free=hingeAtLeft?f.EndX:f.X;
                    target.Strokes.Add(new Stroke{A=new XY(free,f.Y),B=hinge});
                    target.Strokes.Add(new Stroke{A=hinge,B=new XY(free,f.EndY)});
                } else {
                    target.Text(f.Mid,job==Role.Inside?"内抽":"抽屉",Math.Min(p.PrintHeight,Math.Min(f.H/3,f.W/4)));
                }
            }
            target.Report=count+(doors?" 扇，单门宽 ":" 抽，单面高 ")+Preferences.Num(size)+" mm"+(doors?"，单门高 "+Preferences.Num(area.H-up-down)+" mm，上预留 "+Preferences.Num(up)+" mm，下预留 "+Preferences.Num(down)+" mm。":"，面缝 "+Preferences.Num(margin)+" mm。");
            return size;
        }
        // The guard lies next to the drawer. An allowance larger than one board leaves a gap at the wall.
        public static void Inner(Sheet target,Preferences p,Span2 opening,int count,int guards,double reserve) {
            Preferences.Limit(guards,0,3,"挡板选项");
            bool left=(guards&1)!=0, right=(guards&2)!=0;
            if(guards!=0)Preferences.Limit(reserve,p.Board,500,"单侧避让总宽");
            double a=left?reserve:0,b=right?reserve:0;
            Preferences.Require(opening.W-a-b>2*p.Gap+.01,"净宽容纳不下所选挡板及面缝。");
            Span2 use=opening.Trim(a,0,b,0);
            Fronts(target,p,use,count,Role.Inside);
            if(left)target.Put(Role.Guard,new Span2(use.X-p.Board,use.Y,p.Board,use.H));
            if(right)target.Put(Role.Guard,new Span2(use.EndX,use.Y,p.Board,use.H));
            target.Report+=" 抽面宽 "+Preferences.Num(use.W-2*p.Gap)+" mm。";
        }
        public static double Split(Sheet target,Preferences p,Span2 opening,int boards,bool vertical) {
            Preferences.Limit(boards,1,99,"板数");
            double pitch=((vertical?opening.W:opening.H)+p.Board)/(boards+1);
            double space=pitch-p.Board;
            Preferences.Require(space>=.01,"板数过多，没有剩余净空。");
            for(int i=1;i<=boards;i++){
                double offset=i*pitch-p.Board;
                if(vertical)target.Put(Role.Post,new Span2(opening.X+offset,opening.Y,p.Board,opening.H));
                else target.Put(Role.Deck,new Span2(opening.X,opening.Y+offset,opening.W,p.Board));
            }
            target.Report=(boards+1)+" 格，每格净"+(vertical?"宽 ":"高 ")+Preferences.Num(space)+" mm。";
            return space;
        }
        public static void Shelf(Sheet target,Preferences p,Span2 opening,double clear,bool fromTop) {
            Preferences.Require(clear>=0 && clear+p.Board<=opening.H+.00001,"指定净高加板厚超过选区。");
            double baseY=fromTop?opening.EndY-clear-p.Board:opening.Y+clear;
            target.Put(Role.Deck,new Span2(opening.X,baseY,opening.W,p.Board));
            target.Report="下净高 "+Preferences.Num(baseY-opening.Y)+" mm，上净高 "+
                Preferences.Num(opening.EndY-baseY-p.Board)+" mm。";
        }
        public static void Post(Sheet target,Preferences p,Span2 opening,double clear) {
            Preferences.Require(clear>=0 && clear+p.Board<=opening.W+.00001,"指定净宽加板厚超过选区。");
            target.Put(Role.Post,new Span2(opening.X+clear,opening.Y,p.Board,opening.H));
            target.Report="左净宽 "+Preferences.Num(clear)+" mm，右净宽 "+
                Preferences.Num(opening.W-clear-p.Board)+" mm。";
        }
    }

    public static class Measure {
        const double E=.01;
        // Nearest axis-aligned boundaries around a point picked inside a compartment.
        public static Span2 SpaceAround(IEnumerable<Edge> lines,XY p) {
            double l=double.NaN,r=double.NaN,b=double.NaN,t=double.NaN;
            foreach(Edge e in lines){
                double x0=Math.Min(e.A.X,e.B.X),x1=Math.Max(e.A.X,e.B.X);
                double y0=Math.Min(e.A.Y,e.B.Y),y1=Math.Max(e.A.Y,e.B.Y);
                if(x1-x0<=.1 && y1-y0>E && p.Y>=y0-.1 && p.Y<=y1+.1){
                    double x=(e.A.X+e.B.X)/2;
                    if(x<p.X-E && (double.IsNaN(l)||x>l))l=x;
                    if(x>p.X+E && (double.IsNaN(r)||x<r))r=x;
                }else if(y1-y0<=.1 && x1-x0>E && p.X>=x0-.1 && p.X<=x1+.1){
                    double y=(e.A.Y+e.B.Y)/2;
                    if(y<p.Y-E && (double.IsNaN(b)||y>b))b=y;
                    if(y>p.Y+E && (double.IsNaN(t)||y<t))t=y;
                }
            }
            Preferences.Require(!(double.IsNaN(l)||double.IsNaN(r)||double.IsNaN(b)||double.IsNaN(t)),
                "没有找到完整的空间。请点在柜体净空里面，避开门面、标注和图框。");
            return new Span2(l,b,r-l,t-b);
        }
        static List<double> Merge(IEnumerable<double> input,double tol) {
            var sorted=input.OrderBy(v=>v).ToList();
            var merged=new List<double>();
            foreach(double v in sorted)
                if(merged.Count==0 || v-merged[merged.Count-1]>tol)merged.Add(v);
            return merged;
        }
        // Clear openings between board packs; board thickness itself is not dimensioned.
        static List<XY> ClearIntervals(IEnumerable<double> input,double lo,double hi,double thick) {
            var edges=Merge(input.Where(v=>v>=lo-.1 && v<=hi+.1),.05);
            var packs=new List<XY>();
            for(int j=0;j<edges.Count;j++){
                int k=j;while(k+1<edges.Count && edges[k+1]-edges[k]<=thick+.15)k++;
                packs.Add(new XY(edges[j],edges[k]));
                j=k;
            }
            var clear=new List<XY>();
            double cursor=lo;
            foreach(XY pack in packs){
                if(pack.X-cursor>E)clear.Add(new XY(cursor,pack.X));
                cursor=Math.Max(cursor,pack.Y);
            }
            if(hi-cursor>E)clear.Add(new XY(cursor,hi));
            return clear;
        }
        // side: 0 top, 1 bottom, 2 left, 3 right. Only that direction is drawn.
        public static void Annotate(Sheet target,Preferences p,Span2 u,IEnumerable<Edge> lines,int side) {
            var xs=new List<double>();var ys=new List<double>();
            foreach(Edge e in lines){
                double x0=Math.Min(e.A.X,e.B.X),x1=Math.Max(e.A.X,e.B.X);
                double y0=Math.Min(e.A.Y,e.B.Y),y1=Math.Max(e.A.Y,e.B.Y);
                if(x1-x0<=.1 && y1-y0>E){
                    double x=(e.A.X+e.B.X)/2;
                    if(x>=u.X-.1 && x<=u.EndX+.1 && y1>u.Y+.1 && y0<u.EndY-.1)xs.Add(x);
                }else if(y1-y0<=.1 && x1-x0>E){
                    double y=(e.A.Y+e.B.Y)/2;
                    if(y>=u.Y-.1 && y<=u.EndY+.1 && x1>u.X+.1 && x0<u.EndX-.1)ys.Add(y);
                }
            }
            double near=2.2*p.PrintHeight,far=5*p.PrintHeight;
            if(side==0 || side==1){
                var cx=ClearIntervals(xs,u.X,u.EndX,p.Board);
                double edge=side==0?u.EndY:u.Y,sign=side==0?1:-1;
                foreach(XY seg in cx)
                    target.Dims.Add(new Dim{A=new XY(seg.X,edge),B=new XY(seg.Y,edge),
                        At=new XY(seg.X,edge+sign*near),Horizontal=true,
                        TextHeight=Math.Min(p.PrintHeight,(seg.Y-seg.X)/5)});
                target.Dims.Add(new Dim{A=new XY(u.X,edge),B=new XY(u.EndX,edge),
                    At=new XY(u.X,edge+sign*(cx.Count>0?far:near)),Horizontal=true,TextHeight=p.PrintHeight});
                target.Report="一键标注完成："+(side==0?"上方":"下方")+"横向净空 "+cx.Count+
                    " 段，总宽 "+Preferences.Num(u.W)+" mm。板厚不标注。";
            }else{
                var cy=ClearIntervals(ys,u.Y,u.EndY,p.Board);
                double edge=side==2?u.X:u.EndX,sign=side==2?-1:1;
                foreach(XY seg in cy)
                    target.Dims.Add(new Dim{A=new XY(edge,seg.X),B=new XY(edge,seg.Y),
                        At=new XY(edge+sign*near,seg.X),Horizontal=false,
                        TextHeight=Math.Min(p.PrintHeight,(seg.Y-seg.X)/5)});
                target.Dims.Add(new Dim{A=new XY(edge,u.Y),B=new XY(edge,u.EndY),
                    At=new XY(edge+sign*(cy.Count>0?far:near),u.Y),Horizontal=false,TextHeight=p.PrintHeight});
                target.Report="一键标注完成："+(side==2?"左侧":"右侧")+"纵向净空 "+cy.Count+
                    " 段，总高 "+Preferences.Num(u.H)+" mm。板厚不标注。";
            }
        }
    }
}
