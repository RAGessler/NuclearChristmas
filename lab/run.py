"""Runs snow jobs in the separate snow copy of the game, up to two at once. Only ever stops the games it started itself."""
import os,subprocess,sys,time,pathlib,ctypes
from concurrent.futures import ThreadPoolExecutor
from PIL import Image,ImageDraw
LAB=pathlib.Path(__file__).resolve().parents[3]/'NuclearOption-SnowLab'; GAME=LAB/'game'
MAPS=dict(heartland='Free Flight - Heartland',ignus='Free Flight - Ignus Archipelago',inverno='Free Flight - Inverno Highlands')
def free():
    class M(ctypes.Structure): _fields_=[('n',ctypes.c_ulong),('load',ctypes.c_ulong)]+[(x,ctypes.c_ulonglong) for x in 'total avail tp ap tv av ae'.split()]
    m=M(); m.n=ctypes.sizeof(M); ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m)); return m.avail/2**30
import threading
GATE=threading.Lock(); LAST=[0.0]
def turn(): # two games starting at the same instant fight over one settings file
    with GATE:
        time.sleep(max(0,LAST[0]+5-time.time())); LAST[0]=time.time()
def run(name,where,job,wall=85,size=(1280,720)):
    for _ in range(60): # never crowd out the other work on this computer
        if free()>5: break
        time.sleep(2)
    d=LAB/'jobs'/f'{name}-{where}'; d.mkdir(parents=True,exist_ok=True)
    for f in list(d.glob('*.png'))+[d/'done.txt',d/'game.log',d/'notes.txt']: f.unlink(missing_ok=True)
    (d/'job.txt').write_text(job if isinstance(job,str) else '\n'.join(job))
    s=subprocess.STARTUPINFO(); s.dwFlags|=subprocess.STARTF_USESHOWWINDOW; s.wShowWindow=4
    a=[str(GAME/'NuclearOption.exe'),'-autoHost','-mission',MAPS[where],'-logFile',str(d/'game.log'),'-limitframerate','30','-socket','Offline','-state','SinglePlayer','-screen-fullscreen','0','-screen-width',str(size[0]),'-screen-height',str(size[1])]
    turn(); t=time.time(); p=subprocess.Popen(a,cwd=GAME,env=dict(os.environ,SNOW_JOB=str(d)),startupinfo=s)
    while p.poll() is None and time.time()-t<wall and not (d/'done.txt').exists(): time.sleep(.5)
    try: p.wait(15)
    except subprocess.TimeoutExpired: p.kill(); p.wait(15)
    print(where,f'{time.time()-t:.0f} s, done={(d/"done.txt").exists()},',len(list(d.glob('*.png'))),'pictures, free memory',f'{free():.1f} GB'); return d
def both(*jobs):
    with ThreadPoolExecutor(2) as p: return list(p.map(lambda j: run(*j[:3],**(j[3] if len(j)>3 else {})),jobs))
def sheet(d,states,views,w=640,out='sheet.png'):
    h=w*9//16; s=Image.new('RGB',(w*len(states),h*len(views))); g=ImageDraw.Draw(s)
    for j,v in enumerate(views):
        for i,n in enumerate(states):
            f=d/f'{n}_{v}.png'
            if f.exists(): s.paste(Image.open(f).convert('RGB').resize((w,h)),(w*i,h*j))
            g.text((w*i+6,h*j+4),f'{n} {v}',fill='red')
    s.save(d/out); print(d/out)
def notes(d,*skip):
    f=d/'notes.txt'; print(d.name); [print('  ',l[:330]) for l in (f.read_text(errors='replace').splitlines() if f.exists() else ['no notes']) if not l.startswith(skip or ('~',))]
def errors(*dirs):
    for f in [d/'game.log' for d in dirs]+list(GAME.glob('BepInEx/LogOutput.log*')):
        if not f.exists(): continue
        for l in f.read_text(errors='replace').splitlines():
            if ('Nuclear Christmas' in l and ('Error' in l or 'Warning' in l)) or 'Exception' in l or 'snow on' in l: print('!!',l[:300])
