"""Falling snow, standing still and flying, light and heavy."""
from run import *
tag=(sys.argv+['new'])[1]
J=['cutouts=1','name=light;amount=1;hour=11;weather=.55;wind=3;gusts=.3;views=beside,low;wait=1.5','name=storm;amount=1;hour=11;weather=1;wind=9;gusts=.5;views=beside,low;wait=2.5','name=move;amount=1;hour=11;weather=.9;fly=60;views=low;wait=1.5','name=night;amount=1;hour=20;weather=.8;views=tree,close;wait=1.5','name=noon;amount=1;hour=13;views=tree,close;wait=1.2','name=eve;amount=1;hour=18;views=tree,close;wait=1.2','name=me;plane=CargoJet1;amount=1;weather=.9']
d=run('fall-'+tag,'heartland',J,size=(1600,900))
P=['light_beside','light_low','storm_beside','storm_low','move_low','night_tree','me_cockpit','me_chase']; s=Image.new('RGB',(1600,4*450))
for i,n in enumerate(P):
    f=d/f'{n}.png'
    if f.exists(): s.paste(Image.open(f).convert('RGB').resize((800,450)),(800*(i%2),450*(i//2)))
s.save(d/'sheet.png'); sheet(d,['noon','eve','night'],['tree','close'],800,'tree.png')
if (d/'storm_beside.png').exists(): Image.open(d/'storm_beside.png').convert('RGB').crop((400,200,1200,650)).save(d/'crop.png')
errors(d)
