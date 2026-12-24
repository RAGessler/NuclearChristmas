from run import *
M=dict(heartland='beside,low,peak,city',ignus='beside,low,peak',inverno='beside,low,peak')
w=(sys.argv+['heartland'])[1]; a=[1,.85,.65,.45,.25]
J=['fleet=PatrolBoat1']+[f'name=s{int(x*100)};amount={x};hour=12;views={M[w]};wait=1.2;cfg.Decorations=Always' for x in a]+[f'name=dusk;amount=1;hour=17.5;views={M[w]};wait=.7']
d=run('bright',w,J,size=(960,540)); N=[f's{int(x*100)}' for x in a]+['dusk']
sheet(d,N,M[w].split(','),430)
for n in N:
    o=[]
    for v,box in (('beside',(300,330,700,520)),('low',(520,300,900,460))):
        px=list(Image.open(d/f'{n}_{v}.png').convert('RGB').crop(box).getdata()); o.append([round(sum(p[c] for p in px)/len(px)) for c in range(3)])
    print(n,*o)
[print(l[:200]) for l in (GAME/'BepInEx/LogOutput.log').read_text(errors='replace').splitlines() if 'Warn' in l or 'Error' in l]
notes(d,'WEATHER','TINT','GRASS','LIT','FLEET','HIDDEN'); errors(d)
