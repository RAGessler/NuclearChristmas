from run import *
A=[0,.15,.3,.45,.6,.75,1]; V=['runway','low','peak']
J=['name=a%d;amount=%s;wait=1;views=%s'%(a*100,a,','.join(V)) for a in A]
W=sys.argv[1:] or ['heartland','ignus']
for d in both(*[('steps',w,J) for w in W]): sheet(d,['a%d'%(a*100) for a in A],V,365); notes(d,'WEATHER','TINT','GRASS','STEP'); errors(d)
