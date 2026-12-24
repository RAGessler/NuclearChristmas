from run import *
F=['name=sun;amount=1;weather=.1;wait=1.5;views=low,beside','name=w55;amount=.8;weather=.55;wait=1.5;views=low,beside','name=storm;amount=1;weather=.95;wait=2;views=low,beside']
d,e=both(('trees','heartland',F),('trees','ignus',F))
for q in (d,e): sheet(q,['sun','w55','storm'],['low'],850)
errors(d,e)
