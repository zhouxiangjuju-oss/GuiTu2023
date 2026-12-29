using System;
using System.Collections.Generic;
using System.Linq;

namespace GuiTu {
    // Project into local coordinates (along front, distance from front).
    // For a plan the along-axis is X. For an end view the along-axis is Y.
    public sealed class ViewSource {
        const double Eps=.005;
        public readonly List<Part> Boards=new List<Part>();
        public readonly List<Stroke> Plain=new List<Stroke>();

        public void RawRectangle(Span2 r,double thickness) {
            if(Math.Abs(r.W-thickness)<Eps && r.H>thickness)Boards.Add(new Part(Role.Post,r));
            else if(Math.Abs(r.H-thickness)<Eps && r.W>thickness)Boards.Add(new Part(Role.Deck,r));
            else {
                XY a=new XY(r.X,r.Y),b=new XY(r.EndX,r.Y),c=new XY(r.EndX,r.EndY),d=new XY(r.X,r.EndY);
                RawLine(a,b);RawLine(b,c);RawLine(c,d);RawLine(d,a);
            }
        }
        public void RawLine(XY start,XY end) {
            if(Math.Abs(start.X-end.X)<=Eps || Math.Abs(start.Y-end.Y)<=Eps)
                Plain.Add(new Stroke{A=start,B=end});
        }
        struct Interval {
            public double Lo,Hi;
            public Interval(double a,double b){Lo=Math.Min(a,b);Hi=Math.Max(a,b);}
            public bool Contains(double pos){return pos>=Lo-Eps && pos<=Hi+Eps;}
            public bool Touches(Interval b){return Math.Min(b.Hi,Hi)-Math.Max(b.Lo,Lo)>Eps;}
        }
        static Interval Range(Span2 r,bool x) {
            return x ? new Interval(r.X,r.EndX) : new Interval(r.Y,r.EndY);
        }
        static bool Structural(Role role) {
            return role==Role.Post || role==Role.Deck || role==Role.Guard;
        }
        static bool Along(Role role,bool plan) {
            return plan ? role==Role.Post || role==Role.Guard : role==Role.Deck;
        }
        // Only edge pairs with a common run can represent the same board.
        List<Interval> MatchLines(bool plan,double thickness,double? at) {
            var edges=Plain.Where(s=>Math.Abs(s.A.Along(plan)-s.B.Along(plan))<Eps)
                .Select(s=>new {Pos=s.A.Along(plan),Run=new Interval(s.A.Along(!plan),s.B.Along(!plan))})
                .Where(e=>!at.HasValue || e.Run.Contains(at.Value)).OrderBy(e=>e.Pos).ToList();
            Preferences.Require(edges.Count<=4000,"选区过大，请只框选一组结构。");
            var found=new List<Interval>();
            for(int i=0;i<edges.Count;i++){
                var near=edges[i];
                for(int j=i+1;j<edges.Count;j++){
                    double distance=edges[j].Pos-near.Pos;
                    if(distance>thickness+Eps)break;
                    if(Math.Abs(distance-thickness)<=Eps && edges[j].Run.Touches(near.Run)){
                        found.Add(new Interval(near.Pos,edges[j].Pos));break;
                    }
                }
            }
            return found;
        }
        public void Draw(Sheet dst,Preferences p,bool plan,double front,double? cut) {
            p.Check();
            var strips=new List<Interval>();
            var full=new List<Interval>();
            var trim=new List<Interval>();
            if(Boards.Any(b=>Structural(b.Job)) && cut.HasValue){
                Preferences.Require(Boards.Any(b=>Structural(b.Job) && Range(b.Bounds,!plan).Contains(cut.Value)),
                    "剖切点未经过所选柜身。");
            }
            foreach(Part b in Boards){
                Interval axis=Range(b.Bounds,plan);
                if(Along(b.Job,plan)){
                    if(!cut.HasValue || Range(b.Bounds,!plan).Contains(cut.Value))strips.Add(axis);
                } else if(plan && b.Job==Role.Finish)full.Add(axis);
                else if(plan?b.Job==Role.Scribe:(b.Job==Role.Cap || b.Job==Role.Kick))trim.Add(axis);
            }
            if(Plain.Count>0)strips.AddRange(MatchLines(plan,p.Board,cut));
            Preferences.Require(strips.Count>0,plan?
                "找不到竖板，请选完整结构，普通线需两条相距一个板厚的竖边。":
                "找不到横板，请选完整结构，普通线需两条相距一个板厚的横边。");
            double low=strips.Min(s=>s.Lo),high=strips.Max(s=>s.Hi);
            var body=Boards.Where(b=>Structural(b.Job)).Select(b=>Range(b.Bounds,plan)).ToArray();
            if(body.Length>0){low=Math.Min(low,body.Min(b=>b.Lo));high=Math.Max(high,body.Max(b=>b.Hi));}
            Func<double,double,XY> pt=(x,y)=>plan ? new XY(x,front+y) : new XY(front+y,x);
            var seen=new HashSet<Tuple<double,double,double,double>>();
            Action<Interval,double,double> project=(area,start,end)=>{
                var signature=Tuple.Create(Math.Round(area.Lo,4),Math.Round(area.Hi,4),start,end);
                if(seen.Add(signature))dst.Put(Role.View,Span2.Between(pt(area.Lo,start),pt(area.Hi,end)));
            };
            foreach(Interval bar in strips)project(bar,0,p.Depth-p.Rear);
            foreach(Interval side in full)project(side,0,p.Depth);
            foreach(Interval facing in trim)project(facing,0,p.Board);
            if(p.Rear>0)project(new Interval(low,high),p.Depth-p.Rear,p.Depth);
            // Fill open runs only, without drawing over the short ends of existing boards.
            double cursor=low;
            foreach(var run in strips.OrderBy(z=>z.Lo).Concat(new[]{new Interval(high,high)})){
                if(run.Lo>cursor+Eps){
                    dst.Strokes.Add(new Stroke{A=pt(cursor,0),B=pt(run.Lo,0),Projection=true});
                    if(p.Rear==0)dst.Strokes.Add(new Stroke{A=pt(cursor,p.Depth),B=pt(run.Lo,p.Depth),Projection=true});
                }
                cursor=Math.Max(cursor,run.Hi);
            }
            dst.Report=(plan?"顶视":"侧视")+"已对齐原结构，总深 "+Preferences.Num(p.Depth)+
                " mm，背板 "+Preferences.Num(p.Rear)+" mm。"+(Plain.Count>0?" 普通直线按当前板厚配对，请复核。":"");
        }

        public static Sheet Four(Preferences p,Span2 extent,int doors) {
            var result=new Sheet();
            var box=new Cabinet(p,extent);
            box.Frame(result);
            var source=new ViewSource();
            source.Boards.AddRange(result.Parts);
            double air=Math.Max(220,6*p.PrintHeight);
            double top=extent.EndY+air,side=extent.EndX+air;
            source.Draw(result,p,true,top,null);
            source.Draw(result,p,false,side,null);
            var face=new Cabinet(p,new Span2(side+p.Depth+air,extent.Y,extent.W,extent.H));
            face.Facade(result,doors);
            double baseline=extent.Y-2.2*p.PrintHeight;
            double h=Math.Min(p.PrintHeight,Math.Min(extent.W,p.Depth)/8);
            result.Text(new XY(extent.Mid.X,baseline),"正视结构图",h);
            result.Text(new XY(face.Envelope.Mid.X,baseline),"正视门板图",h);
            result.Text(new XY(side+p.Depth/2,baseline),"侧视图",h);
            result.Text(new XY(extent.Mid.X,top-2.2*p.PrintHeight),"顶视图",h);
            result.Report=box.Summary()+"    "+result.Report;
            return result;
        }
    }
}
