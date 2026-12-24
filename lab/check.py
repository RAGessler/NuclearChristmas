"""Soft snow on the other two maps, the tree close by, and leaving a mission for another."""
from run import *
V='views=beside,low,peak'
A=['fleet=Frigate1']+[f'name=s{a};amount={a/100};hour=12;{V};wait=1.1' for a in (100,65,30,0)]+['name=close;amount=1;hour=13;views=close,far;wait=1']
B=[f'name=s{a};amount={a/100};hour=12;{V};wait=1.1' for a in (100,30,10,0)]+['name=close;amount=1;hour=9;views=close;wait=1','name=off;amount=1;cfg.Enabled=false;views=low;wait=1','name=on;amount=1;cfg.Enabled=true;views=low;wait=6','name=two;leave=Free Flight - Heartland;views=low,close;amount=1;wait=5']
d,e=both(('check','ignus',A,dict(size=(1280,720))),('check','inverno',B))
sheet(d,['s100','s65','s30','s0','close'],['beside','low','peak','close','far'],520); sheet(e,['s100','s30','s10','s0','close','off','on','two'],['beside','low','peak','close'],420)
for q in (d,e): notes(q,'WEATHER','TINT','GRASS','LIT','FLEET','MASK','STEP')
errors(d,e)
