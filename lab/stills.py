"""Snowstorm stills and short films without an aircraft in them. stills.py | stills.py film"""
from run import *
S='amount=1;wind=8;gusts=.5;wait=2.2;'
if sys.argv[1:]==['film']:
    F='amount=1;wind=5;gusts=.4;wait=2;rate=20;film=72;'
    A=['fleet=Frigate1',f'name=day;{F}hour=12;weather=.8;views=city',f'name=dusk;{F}hour=17.3;weather=.7;views=Frigate1']
    B=[f'name=dusk;{F}hour=17.3;weather=.65;views=tree,close']
    D=both(('film','heartland',A,dict(size=(960,540),wall=95)),('film','ignus',B,dict(size=(960,540),wall=95)))
    for d in D: print(d.name,len(list(d.glob('film_*.jpg'))))
else:
    A=['fleet=Frigate1',f'name=day;{S}hour=12;weather=.8;views=base,city,Frigate1',f'name=dusk;{S}hour=17.3;weather=.7;views=street,Frigate1',f'name=night;{S}hour=20;weather=.75;views=street']
    B=['fleet=Corvette1',f'name=day;{S}hour=10;weather=.75;views=low,city',f'name=dusk;{S}hour=17.3;weather=.65;views=tree,close,Corvette1',f'name=night;{S}hour=20;weather=.7;views=close']
    D=both(('stills','heartland',A,dict(size=(1920,1080),wall=95)),('stills','ignus',B,dict(size=(1920,1080),wall=95)))
    P=[p for d in D for p in sorted(d.glob('*_*.png'))]; s=Image.new('RGB',(640*3,360*((len(P)+2)//3))); g=ImageDraw.Draw(s)
    for i,p in enumerate(P): s.paste(Image.open(p).convert('RGB').resize((640,360)),(640*(i%3),360*(i//3))); g.text((640*(i%3)+8,360*(i//3)+6),p.parent.name+' '+p.stem,fill='red')
    s.save(D[0]/'all.png'); print(len(P),D[0]/'all.png')
errors(*D)
