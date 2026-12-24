"""The file as it is handed out, with none of the test tools: does it load, start and stay quiet?"""
from run import *
W=(sys.argv+["inverno"])[1]; d=run("ship",W,[],wall=40); t=(GAME/"BepInEx/LogOutput.log").read_text(errors="replace"); print(t[-700:])
print('exceptions in the game log:',(d/'game.log').read_text(errors='replace').count('Exception'))
l=GAME/'BepInEx/config/ragessler.nuclearchristmas.lying.txt'; print(l.read_text() if l.exists() else 'no saved snow yet: it is first saved after a minute'); print((GAME/'BepInEx/config/ragessler.nuclearchristmas.cfg').read_text()[:900])
