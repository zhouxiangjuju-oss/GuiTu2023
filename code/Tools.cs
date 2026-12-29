using System;
using System.Collections.Generic;
using System.Linq;

namespace GuiTu {
    public sealed class Tool {
        public readonly string Code,Label,Hint;
        public Tool(string code,string label,string hint){Code=code;Label=label;Hint=hint;}
    }
    public sealed class Group {
        public readonly string Label,Symbol,Help;
        public readonly Tool[] Tools;
        public Group(string label,string symbol,string help,params Tool[] tools){
            Label=label;Symbol=symbol;Help=help;Tools=tools;
        }
        public static readonly Group[] All={
            new Group("柜体结构","M6,5 H26 V27 H6 Z M6,9 H26 M6,23 H26 M10,9 V23 M22,9 V23 M10,16 H22",
                "总宽高包含全部饰板。收口在最外侧，顶封和踢脚夹在左右饰板之间。",
                new Tool("GTHK","输入宽高","总宽 → 总高 → 左下角。使用已保存的饰板设置。"),
                new Tool("GTHKD","逐项建柜","临时指定见光侧、两侧收口、顶封和踢脚，不覆盖预设。"),
                new Tool("GTH4","一键四视","输入总宽高 → 结构左下角 → 深度 → 门数。生成空柜四视图。"),
                new Tool("GTHG","按预设点放","直接使用面板里的总宽和总高，点一次放置。"),
                new Tool("GTHB","画背板","点取背板实际范围两角，添加背板和板厚说明。")),
            new Group("门板抽面","M5,5 H27 V27 H5 Z M16,5 V27 M14,8 L7,16 14,24 M18,8 L25,16 18,24",
                "框选门或抽面需要覆盖的范围。左右和相邻面之间各留一道面缝，门板上下预留可单独填，门板交替画开启线。",
                new Tool("GTHM","均分柜门","点覆盖范围的两个对角，输入门扇数量，再填上、下预留高度（回车用上次值）。"),
                new Tool("GTHA","均分外抽","从下到上均分抽面，按面缝自动扣减。"),
                new Tool("GTHF","整柜门图","输入与结构相同的总宽高、放置点、门数，自动扣除四周饰板。")),
            new Group("顶视侧视","M5,5 H27 V13 H5 Z M5,9 H27 M5,17 H18 V27 H5 Z M22,17 H27 V27 H22 Z",
                "框选同一个正视结构并回车，输入柜深，点前沿。顶视向上延伸，侧视向右延伸。不同分格的层板高度不同时可指定剖切点。",
                new Tool("GTHT","拉出顶视","沿原图宽度投影竖板、见光板和收口。"),
                new Tool("GTHS","拉出侧视","沿原图高度投影顶底、层板、顶封和踢脚。"),
                new Tool("GTHTC","指定横剖","框选结构后点横剖高度，只投影经过该高度的竖板。"),
                new Tool("GTHSC","指定竖剖","框选结构后点竖剖位置，选定需要的那一列层板。")),
            new Group("内抽挡板","M4,6 V26 M28,6 V26 M8,7 H24 V25 H8 Z M8,16 H24 M14,11 H18 M14,20 H18",
                "点内抽空间内一点拾取净空，输入抽数，再选 0 无、1 左、2 右、3 双侧。选中侧先扣避让总宽，再按面缝均分内抽面。",
                new Tool("GTHN","绘制内抽","点空间内一点拾取净空。每侧画一块柜体板厚的挡板，额外预留在挡板外侧。")),
            new Group("层板分格","M6,5 V27 M26,5 V27 M6,10 H26 M6,16 H26 M6,22 H26",
                "净空可拾取空间或框选两角，自己选。均分输入板的块数，例如 3 块层板隔出 4 格等高净空；单块层板用从下/从上定高，单块立板在均分竖板里选定距。",
                new Tool("GTHP","均分层板","先选拾取空间或框选净空，再输入层板块数，扣除板厚后均分净高。"),
                new Tool("GTHH","从下定高","单块层板：拾取或框选净空，输入底边至层板下沿的距离，拾取时回车按点击高度。"),
                new Tool("GTHU","从上定高","单块层板：拾取或框选净空，输入顶边至层板上沿的距离，拾取时回车按点击高度。"),
                new Tool("GTHV","均分竖板","先选拾取空间或框选净空，再选均分竖板或单块立板定距（距左边可填）。")),
            new Group("构造辅助","M4,16 H28 M16,4 V28 M9,9 H23 V23 H9 Z",
                "生成 CAD 原生无限长构造线。单独放在不打印的 GTH-CONSTRUCTION 层，不参与视图投影。",
                new Tool("GTHX","水平构造","点一个通过点。"),
                new Tool("GTHY","垂直构造","点一个通过点。"),
                new Tool("GTHDIM","一键标注","框选要标注的结构，再点选方向，只标该方向的净空和总尺寸，板厚不标注。")),
            new Group("常用文字","M5,6 H27 V21 H14 L9,26 V21 H5 Z M10,11 H22 M10,16 H19",
                "点词条后连续点取文字中心。回车一次写入，Esc 放弃本批。可在下面增删词条，每行一句。",
                new Tool("GTHZI","临时文字","直接输入一句说明，支持空格。"),
                new Tool("GTHZ","重复上次","按上次使用的文字连续点放。")),
            new Group("全局参数","M5,9 H12 M18,9 H27 M5,16 H18 M24,16 H27 M5,23 H8 M14,23 H27 M12,6 H18 V12 H12 Z M18,13 H24 V19 H18 Z M8,20 H14 V26 H8 Z",
                "单位为毫米。默认柜体板厚 18、背板 9。总深包含背板，不计门厚。改动只影响以后绘制的图形。")
        };
    }
}
