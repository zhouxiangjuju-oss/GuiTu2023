"""Only opens a new, unsaved model. Does not change CAD security or load third-party packages."""
from pathlib import Path
import subprocess
import sys
import re

ROOT = Path(__file__).resolve().parents[1]
AC = Path(r"C:\Program Files\Autodesk\AutoCAD 2023\accoreconsole.exe")
def run(commands, label):
    scr = ROOT / "tests" / (label + ".scr")
    scr.write_text("\n".join(commands+["_.QUIT","_Y",""]),encoding="mbcs")
    try:
        result=subprocess.run([str(AC),"/s",str(scr)],cwd=scr.parent,stdin=subprocess.DEVNULL,
                              stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=35)
        data=result.stdout
    except subprocess.TimeoutExpired as exc:
        print("CAD script timeout")
        data=exc.output or b""
    out=data.decode("utf-16-le","replace").replace("\r","")
    out="\n".join(s for s in out.splitlines() if s.strip())
    (ROOT / "tests" / (label + ".log")).write_text(out,encoding="utf-8")
    print(out[-1300:].encode("ascii","replace").decode("ascii"))
    return out

def command_set(dll):
    return ["_.SETVAR","INSUNITS","4",
        "_.NETLOAD",'"'+str(dll)+'"',
        "GTHK","1800","2400","_NON","0,0",
        '(princ (strcat "STRUCT=" (itoa (sslength (ssget "_X" \'((8 . "GTH-*")))))))',
        'GTHT','_ALL','','550','_NON','0,2700',
        'GTHS','_ALL','','550','_NON','2100,0',
        'GTHP','_NON','18,98','_NON','1782,2332','3',
        'GTHM','_NON','3000,80','_NON','4800,2350','4',
        'GTHN','_NON','18,98','_NON','880,600','3','1','36',
        'GTHXY','_NON','0,0',
        '(foreach k \'("POST" "DECK" "VIEW" "DOOR" "INSIDE" "GUARD" "CONSTRUCTION") (if (setq ss (ssget "_X" (list (cons 8 (strcat "GTH-" k))))) (princ (strcat "\\nCHECK-" k "=" (itoa (sslength ss))))))']

if __name__=="__main__":
    path=(ROOT / "output" / "GuiTu2023.dll").resolve()
    log=run(command_set(path),"host")
    for key,value in dict(STRUCT=6,POST=2,DECK=5,DOOR=4,INSIDE=3,GUARD=1,CONSTRUCTION=2).items():
        if not re.search(r"\b"+key+"="+str(value)+r"\b",log):
            sys.exit("CAD command check incomplete: "+key)
    assert "CHECK-VIEW=" in log
    print("Host drawing checks passed")
