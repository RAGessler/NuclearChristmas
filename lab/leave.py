from run import *
J=['name=one;amount=.9;views=low','name=two;leave=Free Flight - Inverno Highlands;views=runway,low;amount=.05','name=off;amount=1;cfg.Enabled=false;views=runway,low','name=on;cfg.Enabled=true;amount=1;views=runway,low']
X=['name=day;amount=1;views=tree,base;wait=1.5','name=night;amount=1;hour=22;views=tree,base;wait=1.5','name=lights1;hour=22;views=base;time=2.5','name=lights0;hour=22;views=base;time=2.5;cfg.Decorations=Off','name=lights2;hour=22;views=base;time=2.5;cfg.Decorations=December;wait=9','name=wreck;wreck=1;hour=22;views=base']
d,e=both(('leave','heartland',J),('xmas2','ignus',X)); sheet(d,['one','two','off','on'],['runway','low'],480); sheet(e,['day','night','wreck'],['tree','base'],640)
for q in (d,e): notes(q,'WEATHER','TINT','GRASS','MASK')
errors(d,e)
