from run import *
J=['name=day;amount=1;views=tree,base,beside;wait=1.5','name=dusk;amount=1;hour=18.2;weather=.7;views=tree,base,beside;wait=1.5','name=night;amount=1;hour=22;views=tree,base,beside;wait=1.5']
W=sys.argv[1:] or ['heartland','inverno']
for d in both(*[('xmas',w,J) for w in W]): sheet(d,['day','dusk','night'],['tree','base','beside'],640); notes(d,'WEATHER','TINT','GRASS','STEP','MASK'); errors(d)
