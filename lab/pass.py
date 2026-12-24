from run import *
F=['name=w48;amount=.75;weather=.48;wait=1.5;views=runway,low,beside','name=w55;amount=.75;weather=.55;wait=1.5;views=runway,low,beside','name=w66;amount=.75;weather=.66;wait=1.5;views=runway,low,beside']
d,e=both(('pass','ignus',['name=s;passing=1']),('light','heartland',F)); sheet(e,['w48','w55','w66'],['runway','low','beside'],640)
for q in (d,e): notes(q,'WEATHER','TINT','GRASS','MASK','COVER')
errors(d,e)
