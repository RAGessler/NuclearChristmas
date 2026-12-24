"""Lights on one ship of every kind, by night and at dusk."""
from run import *
S='AssaultCarrier1,Corvette1,Destroyer1,FleetCarrier1,LandingCraft1,Frigate1,SmallCarrier1,PatrolBoat1'
d=run('ships','ignus',['fleet=all','name=n;amount=1;hour=21;views='+S+';wait=.8','name=d;amount=1;hour=17.6;views='+S+';wait=.6','sink=1'])
sheet(d,['n','d'],S.split(',')[:4],800,'one.png'); sheet(d,['n','d'],S.split(',')[4:],800,'two.png'); notes(d,'WEATHER','TINT','GRASS','MASK','COVER','LIT lights of q','LIT lights of a'); errors(d)
