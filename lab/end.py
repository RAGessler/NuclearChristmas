from run import *
J=['name=one;amount=.9;views=low;wait=.8','name=two;leave=Free Flight - Inverno Highlands;views=runway;amount=.2;wait=1.5']
X=['name=n;amount=1;hour=21;weather=.6;views=tree,base;wait=1.8']+[f'name=v{int(a*100)};amount={a};views=peak,low;wait=1.2' for a in (0,.3,.6,1)]
d,e=both(('end','heartland',J),('end','ignus',X))
for q in (d,e): notes(q,'WEATHER','TINT','GRASS','MASK','COVER','STEP')
errors(d,e)
J=LAB/'jobs'; O=pathlib.Path(__file__).resolve().parents[1]/'docs'
P=[(J/'trees-heartland/sun_low.png','Heartland, full snow'),(J/'cargo-inverno/p_cockpit.png','Snowstorm from the C-75'),(J/'trees-ignus/w55_low.png','Ignus, light snowfall'),(J/'end-heartland/two_runway.png','Inverno, half snowed in'),(e/'n_tree.png','Christmas tree at an airbase'),(J/'xmas2-ignus/night_base.png','Lights on the roofs')]
from PIL import ImageFont
f=ImageFont.truetype('arialbd.ttf',24)
def grid(items,cols,out,w=800):
    h=w*9//16; s=Image.new('RGB',(w*cols,h*((len(items)+cols-1)//cols))); g=ImageDraw.Draw(s)
    for i,(p,t) in enumerate(items):
        x,y=w*(i%cols),h*(i//cols); s.paste(Image.open(p).convert('RGB').resize((w,h)),(x,y)); g.text((x+14,y+10),t,font=f,fill='white',stroke_width=2,stroke_fill='black')
    s.save(O/out,quality=88); print(O/out)
grid(P,2,'overview.jpg'); grid([(e/f'v{a}_{v}.png',f'snow {a}%') for v in ('peak','low') for a in (0,30,60,100)],4,'build-up.jpg',560)
