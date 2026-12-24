"""Turns filmed frames into looping GIFs, and copies the chosen stills."""
import pathlib,sys
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
J=pathlib.Path(__file__).resolve().parents[3]/'NuclearOption-SnowLab/jobs'; O=pathlib.Path(__file__).resolve().parents[1]/'docs/storm'
def gif(a):
    where,scene,name,w=a; F=[Image.open(p).convert('RGB').resize((w,w*9//16),Image.LANCZOS) for p in sorted((J/where).glob(f'film_{scene}_*.jpg'))]
    n=12; keep=F[n:-n]+[Image.blend(F[len(F)-n+i],F[i],(i+1)/(n+1)) for i in range(n)] # the end melts into the beginning
    mix=Image.new('RGB',(w,w*9//16*3)); [mix.paste(keep[i*len(keep)//3],(0,i*w*9//16)) for i in range(3)]
    # GIFs have 256 colours: a quarter of them are kept for the few bright pixels of the coloured lights, which would otherwise turn grey.
    import numpy as np
    x=np.asarray(mix).reshape(-1,3).astype(int); lamps=x[(x.max(1)-x.min(1)>70)&(x.max(1)>120)]
    few=64 if len(lamps)>200 else 0; P=mix.quantize(256-few,method=Image.MEDIANCUT).getpalette()[:3*(256-few)]
    if few:
        m=int(len(lamps)**.5); P+=Image.fromarray(lamps[:m*m].reshape(m,m,3).astype('uint8')).quantize(few,method=Image.MEDIANCUT).getpalette()[:3*few]
    pal=Image.new('P',(1,1)); pal.putpalette(P+[0]*(768-len(P))); G=[f.quantize(palette=pal,dither=Image.NONE if 'tree' not in scene and 'close' not in scene else Image.FLOYDSTEINBERG) for f in keep]
    G[0].save(O/name,save_all=True,append_images=G[1:],duration=50,loop=0,optimize=True); return f'{name} {len(G)} frames {(O/name).stat().st_size/1e6:.1f} MB'
if __name__=='__main__':
    W=int((sys.argv+['720'])[1])
    for a,b in (('stills-ignus/dusk_tree','tree-dusk'),('stills-ignus/dusk_close','tree-close'),('stills-heartland/day_city','city-day'),('stills-heartland/dusk_street','city-dusk'),('stills-ignus/day_low','ignus-day'),('stills-heartland/dusk_Frigate1','frigate-dusk'),('stills-heartland/day_base','airbase-day')): Image.open(J/f'{a}.png').convert('RGB').save(O/f'{b}.jpg',quality=92)
    with ProcessPoolExecutor(4) as p: print(*p.map(gif,[('film-ignus','dusk_tree','tree.gif',W),('film-ignus','dusk_close','tree-close.gif',W),('film-heartland','day_city','city.gif',W*8//9),('film-heartland','dusk_Frigate1','frigate.gif',W)]),sep='\n')
