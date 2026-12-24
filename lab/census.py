from run import *
D=both(*[('census',w,['name=c;census=1'],dict(size=(640,360))) for w in sys.argv[1:] or ['ignus','heartland']])
for d in D: notes(d,'WEATHER','TINT','GRASS','MASK','COVER','STEP')
errors(*D)
