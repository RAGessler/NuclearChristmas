from run import *
d=run('tree','heartland',['name=noon;amount=1;hour=13;views=tree,close;wait=1.2','name=morning;amount=1;hour=8.5;views=tree,close;wait=1','name=eve;amount=1;hour=18;views=tree,close;wait=1','name=night;amount=1;hour=21;views=tree,close;wait=1'],size=(1600,900))
sheet(d,['noon','morning','eve','night'],['tree','close'],700); errors(d)
