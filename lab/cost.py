"""What the lights and the falling snow cost, each switched off and on again twice."""
from run import *
T='time=3;amount=1;'
J=['fleet=Frigate1','name=shot;amount=1;hour=21;views=far,city,close;wait=1.2','name=warm;'+T+'hour=21;views=city;wait=1']
for i in (1,2): J+=[f'name=lights{i};'+T+'hour=21;views=city,far;cfg.Decorations=Always;wait='+('1' if i==1 else '12'),f'name=dark{i};'+T+'hour=21;views=city,far;cfg.Decorations=Off;wait=1']
for i in (1,2): J+=[f'name=flakes{i};'+T+'hour=11;weather=1;views=low;cfg.FallingSnow=true;wait=1.5',f'name=none{i};'+T+'hour=11;weather=1;views=low;cfg.FallingSnow=false;wait=1.5']
J+=['name=end;amount=1;cfg.FallingSnow=true;cfg.Decorations=December;views=low;wait=.3']
d=run('cost','heartland',J,wall=100); notes(d,'WEATHER','TINT','GRASS','LIT','FLEET','MASK','STEP'); errors(d)
