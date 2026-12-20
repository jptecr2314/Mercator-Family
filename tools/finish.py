"""Build the original AC-75 paint, plate seams and wear in UV space. No game textures used."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np, sys, os
dest=Path(sys.argv[1])
dest.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(7508)
fontfile=str(Path(os.environ["WINDIR"])/"Fonts/bahnschrift.ttf")
def texture(name,w,h):
    global plate,draw,size,kind
    size=w,h
    kind=name
    plate=Image.new("RGB",size,(220,220,220))
    draw=ImageDraw.Draw(plate)
def noise(w,h):
    return np.asarray(Image.fromarray(rng.normal(size=(h,w)).astype("f")).resize(size,Image.Resampling.BICUBIC))
def finish(wear=1,soot=0):
    w,h=size
    base=np.array(plate,dtype="f")
    # Independent spray mottling, scuffs, slipstream streaks and streaking from recessed edges.
    d=np.minimum(0,base[:,:,1]-194)
    dirt=np.array(Image.fromarray(d).resize((w,h//8)).resize(size))
    y=np.linspace(0,1,h)[:,None]
    grit=2.5*noise(w,h)+3.2*noise(w//4,h//4)+3.6*noise(w//16,h//17)+3.2*noise(w//45,h//38)
    trail=1.9*noise(w//2,h//45)+3*noise(w//8,h//70)
    stain=(np.abs(noise(w//15,h//28))+.2)*10*np.maximum(0,(y-.64)*2.8)*soot
    base+=((grit+trail)*wear+np.maximum(dirt,-50)*.44-stain)[:,:,None]
    tex=Image.fromarray(np.clip(np.rint(base/2)*2,0,255).astype("uint8"))
    tex.save(dest/(kind+'.png'))
def shade(x):return (x,x,x)
def rivet(x,y,r=2):
    draw.ellipse((x-r,y-r,x+r,y+r),fill=shade(120))
    draw.ellipse((x-r+1,y-r+1,x+r-1,y+r-1),fill=shade(201))
    draw.point((x,y+1),shade(240))
def hatch(x,y,w,h,r=8,lum=213):
    draw.rounded_rectangle((x,y,x+w,y+h),r,shade(lum),shade(124),2)
    draw.rounded_rectangle((x+2,y+2,x+w-2,y+h-2),r-1,outline=shade(235))
    for xx in (x+9,x+w-9):
        for yy in (y+9,y+h-9):rivet(xx,yy)
def stencil(x,y,s,f=14,c=(100,110,117),rev=False):
    font=ImageFont.truetype(fontfile,f)
    patch=Image.new("L",(int(font.getlength(s)+4),int(f*1.5)))
    ImageDraw.Draw(patch).text((2,0),s,font=font,fill=255)
    patch=patch.transpose(Image.Transpose.TRANSVERSE if rev else Image.Transpose.TRANSPOSE)
    plate.paste(c,(x,y),patch)
def seam(x,y,x1,y1):
    draw.line((x+1,y+1,x1+1,y1+1),fill=shade(246))
    draw.line((x,y,x1,y1),fill=shade(130),width=2)
    n=int(np.hypot(x-x1,y-y1)/23)
    for i in range(n):
        u=(i+.45)/n
        rivet(int(x+(x1-x)*u)+(7 if x1==x else 0),int(y+(y1-y)*u)+(7 if y1==y else 0))
texture("Cowl",2048,1024)
for x in (95,365,710,889,1159,1338,1683,1953): seam(x,113,x,832)
for y in (125,235,665,815):seam(0,y,2047,y)
for x in (512,1536):
    s=1 if x==1536 else -1
    def X(q,w=0):return x+(q if s==1 else -q-w)
    def badge(q,y,t,f=14,c=(94,106,113)):stencil(X(q,int(f*1.5)),y,t,f,c,s<0)
    hatch(X(-79,140),284,140,262,18)
    hatch(X(96,64),324,64,95,10,209)
    hatch(X(-230,84),482,84,126,12,214)
    hatch(X(67,94),704,94,55)
    for q in [-39,9]:
        for y in (300,526):
            xx=X(q,15)
            draw.rounded_rectangle((xx,y,xx+15,y+7),2,shade(104))
            draw.rectangle((xx+3,y+2,xx+12,y+4),fill=shade(175))
    for i in range(7):
        y=505+i*16
        draw.rounded_rectangle((X(87,48),y,X(87,48)+48,y+7),3,shade(87),shade(186))
        draw.line((X(87,48),y+8,X(87,48)+48,y+8),shade(248),1)
    badge(-7,335,"NO STEP",17)
    badge(16,335,"SERVICE ACCESS",10)
    badge(-121,149,"PROP",15,(154,80,64))
    badge(-28,697,"CAUTION",14)
    badge(-8,695,"HOT EXHAUST",10)
    for q in (192,210,228):
        badge(q,254,"II   III    I  II",11)
    for q in (-104,124):
        xx=X(q,12)
        draw.rectangle((xx,176,xx+12,211),fill=(233,157,67))
    for loc in (-335,243):
        hatch(X(loc,75),319,75,275,10,209)
for x in (26,1000,1912):
    for i in range(9):
        hatch(x+i*10,700,6,63,3,121)
finish(1.11,1.8)
texture("Strut",512,512)
for i in range(140):
    x,y=rng.integers(0,510,2)
    draw.line((x,y,x+int(rng.integers(-2,2)),y+int(rng.integers(2,21))),shade(int(rng.integers(179,236))))
finish(.92)
texture("Mantlet",1024,512)
for x in (94,288,435,595,754,948):
    seam(x,0,x,511)
for x in (172,685):
    hatch(x,246,82,155,12,203)
    stencil(x+25,270,"LIFT HERE",13,(92,101,98),x<512)
    for j in range(3):stencil(x+43+j*7,272,"II  I  III   II   IV",7,(119,127,123),x<512)
    hatch(x+133,180,79,111,9,211)
    for j in range(4):draw.rounded_rectangle((x+149,204+j*15,x+196,208+j*15),2,shade(109))
    for xx in [x-53,x-31]:
        draw.polygon([(xx,154),(xx+12,154),(xx+20,195),(xx+8,195)],fill=(239,167,82))
seam(0,81,1023,81)
seam(0,438,1023,438)
finish(1.16)
texture("Blade",256,768)
draw.rectangle((0,0,255,767),fill=(53,61,68))
for x in range(22):
    draw.line((x,0,x,768),shade(int(133+85*(1-x/22))))
for y,h,c in [(0,24,(175,182,179)),(24,10,(51,57,62)),(34,49,(232,171,63)),(87,7,(205,205,189))]:
    draw.rectangle((0,y,255,y+h),fill=c)
draw.rectangle((35,613,70,676),fill=(140,143,138))
for y in range(620,670,8):draw.line((37,y,68,y),fill=(92,97,99),width=2)
finish(.63)
