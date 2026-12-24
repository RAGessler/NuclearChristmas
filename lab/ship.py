"""The file as it is handed out, with none of the test tools: does it load, start and stay quiet?"""
from run import *
d=run('ship','inverno',[],wall=28); t=(GAME/'BepInEx/LogOutput.log').read_text(errors='replace'); print(t[-1500:])
print('exceptions in the game log:',(d/'game.log').read_text(errors='replace').count('Exception'))
print((GAME/'BepInEx/config/ragessler.whiteout.lying.txt').read_text()); print((GAME/'BepInEx/config/ragessler.whiteout.cfg').read_text()[:900])
