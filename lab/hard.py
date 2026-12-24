from run import *
A=['name=night;amount=1;hour=23;weather=1;wind=12;views=beside,low;wait=2','name=dusk;amount=.8;hour=18;weather=.8;wind=12;views=beside,low;wait=2','name=fast;amount=1;weather=.8;wind=12;fly=220;views=low,beside;wait=1.5','name=clearnight;amount=1;hour=22;weather=.1;views=beside,low;wait=1.5']
# Off, on, off, on: the second pair shows whether the first difference was real.
def T(n): return [f'name=bare{n};amount=0;weather=.1;time=3;views=low;cfg.Enabled=true',f'name=snow{n};amount=1;weather=.1;time=3;views=low',f'name=stormoff{n};amount=1;weather=1;time=3;views=low;cfg.FallingSnow=false',f'name=stormon{n};amount=1;weather=1;time=3;views=low;cfg.FallingSnow=true']
B=['name=growing;amount=.3;weather=1;wait=8;views=low;cfg.BuildUpMinutes=.5','name=melting;amount=.8;weather=.1;hour=12;wait=8;views=low;cfg.MeltMinutes=1;cfg.BuildUpMinutes=20','name=x;amount=.2;cfg.MeltMinutes=90;views=low;wait=.5']
J=[('hard','inverno',A+['name=a%d;amount=%s;wait=1;views=runway,low'%(a*100,a) for a in (0,.1,.2,.3,.5)]),('time','heartland',T(1)+T(2)+B)]
d,e=both(*J); sheet(d,['night','dusk','fast','clearnight'],['beside','low'],640); sheet(d,['a0','a10','a20','a30','a50'],['runway','low'],480,'grow.png')
for q in (d,e): notes(q,'WEATHER','TINT','GRASS','COVER','MASK')
errors(d,e)
