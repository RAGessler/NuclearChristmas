from run import *
S=['m1l5','m1l7','m1l9','m5l7','m5l9','m0l9','m0l12','split']
J=['name=m1l5;level=.5;mask=1','name=m1l7;level=.7;mask=1','name=m1l9;level=.9;mask=1','name=m5l7;level=.7;mask=.5','name=m5l9;level=.9;mask=.5','name=m0l9;level=.9;mask=0','name=m0l12;level=1.2;mask=0','name=split;level=.7;split=1']
d=run('mask','ignus',[j+';views=peak,runway,map' for j in J]); sheet(d,S,['peak','runway','map'],400); errors(d)
