from run import *
d,e=both(('cargo','inverno',['name=p;plane=CargoJet1;weather=.85']),('heli','ignus',['name=p;plane=AttackHelo1;weather=.7;amount=.8']))
for q in (d,e): sheet(q,['p'],['cockpit','chase'],960); notes(q,'WEATHER','TINT','GRASS','MASK','COVER')
errors(d,e)
