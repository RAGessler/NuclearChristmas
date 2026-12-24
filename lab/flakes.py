"""What the falling snow costs."""
from run import *
J=[]
for i in (1,2,3): J+=[f'name=flakes{i};time=3;amount=1;hour=11;weather=1;views=low;cfg.FallingSnow=true;wait=1.2',f'name=none{i};time=3;amount=1;hour=11;weather=1;views=low;cfg.FallingSnow=false;wait=1.2']
J+=['name=end;amount=1;weather=1;hour=11;cfg.FallingSnow=true;cfg.Decorations=December;views=low;wait=1.5']
d=run('flakes','heartland',J); notes(d,'WEATHER','TINT','GRASS','STEP'); errors(d)
