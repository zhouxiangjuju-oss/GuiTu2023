"""Generate and check a portable, editable sample. No AutoCAD session required.
Only this packaging step uses ezdxf and Pillow. They are not dependencies of GuiTu2023.dll.
"""
import math
from pathlib import Path
from collections import Counter
import ezdxf
from ezdxf.enums import TextEntityAlignment
from PIL import Image,ImageDraw,ImageFont
from os import environ

root=Path(__file__).resolve().parents[1]
out=root/"output"
data=(root/"tests"/"specimen.tsv").read_text("utf-8-sig")
records=[row.split("\t") for row in data.splitlines()]
colors=dict(Scribe=30,Kick=30,Cap=30,Finish=3,Guard=3,Door=4,Inside=4,Text=2,View=140,Swing=8)
def to_dxf():
    file=out/"Cabinet_1800.dxf"
    doc=ezdxf.new("R2013",units=4)
    doc.styles.new("GTH-Chinese",dxfattribs={"font":"simhei.ttf"})
    m=doc.modelspace()
    for kind,role,x,y,w,h in records:
        group="GTH-"+role.upper()
        if group not in doc.layers:doc.layers.add(group,color=colors.get(role,7))
        attr={"layer":group}
        a,b,c=map(float,(x,y,w))
        if kind=="T":
            m.add_text(h,height=c,dxfattribs=dict(attr,style="GTH-Chinese")).set_placement((a,b),align=TextEntityAlignment.MIDDLE_CENTER)
        elif kind=="P":
            d=float(h)
            m.add_lwpolyline([(a,b),(c,b),(c,d),(a,d)],close=True,dxfattribs=attr)
        else:
            m.add_line((a,b),(c,float(h)),dxfattribs=attr)
    doc.set_modelspace_vport(height=4100,center=(2375,1510))
    doc.header["$INSUNITS"]=4
    doc.header["$MEASUREMENT"]=1
    doc.saveas(file)
    verified=ezdxf.readfile(file)
    audit=verified.audit()
    assert not audit.errors and not audit.fixes
    items=list(verified.modelspace())
    assert verified.units==4 and len(items)==len(records)
    close=lambda a,b:math.dist(tuple(a)[:2],b)<.000001
    for e,(k,role,x,y,w,h) in zip(items,records):
        a,b,c=map(float,(x,y,w))
        assert e.dxf.layer=="GTH-"+role.upper()
        if k=="T":
            assert e.dxf.text==h and close(e.dxf.align_point,(a,b)) and e.dxf.height==c
        if k=="P":
            points=list(e.get_points("xy"))
            assert e.closed and len(points)==4 and all(close(q,r) for q,r in zip(points,[(a,b),(c,b),(c,float(h)),(a,float(h))]))
        if k=="L":
            assert close(e.dxf.start,(a,b)) and close(e.dxf.end,(c,float(h)))
    actual=Counter(e.dxftype() for e in items)
    assert actual=={"LWPOLYLINE":42,"LINE":13,"TEXT":9}
    print("DXF readback and audit OK",len(items),actual)
    # Extra check independent of scene ordering and mapping.
    drawers=verified.modelspace().query('LWPOLYLINE[layer=="GTH-INSIDE"]')
    assert len(drawers)==3 and all(abs(q[1][0]-q[0][0]-484)<1e-5 for q in drawers)
    assert len(verified.modelspace().query('LWPOLYLINE[layer=="GTH-GUARD"]'))==2

def preview():
    # Replot the computed geometry in a high-contrast presentation palette.
    scale=2
    W,H=1560,1220
    image=Image.new("RGB",(W*scale,H*scale),"#F1F5F6")
    draw=ImageDraw.Draw(image)
    fontpath=Path(environ["WINDIR"])/"Fonts"
    def title(x,y,txt,pts,color="#173347",weight=False,anchor="lm"):
        face=ImageFont.truetype(str(fontpath/("msyhbd.ttc" if weight else "msyh.ttc")),pts*scale)
        draw.text((x*scale,y*scale),txt,font=face,fill=color,anchor=anchor)
    def box(x,y,w,h,tone):
        draw.rectangle((x*scale,y*scale,(x+w)*scale,(y+h)*scale),fill=tone)
    box(0,0,W,118,"#18384A")
    title(62,58,"柜体绘图",40,"#FFFFFF",True)
    title(288,61,"四视图样柜",25,"#9DDBD2")
    title(1495,59,"1800 × 2400 × 550  mm",27,"#FFFFFF",True,"rm")
    box(44,150,1472,946,"white")
    factor=.255
    origin=(W-4750*factor)/2
    def pt(x,y):
        return ((origin+x*factor)*scale,(1020-y*factor)*scale)
    outline={"Scribe":"#935112","Finish":"#017D70","Cap":"#935112","Kick":"#935112","Guard":"#017D70","View":"#315F75","Door":"#086D6C","Inside":"#086D6C"}
    fill={"Scribe":"#F8D3A0","Finish":"#71D3BD","Cap":"#F8D3A0","Kick":"#F8D3A0","Guard":"#71D3BD","View":"#D8E6EF","Door":"#F2FAF9","Inside":"#E6F6F4"}
    for k,role,x,y,w,h in records:
        if k!="P":continue
        a,b,c,d=map(float,(x,y,w,h))
        draw.rectangle((*pt(a,d),*pt(c,b)),fill=fill.get(role,"#B5C9D3"),outline=outline.get(role,"#1E4052"),width=scale*1)
    for k,role,x,y,w,h in records:
        if k=="T":
            if h=="内抽":
                title(origin+float(x)*factor,1020-float(y)*factor,h,12,"#176961",False,"mm")
            elif h.endswith("图"):
                title(origin+float(x)*factor,1020-float(y)*factor,h,19,"#18384A",True,"mm")
        if k=="L":
            a,b,c,d=map(float,(x,y,w,h))
            draw.line((pt(a,b),pt(c,d)),fill="#779B9B" if role=="Swing" else "#315F75",width=scale)
    title(909,215,"尺寸复核   /   mm",21,"#006F64",True)
    for j,(k,v) in enumerate([("左见光板  /  右收口","18  /  30"),("顶封  /  踢脚","50  /  80"),("柜板  /  背板","18  /  9"),("三列净宽  /  左列净高","560  /  545")]):
        yy=248+30*j
        title(909,yy,k,16,"#4D6676")
        title(1367,yy,v,17,"#173347",True,"rm")
    for idx,(caption,color) in enumerate([("结构板","#385C70"),("见光板与挡板","#017D70"),("收口、顶封与踢脚","#BC7622")]):
        start=[64,230,468][idx]
        box(start,1149,17,17,color)
        title(start+29,1156,caption,18)
    title(1493,1157,"侧视取左列剖面    ·    内抽两侧各避让 36 mm",17,"#415B6C",False,"rm")
    image.resize((W,H),Image.Resampling.LANCZOS).save(out/"四视图预览.png")

if __name__=="__main__":
    to_dxf()
    preview()
