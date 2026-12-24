"""Lights on towers, airbases and ships by night and at dusk, and what they cost."""
from run import *
S='Corvette1,Destroyer1,FleetCarrier1,Frigate1'
V='name={0};amount=1;hour=21;time=4;views=city,far;cfg.Decorations={1};wait={2}'
A=['fleet=Corvette1,Destroyer1,FleetCarrier1,Frigate1','name=n;amount=1;hour=21;views=city,far,'+S+';wait=1.2','name=d;amount=1;hour=18.2;views=city,far,Frigate1;wait=1.2']
B=['fleet=Frigate1','name=n;amount=1;hour=21;views=city,street,far,base;wait=1.2','name=d;amount=1;hour=18.2;views=city,far;wait=1.2',V.format('on1','Always',1),V.format('off1','Off',1),V.format('back','Always',9),V.format('off2','Off',1)]
if len(sys.argv)>1: B=[B[0]]+B[3:]; D=[run('cost','heartland',B)]
else: D=both(('ships','ignus',A),('town','heartland',B[:3]))
if len(D)>1: sheet(D[0],['n','d'],['city','far']+S.split(','),800); sheet(D[1],['n','d'],['city','street','far','base'],800)
for q in D: notes(q,'WEATHER','TINT','GRASS','MASK','COVER','LIT','STEP','FLEET placed')
errors(*D)
