using System;
using System.Linq;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.EditorInput;

namespace GuiTu {
    internal static class DrawingStore {
        static string LayerName(Role part) {return "GTH-"+part.ToString().ToUpperInvariant();}
        // Boards are plain white lines; only dimensions and notes are red.
        static short Pen(Role part) {
            switch(part){
                case Role.Dimension: case Role.Text:return 1;
                case Role.Construction:return 8;
                default:return 7;
            }
        }
        static ObjectId EnsureLayer(Transaction tx,LayerTable layers,Role part) {
            string code=LayerName(part);
            if(layers.Has(code)){
                var old=(LayerTableRecord)tx.GetObject(layers[code],OpenMode.ForWrite);
                old.Color=Color.FromColorIndex(ColorMethod.ByAci,Pen(part));
                Preferences.Require(!old.IsLocked && !old.IsOff && !old.IsFrozen,code+" 已关闭、冻结或锁定，请先检查图层。");
                Preferences.Require(part!=Role.Construction || !old.IsPlottable,code+" 应设为不打印，请先检查图层。");
                return old.ObjectId;
            }
            if(!layers.IsWriteEnabled)layers.UpgradeOpen();
            var added=new LayerTableRecord{Name=code,IsPlottable=part!=Role.Construction,
                Color=Color.FromColorIndex(ColorMethod.ByAci,Pen(part))};
            ObjectId key=layers.Add(added);
            tx.AddNewlyCreatedDBObject(added,true);
            return key;
        }
        static ObjectId TextStyle(Transaction tx,Database db) {
            var styles=(TextStyleTable)tx.GetObject(db.TextStyleTableId,OpenMode.ForRead);
            const string fontName="GTH-Chinese";
            if(styles.Has(fontName))return styles[fontName];
            styles.UpgradeOpen();
            var created=new TextStyleTableRecord{Name=fontName,FileName="simhei.ttf",TextSize=0.0};
            ObjectId key=styles.Add(created);
            tx.AddNewlyCreatedDBObject(created,true);
            return key;
        }
        static Point3d World(XY p){return new Point3d(p.X,p.Y,0);}
        static Polyline Panel(Span2 shape) {
            var outline=new Polyline(4);
            double[] x={shape.X,shape.EndX,shape.EndX,shape.X};
            double[] y={shape.Y,shape.Y,shape.EndY,shape.EndY};
            for(int i=0;i<4;i++)outline.AddVertexAt(i,new Point2d(x[i],y[i]),0,0,0);
            outline.Closed=true;
            return outline;
        }
        public static void Write(Database db,Sheet page) {
            using(var tx=db.TransactionManager.StartTransaction()){
                var layers=(LayerTable)tx.GetObject(db.LayerTableId,OpenMode.ForRead);
                var destination=(BlockTableRecord)tx.GetObject(db.CurrentSpaceId,OpenMode.ForWrite);
                var keys=new Dictionary<Role,ObjectId>();
                Action<Entity,Role> append=(ent,role)=>{
                    using(ent){
                        ObjectId key;
                        if(!keys.TryGetValue(role,out key)){
                            key=EnsureLayer(tx,layers,role);keys.Add(role,key);
                        }
                        ent.LayerId=key;ent.LinetypeId=db.ByLayerLinetype;ent.ColorIndex=256;
                        destination.AppendEntity(ent);
                        tx.AddNewlyCreatedDBObject(ent,true);
                        if(ent is DBText)((DBText)ent).AdjustAlignment(db);
                    }
                };
                foreach(var part in page.Parts)append(Panel(part.Bounds),part.Job);
                foreach(var dim in page.Dims){
                    var entity=new RotatedDimension(dim.Horizontal?0:Math.PI/2,World(dim.A),World(dim.B),
                        World(dim.At),"",db.Dimstyle);
                    entity.Dimtxt=Math.Max(1,dim.TextHeight);
                    entity.Dimasz=Math.Max(1,dim.TextHeight*.7);
                    entity.Dimexo=Math.Max(1,dim.TextHeight*.35);
                    entity.Dimexe=Math.Max(1,dim.TextHeight*.5);
                    append(entity,Role.Dimension);
                }
                foreach(var item in page.Strokes){
                    Point3d a=World(item.A),b=World(item.B);
                    if(item.Infinite)append(new Xline{BasePoint=a,UnitDir=(b-a).GetNormal()},Role.Construction);
                    else append(new Line(a,b),item.Projection?Role.View:Role.Swing);
                }
                if(page.Captions.Count!=0){
                    var font=TextStyle(tx,db);
                    foreach(var item in page.Captions){
                        var anchor=World(item.At);
                        var text=new DBText{Position=anchor,TextStyleId=font,Height=item.Height,TextString=item.Content,
                            HorizontalMode=TextHorizontalMode.TextCenter,VerticalMode=TextVerticalMode.TextVerticalMid,
                            AlignmentPoint=anchor};
                        append(text,Role.Text);
                    }
                }
                tx.Commit();
            }
        }
        static readonly Role[] Readable={Role.Post,Role.Deck,Role.Finish,Role.Scribe,Role.Guard,Role.Cap,Role.Kick};
        static XY Point(Point3d p){return new XY(p.X,p.Y);}
        static bool Recognize(Polyline poly,out Span2 area) {
            area=default(Span2);
            if(!poly.Closed || poly.NumberOfVertices!=4)return false;
            for(int j=0;j<4;j++)if(poly.GetSegmentType(j)!=SegmentType.Line)return false;
            XY[] ps=Enumerable.Range(0,4).Select(i=>Point(poly.GetPoint3dAt(i))).ToArray();
            for(int j=0;j<4;j++){
                XY a=ps[j],b=ps[(j+1)%4];
                bool sameX=Math.Abs(a.X-b.X)<.001,sameY=Math.Abs(a.Y-b.Y)<.001;
                if(sameX==sameY)return false;
            }
            if(Math.Abs(ps[0].X-ps[2].X)<.01 || Math.Abs(ps[0].Y-ps[2].Y)<.01)return false;
            area=Span2.Between(ps[0],ps[2]);
            return true;
        }
        public static ViewSource Collect(Database db,ObjectId[] pick,double thickness) {
            var source=new ViewSource();
            using(var tx=db.TransactionManager.StartOpenCloseTransaction()){
                foreach(ObjectId id in pick){
                    var ent=tx.GetObject(id,OpenMode.ForRead) as Entity;
                    if(ent==null || ent.OwnerId!=db.CurrentSpaceId || !ent.Visible)continue;
                    string layer=ent.Layer.ToUpperInvariant();
                    Role role=Role.View;
                    bool generated=layer.StartsWith("GTH-",StringComparison.Ordinal);
                    if(generated){
                        bool known=false;
                        foreach(Role candidate in Enum.GetValues(typeof(Role)))
                            if(candidate.ToString().Equals(layer.Substring(4),StringComparison.OrdinalIgnoreCase)){role=candidate;known=true;break;}
                        if(!known || !Readable.Contains(role))continue;
                    }
                    var poly=ent as Polyline;
                    var line=ent as Line;
                    if(line!=null){
                        source.RawLine(Point(line.StartPoint),Point(line.EndPoint));
                    }else if(poly!=null && Math.Abs(Math.Abs(poly.Normal.Z)-1)<1e-7){
                        Span2 box;
                        if(Recognize(poly,out box)){
                            if(generated)source.Boards.Add(new Part(role,box));
                            else source.RawRectangle(box,thickness);
                        }else{
                            int n=poly.NumberOfVertices;
                            Preferences.Require(n<=5000,"多段线节点过多，请选择柜体直边。");
                            for(int j=0;j<(poly.Closed?n:n-1);j++)
                                if(poly.GetSegmentType(j)==SegmentType.Line)
                                    source.RawLine(Point(poly.GetPoint3dAt(j)),Point(poly.GetPoint3dAt((j+1)%n)));
                        }
                    }
                }
            }
            Preferences.Require(source.Boards.Count+source.Plain.Count!=0,"请框选正视结构。支持未成块的直线与轻量多段线。");
            return source;
        }
        // Structural edges in the current space for pick-space boards and one-click dimensions.
        // Door/drawer faces, swing lines, text, dimensions and construction lines never bound a space.
        public static List<Edge> Edges(Database db) {return Edges(db,null);}
        public static List<Edge> Edges(Database db,ObjectId[] only) {
            var edges=new List<Edge>();
            using(var tx=db.TransactionManager.StartOpenCloseTransaction()){
                var space=(BlockTableRecord)tx.GetObject(db.CurrentSpaceId,OpenMode.ForRead);
                var wanted=only==null?null:new HashSet<ObjectId>(only);
                foreach(ObjectId id in space){
                    if(wanted!=null && !wanted.Contains(id))continue;
                    var ent=tx.GetObject(id,OpenMode.ForRead) as Entity;
                    if(ent==null || !ent.Visible)continue;
                    string layer=ent.Layer.ToUpperInvariant();
                    if(layer=="GTH-DOOR"||layer=="GTH-DRAWER"||layer=="GTH-INSIDE"||layer=="GTH-SWING"||
                       layer=="GTH-TEXT"||layer=="GTH-CONSTRUCTION"||layer=="GTH-DIMENSION"||
                       layer=="GTH-VIEW"||layer=="GTH-BACK")continue;
                    var line=ent as Line;
                    if(line!=null){edges.Add(new Edge(Point(line.StartPoint),Point(line.EndPoint)));continue;}
                    var poly=ent as Polyline;
                    if(poly!=null && Math.Abs(Math.Abs(poly.Normal.Z)-1)<1e-7){
                        int n=poly.NumberOfVertices;
                        if(n>5000)continue;
                        for(int j=0;j<(poly.Closed?n:n-1);j++)
                            if(poly.GetSegmentType(j)==SegmentType.Line)
                                edges.Add(new Edge(Point(poly.GetPoint3dAt(j)),Point(poly.GetPoint3dAt((j+1)%n))));
                    }
                }
            }
            return edges;
        }
    }
}
