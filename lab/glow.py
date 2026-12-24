"""The look of the lights by night, at dusk and by day. glow.py <name>"""
from run import *
tag=(sys.argv+['new'])[1]; V='views=close,tree,street,city,far,Frigate1;wait=1.1'
d=run('glow-'+tag,'heartland',['fleet=Frigate1',f'name=night;amount=1;hour=21;{V}',f'name=dusk;amount=1;hour=18;{V}'],size=(1280,720))
sheet(d,['night','dusk'],['close','tree','street','city','far','Frigate1'],640); errors(d)
