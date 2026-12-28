"""Bake the Sky Sentry 1024px URP atlas. Run with Pillow and numpy."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import numpy as np
import math

out=Path(__file__).resolve().parents[1]/'paint'
rng=np.random.default_rng(7520)
size=(1024,1024)
gray=(128,136,144)
joint=(65,74,82)
edge=(167,174,176)
ink=(47,55,63)
amber=(183,139,62)
paint=Image.new('RGB',size,gray)
relief=Image.new('L',size,128)
mask=Image.new('RGBA',size,(34,255,0,87))
d,h,m=map(ImageDraw.Draw,(paint,relief,mask))
def line(points,c=joint,width=2,level=75):
    d.line(points,c,width,joint='curve')
    h.line(points,level,width,joint='curve')
def screw(x,y,r=3):
    x,y=int(x),int(y)
    for dx,dy,R,c,z in [(0,1,r+1,edge,142),(0,0,r+1,joint,65),(0,0,r,(114,119,121),129),(0,0,r//2,ink,70)]:
        b=(x+dx-R,y+dy-R,x+dx+R,y+dy+R)
        d.ellipse(b,c);h.ellipse(b,z)
    m.ellipse((x-r,y-r,x+r,y+r),(145,225,0,127))
def panel(x,y,X,Y,c=(119,127,136),r=9,bolts=True):
    for off,width,color,z in [(2,2,edge,157),(0,3,joint,52)]:
        box=(x+off,y+off,X+off,Y+off)
        d.rounded_rectangle(box,r,c,color,width)
        h.rounded_rectangle(box,r,124,z,width)
    if bolts:
        for i in [x+10,X-10]:
            for j in [y+10,Y-10]:screw(i,j,2)
# The moving shell itself uses the native Mercator material in SkySkin.
# These swatches serve physical hardware on the shell, not painted-on decals.
for k,(rgb,metallic,gloss) in enumerate([
    ((29,34,39),45,55),((65,72,79),74,84),((85,94,101),127,110),
    ((116,124,133),53,93),((154,160,164),63,100)]):
    a=10+k*92
    d.rectangle((a,5,a+86,79),rgb)
    m.rectangle((a,5,a+86,79),(metallic,247,0,gloss))
d.rectangle((88,96,260,425),(43,49,56))
m.rectangle((88,96,260,425),(78,176,0,69))
# Optics and shroud.
d.rectangle((544,65,594,117),(17,20,24))
m.rectangle((544,65,594,117),(25,170,0,34))
d.rectangle((609,8,814,394),(77,86,96))
panel(647,278,784,360,(90,98,105),6)
panel(643,90,797,146,(48,56,65),5,False)
for x in [667,772]:
    for r,c,z in [(17,(126,136,141),148),(15,(35,43,49),70),(12,(91,99,101),170),(10,(11,28,37),73),(7,(20,54,60),86)]:
        box=(x-r,120-r,x+r,120+r)
        d.ellipse(box,c);h.ellipse(box,z)
    m.ellipse((x-11,109,x+11,131),(95,250,0,225))
    d.arc((x-8,112,x+8,128),200,295,(115,165,174),2)
    d.ellipse((x-5,114,x-2,117),(159,211,221))
line([(705,117),(734,117)],ink,4,76)
# Rotating collar: planar polar UVs preserve bolt spacing and avoid a seam.
for r,c,z,metal,gloss in [(139,gray,126,33,90),(119,(118,126,132),133,55,102),(107,(81,88,92),85,120,122),(103,(152,158,161),153,160,135),(96,(54,62,68),79,130,101),(92,(97,105,113),136,142,123),(85,(38,46,51),68,156,115),(80,(117,122,127),145,132,140),(76,(70,79,85),100,78,99),(70,(93,101,111),129,66,98),(51,ink,77,125,87)]:
    b=(669-r,867-r,669+r,867+r)
    d.ellipse(b,c);h.ellipse(b,z);m.ellipse(b,(metal,242,0,gloss))
for i in range(24):
    a=i*math.pi/12
    screw(669+113*math.cos(a),867+113*math.sin(a),2)
    if i%3==0:
        x,y=math.cos(a),math.sin(a)
        line([(669+x*54,867+y*54),(669+x*69,867+y*69)],(53,58,63),1,89)
        screw(669+63*math.cos(a+.12),867+63*math.sin(a+.12),1)
# Gun cradle, recoil rings, rotary tubes. Centre line is z=0 at pixel 252.
def band(y,Y,c,met,gloss,level=128):
    box=(824,y,1023,Y)
    d.rectangle(box,c);m.rectangle(box,(met,245,0,gloss));h.rectangle(box,level)
band(0,229,(82,91,99),134,110)
for y in [109,133,160,174,185,198]:
    band(y,y+2,(42,47,53),145,112,82)
    band(y+3,y+4,(134,139,143),182,143,155)
band(188,200,(37,42,46),97,72,85)
band(204,211,(124,132,135),166,156)
band(240,1023,(56,63,71),146,111)
for z,Z in [(.15,.22),(.31,.36),(.77,.89),(1.22,1.32)]:
    y,Y=round(252+485*z),round(252+485*Z)
    band(y,Y,(78,85,94),125,93)
    for row in (y+4,Y-7):
        band(row,row+2,(40,47,54),177,98,85)
        band(row+3,row+4,(113,119,125),176,127,167)

    for x in (855,883,917,951,979):
        screw(x,(y+Y)//2,2)
for y,c in [(892,(79,76,72)),(909,(71,73,81)),(929,(55,62,72)),(946,(43,48,52)),(957,(104,108,113))]:
    band(y,967,c,141,88)
# Six faces of the tapered 35 mm sleeve, mapped along its elevation axis.
d.rectangle((9,464,503,968),(107,114,123))
m.rectangle((9,464,503,968),(56,255,0,83))
for x in range(32,477,74):
    line([(x,496),(x,923)],(137,141,144),2,144)
    if x<476:
        for y in (566,903):
            screw(x+37,y,3)
for y in (528,550,899,918):
    line([(21,y),(492,y)],(49,55,62),3,68)
    line([(21,y+3),(492,y+3)],(147,152,154),2,151)
for x in (32,106,180,254,328,402):
    for y in range(602,681,15):
        line([(x+22,y),(x+52,y)],(51,58,65),5,62)
        line([(x+22,y+3),(x+52,y+3)],(147,152,155),2,161)
# Directional rain streaks, varied satin finish and grime at recessed edges.
def field(a,b):
    z=rng.normal(0,1,(b,a)).astype(np.float32)
    return np.array(Image.fromarray(z).resize(size,Image.Resampling.BICUBIC))
cloud=field(30,30)*2.4+field(112,112)*2.3
grain=field(670,670)*2.4
streak=field(480,39)*.77
dark=np.maximum(0,126-np.array(relief.filter(ImageFilter.GaussianBlur(4)),float))
patina=cloud+grain+streak-dark*.75
Y,X=np.indices(size)
rho=np.hypot(X-669,Y-867)
seal=(rho<140)*(1+field(95,84)*.36)
patina-=seal*(23*np.exp(-((rho-107)/6)**2)+14*np.exp(-((rho-90)/5)**2)+7)
angle=np.arctan2(Y-867,X-669)
packedSeal=(rho>95)&(rho<140)
patina[packedSeal]-=12
oil=np.maximum(0,np.cos(angle*24))**7*np.exp(-((rho-114)/8)**2)
patina-=oil*17
patina-=seal*np.exp(-((rho-69)/5)**2)*13
patina[234:,824:]-=11
patina[885:960,824:]-=11
patina[81:224,824:]+=field(16,450)[81:224,824:]*2
patina[160:267,631:807]+=field(81,64)[160:267,631:807]*2
patina[246:258,640:801]-=9
for station in (340,416,652,890):
    patina[station-28:station+29,824:]-=14*np.exp(-np.abs(np.arange(-28,29))[:,None]/13)
patina[250:375,622:810]-=7
patina[0:81,0:480]+=field(135,84)[0:81,0:480]*4
patina[245:,824:]+=field(780,36)[245:,824:]*4
def save(name,a):
    Image.fromarray(np.clip(a,0,255).astype('uint8')).save(out/('Sky'+name+'.png'),compress_level=7)
save('Paint',np.asarray(paint)+patina[:,:,None])
packed=np.array(mask,float)
packed[:,:,1]-=dark*.83
packed[:,:,3]+=cloud*1.8+streak*2
packed[packedSeal,0]*=.48
packed[packedSeal,3]*=.78
packed[230:,824:,3]-=6
save('Mask',packed)
gy,gx=np.gradient(np.asarray(relief.filter(ImageFilter.GaussianBlur(.85)),float)+grain*.23)
v=np.stack([-gx,gy,np.full(size,61)],axis=2)
save('Normal',128+126*v/np.linalg.norm(v,axis=2,keepdims=True))

# The armour unwrap is separate from the hardware. R modulates installed
# paint, GB encode tangent slopes and A varies sheen. No donor pixels stored.
from scipy.ndimage import gaussian_filter as blur
S=Image.new('L',size,0)
H=Image.new('L',size,128)
P=Image.new('L',size,128)
D=Image.new('L',size,0)
E=Image.new('L',size,0)
s,h,p,d,e=map(ImageDraw.Draw,(S,H,P,D,E))
def path(pts,width=2):
    s.line(pts,235,width,joint='curve')
    h.line(pts,57,width,joint='curve')
    p.line(pts,70,width,joint='curve')
def rivet(x,y,r=2):
    x,y=round(x),round(y)
    b=x-r,y-r,x+r,y+r
    p.ellipse(b,115,79);h.ellipse(b,152,73)
    d.ellipse(b,172);s.ellipse(b,84)
    p.point((x,y),52)
def stencil(x,y,text,pt=8):
    font=ImageFont.truetype('bahnschrift.ttf',pt)
    p.text((x,y),text,57,font=font,spacing=0)
def latch(x,y):
    b=x-10,y-4,x+10,y+4
    h.rounded_rectangle(b,2,61);p.rounded_rectangle(b,2,63)
    d.rounded_rectangle(b,2,178)
    h.rectangle((x-7,y-2,x+7,y+1),172)
    p.rectangle((x-7,y-2,x+7,y+1),140)
    s.rounded_rectangle(b,2,outline=200)
def cover(x,y,X,Y,r=6):
    b=x,y,X,Y
    p.rounded_rectangle(b,r,123,63,2)
    h.rounded_rectangle(b,r,122,49,2)
    s.rounded_rectangle(b,r,outline=237,width=2)
    for i in (x+8,X-8):
        for j in (y+8,Y-8):rivet(i,j)
# Port and starboard access to the feeder. Dirt collects under the rotary
# latches and at the bottom edge. Stencil reads upright from each side.
for cy,sign in ((112,1),(327,-1)):
    def side(z,y):return (round(748+sign*285*z),round(cy-y*303))
    a,b=sorted([side(-.64,0)[0],side(-.055,0)[0]])
    cover(a,cy-62,b,cy-10)
    for x in (a+25,b-25):latch(x,cy-36)
    stencil(a+53,cy-45,'GUN ACCESS\nPUSH TO OPEN',8)
    for z in (-.35,.30,.36):
        rivet(*side(z,.176))
    path([side(.334,.236),side(.334,-.239)])
    path([side(-.74,0),side(.836,0)],1)
    e.line([side(-.735,.228),side(.45,.228),side(.838,0),side(.453,-.228),side(-.53,-.228),side(-.748,0),side(-.735,.228)],234,3)
    path([side(-.73,.219),side(.447,.219),side(.821,0)],1)
    for z in np.arange(-.46,.45,.105):
        rivet(*side(z,-.20),1)
    for z in (.04,.12,.20):
        rivet(*side(z,.203),1)
    d.line([side(-.55,-.222),side(.441,-.222)],90,5)
    x,y=side(.146,.111)
    p.polygon([(x-7,y+6),(x,y-7),(x+7,y+6)],outline=61,width=2)
    p.line((x,y-2,x,y+2),67,2)
    stencil(x-16,y+8,'CAUTION',7)
# Roof split, cooler flange, sensor foot and carbon residue at the mantlet.
def top(x,z):return (round(242+x*330),round(318-z*330))
path([top(-.055,-.75),top(-.055,.22)])
path([top(-.055,-.372),top(.5,-.372)])
for x in (-.475,.475):
    for z in (-.71,-.35,.01,.38):rivet(*top(x,z))
    for z in (.12,.295):
        d.line([top(x,z),top(x,z-.085)],82,3)
for k in (-1,1):
    edge=[top(k*x,z) for x,z in ((.50,-.749),(.50,.46),(.588,.882),(.232,.882),(.231,.219))]
    e.line(edge,237,4)
    path([top(k*.50,.46),top(k*.23,.46)],2)
    d.line([top(k*.229,.20),top(k*.233,.89)],230,13)
    d.line([top(k*.268,.20),top(k*.264,.89)],98,12)
    for x in (.263,.445):
        rivet(*top(k*x,.436))
    for z in (.53,.59,.65,.71,.77):
        p.line([top(k*.312,z),top(k*.312,z+.035)],76,2)
    x,y=top(k*.401,.66)
    stencil(x-16,y-6,'NO STEP',8)
d.line([top(-.227,.22),top(.227,.22)],239,16)
e.line([top(-.5,-.75),top(.5,-.75)],255,5)
for x,z,X1,Z in [(-.456,.025,-.101,-.684),(.108,.023,.415,-.254)]:
    box=(*top(x,z),*top(X1,Z))
    s.rounded_rectangle(box,3,outline=240,width=3)
    d.rounded_rectangle(box,3,fill=182)
    h.rounded_rectangle(box,3,outline=51,width=3)
cover(281,457,375,541)
latch(326,486)
stencil(301,502,'ELECTRICAL\n   ISOLATE',8)
# Back, inner jaws and lower inspection skin.
cover(600,482,882,603,11)
for x in (629,852):latch(x,549)
for x in range(647,843,47):rivet(x,494)
stencil(710,537,'SERVICE PANEL',9)
d.rectangle((520,693,982,958),212)
for k in (-1,1):
    cover(240+k*118-40,727,240+k*118+40,832)
    path([(240+k*70,677),(240+k*70,898)])
d.ellipse((110,680,373,893),165)
# Multi-scale occlusion follows the actual seams, exposed edges, tool marks
# and gravity. Keep the finish matte except at small chips and worn lips.
def f(im):return np.asarray(im,np.float32)/255
joints=f(S); dirt=f(D); exposed=f(E)
noise=field(166,144); dust=field(47,52)
fine=field(960,954)
flow=field(448,23)
stain=blur(joints,4)*1.8+blur(dirt,6)*.75+blur(joints,13)*2
rim=blur(exposed,2)*1.6+blur(joints,1.9)*.65
chips=rim*np.clip((fine*.43+noise*.52+dust*.35-.32)*1.65,0,1)
height=blur(f(H)*255,1.02)+1.6*noise+.57*fine+chips*7
dy,dx=np.gradient(height)
r=np.asarray(P,float)
tone=blur(r,.53)+dust*1.72+noise*2.63+flow*1.06+fine*1.97
tone-=stain*np.clip(27+10*noise+9*dust+7*flow,11,53)
tone+=chips*46+rim*11-2*dy-1.2*dx
sheen=125+19*rim+chips*57-stain*48+noise*6
save('Weather',np.stack([tone,128-2.1*dx,128+2.1*dy,sheen],axis=-1))
