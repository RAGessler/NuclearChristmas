from run import *
V='runway,beside,low,peak'
A,B=(sys.argv+['heartland','inverno'])[1:3] if len(sys.argv)>2 else ('heartland','inverno')
J=['name=a0;amount=0;views='+V]+[f'name=a{int(a*100)};amount={a};views={V}' for a in (.25,.5,.75,1)]+['name=storm50;amount=.6;weather=.75;wind=8;wait=2;views=beside,low','name=storm;amount=1;weather=1;wind=15;gusts=.5;wait=2;views=beside,low']
D=both(('first',A,J),('first',B,J))
for d in D: sheet(d,['a0','a25','a50','a75','a100','storm50','storm'],V.split(','),480); notes(d,'WEATHER','TINT','GRASS')
errors(*D)
