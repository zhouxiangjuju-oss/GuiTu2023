using System;
using System.Xml;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GuiTu {
    public sealed class Preferences {
        public double Board=18, Rear=9, Depth=550, Gap=2, Cap=50, Kick=80;
        public double Width=900, Height=2400;
        public double ScribeL, ScribeR, PrintHeight=28, HingeReserve=18;
        public double DoorTop=2, DoorBottom=2;
        public bool FinishL, FinishR;
        public int Guards=3;
        public string[] Phrases={"活动层板","固定层板","见光面","内抽","铰链避让","顶封板","现场收口","9 mm 背板","下柜","通顶"};
        public Preferences Duplicate() {
            var p=(Preferences)MemberwiseClone();
            p.Phrases=(string[])Phrases.Clone();
            return p;
        }
        [XmlIgnore] public double LeftLoss {get{return ScribeL+(FinishL ? Board : 0);}}
        [XmlIgnore] public double RightLoss {get{return ScribeR+(FinishR ? Board : 0);}}
        public void Check() {
            Limit(Width,1,50000,"预设总宽");
            Limit(Height,1,50000,"预设总高");
            Limit(Board,1,100,"柜体板厚");
            Limit(Rear,0,100,"背板厚度");
            Limit(Depth,Board+Rear+0.1,5000,"柜深");
            Limit(Gap,0,100,"面缝");
            Limit(DoorTop,0,3000,"门板上预留");
            Limit(DoorBottom,0,3000,"门板下预留");
            Limit(PrintHeight,1,500,"字高");
            Limit(ScribeL,0,3000,"左收口");
            Limit(ScribeR,0,3000,"右收口");
            Limit(Cap,0,3000,"顶封");
            Limit(Kick,0,3000,"踢脚");
            Limit(Guards,0,3,"挡板选项");
            Limit(HingeReserve,0,500,"挡板避让");
            Require(Phrases!=null && Phrases.Length<=80 && Phrases.All(x=>x!=null && x.Trim().Length>0 &&
                x.Length<=100 && !x.Any(Char.IsControl)),"常用文字最多 80 行，每行 1 到 100 字。");
        }
        public static void Require(bool valid,string problem) {
            if(!valid) throw new ArgumentException(problem);
        }
        public static void Limit(double value,double low,double high,string label) {
            Require(value>=low && value<=high,label+"应为 "+Num(low)+" 至 "+Num(high)+"。");
        }
        public static string Num(double v) {return v.ToString("0.###",CultureInfo.InvariantCulture);}
    }

    public static class PersonalFile {
        public static string Location {
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GuiTu2023","user.xml");}
        }
        static readonly XmlSerializer Codec=new XmlSerializer(typeof(Preferences));
        public static Preferences Load(string path) {
            if(!File.Exists(path))return new Preferences();
            var options=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=65536};
            using(var input=XmlReader.Create(path,options)){
                var loaded=(Preferences)Codec.Deserialize(input);
                loaded.Check();
                return loaded;
            }
        }
        public static void Save(string path,Preferences options) {
            options.Check();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string staged=path+"."+Guid.NewGuid().ToString("N")+".new";
            try {
                using(var f=new FileStream(staged,FileMode.CreateNew,FileAccess.Write))Codec.Serialize(f,options);
                if(File.Exists(path))File.Replace(staged,path,null);else File.Move(staged,path);
            } finally {if(File.Exists(staged))File.Delete(staged);}
        }
    }
}
