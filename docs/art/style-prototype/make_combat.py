import sys; sys.path.insert(0,'/tmp/style')
import cv2, numpy as np, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from helpers import *
SRC='/workspace/hexwrath-web/unity/Docs/overnight/88_boss_mesale_temiz.png'
OUT='/workspace/hexwrath-web/docs/art/style-prototype/'
W,H=1280,720
img=cv2.imread(SRC)
# ---------- 3D pass: painterly posterize + ink edges, keep it dark (grimdark)
s=cv2.bilateralFilter(img,d=9,sigmaColor=50,sigmaSpace=9); s=cv2.bilateralFilter(s,d=7,sigmaColor=40,sigmaSpace=7)
lab=cv2.cvtColor(s,cv2.COLOR_BGR2Lab).astype(np.float32); L=lab[...,0]/255.0
edges=np.array([0.0,0.07,0.15,0.28,0.46,0.70,1.001]); idx=np.digitize(L,edges)-1
Lq=(edges[idx]+edges[np.minimum(idx+1,len(edges)-1)])/2; lab[...,0]=np.clip(Lq*255,0,255)
base=cv2.cvtColor(lab.astype(np.uint8),cv2.COLOR_Lab2BGR).astype(np.float32)/255.0
base=np.power(np.clip(base,0,1),0.74)          # slight lift so cel steps read
g=cv2.cvtColor(s,cv2.COLOR_BGR2GRAY); gb=cv2.GaussianBlur(g,(0,0),1.0)
mag=np.sqrt(cv2.Sobel(gb,cv2.CV_32F,1,0,ksize=3)**2+cv2.Sobel(gb,cv2.CV_32F,0,1,ksize=3)**2)
e=(mag>max(np.percentile(mag,89),16)).astype(np.uint8)*255
e=cv2.dilate(e,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(3,3)))
e=cv2.GaussianBlur(e,(3,3),0.45).astype(np.float32)/255.0
INKB=np.array([0x0e,0x09,0x0b],np.float32)/255.0
base=base*(1-e[...,None]*0.85)+INKB*e[...,None]*0.85
im=Image.fromarray(cv2.cvtColor((np.clip(base,0,1)*255).astype(np.uint8),cv2.COLOR_BGR2RGB)).convert('RGBA')
# ---------- halftone on shadow zones only (floor + upper wall band)
mask=Image.new('L',(W,H),0); md=ImageDraw.Draw(mask)
md.polygon([(0,540),(1280,540),(1280,720),(0,720)],fill=255)
md.rectangle((250,150,1030,330),fill=255)
im=Image.alpha_composite(im,halftone_mask((W,H),mask,period=5.5,angle=27,color=INK,strength=0.42,rmax=0.5))
D=ImageDraw.Draw(im,'RGBA'); ink=INK+(255,); GOLD=(255,217,125,255)
# ember glow steps (cel bloom: 2 concentric flat halos)
hl=Image.new('RGBA',(W,H),(0,0,0,0)); hd2=ImageDraw.Draw(hl)
for cx,cy in [(395,182),(880,182)]:
    for rr_,aa in [(86,26),(66,30),(48,38),(32,52)]:
        hd2.ellipse((cx-rr_,cy-rr_,cx+rr_,cy+rr_),fill=(255,150,80,aa))
hl=hl.filter(ImageFilter.GaussianBlur(14)); im=Image.alpha_composite(im,hl); D=ImageDraw.Draw(im,'RGBA'); ink=INK+(255,)
# ---------- ink contours: arena arch + gate (bold, comic paneling)
for pts in [[(335,330),(335,150),(470,150)],[(810,150),(945,150),(945,330)],[(560,330),(560,250),(720,250),(720,330)]]:
    D.line(pts,fill=ink,width=6,joint='curve')
# arena ritual ring: gold stroke, ink outline
D.ellipse((352,296,928,430),outline=ink,width=11); D.ellipse((352,296,928,430),outline=(255,179,110,255),width=5)
# small impact burst near boss core
random.seed(7)
for i in range(16):
    a=random.uniform(0,2*math.pi); r0=random.uniform(24,34); r1=random.uniform(48,74)
    D.line([(640+math.cos(a)*r0,300+math.sin(a)*r0),(640+math.cos(a)*r1,300+math.sin(a)*r1)],fill=(255,217,125,random.randint(120,200)),width=random.choice([2,3]))
# ---------- viewmodel: model C as flat cardboard cel (pala)
# forearm
arm=[(1040,720),(1050,640),(1080,600),(1150,615),(1200,660),(1260,720)]
D.polygon(arm,fill=(216,177,132,255)); D.line(arm+[arm[0]],fill=ink,width=7,joint='curve')
# sleeve cuff
cuff=[(1080,600),(1150,615),(1150,668),(1072,660)]
D.polygon(cuff,fill=(58,42,20,255)); D.line(cuff+[cuff[0]],fill=ink,width=6,joint='curve')
# arm cel shadow (flat second tone) + halftone
sh=[(1200,660),(1260,720),(1180,720),(1160,680)]
D.polygon(sh,fill=(164,124,83,255))
# knuckle lines
D.line([(1100,630),(1118,690)],fill=ink,width=4); D.line([(1128,634),(1146,696)],fill=ink,width=4)
# blade (Kör Pala): broad, chipped edge
blade=[(1112,612),(1100,470),(1112,380),(1136,372),(1170,450),(1188,626)]
D.polygon(blade,fill=(201,215,223,255)); D.line(blade+[blade[0]],fill=ink,width=7,joint='curve')
# blade fuller + bevel tone
D.line([(1134,600),(1128,470),(1136,400)],fill=(95,109,120,255),width=5)
D.polygon([(1146,400),(1170,450),(1188,626),(1160,620)],fill=(140,152,160,255))
D.line([(1138,384),(1150,470),(1164,610)],fill=ink,width=3)
# guard + grip + rune
D.polygon([(1090,606),(1206,624),(1202,650),(1086,632)],fill=(164,124,83,255),outline=ink)
D.polygon([(1118,634),(1166,642),(1158,720),(1108,720)],fill=(140,31,43,255),outline=ink)
D.polygon([(1138,660),(1148,678),(1138,696),(1128,678)],fill=(255,217,125,255),outline=ink)
# arm halftone shadow dots
hm=Image.new('L',(W,H),0); hd=ImageDraw.Draw(hm); hd.polygon(sh,fill=255)
im=Image.alpha_composite(im,halftone_mask((W,H),hm,period=5,angle=27,color=INK,strength=0.85,rmax=0.56))
D=ImageDraw.Draw(im,'RGBA')
# ---------- HUD
def box(b,r=12,fill=(27,21,32,255),outline=INK,ow=4,shadow=(5,5)):
    panel(D,b,r,fill,outline,ow,shadow=shadow)
# CAN panel (covers old top-left)
box((12,8,330,134),r=14)
D.text((32,20),'CAN',font=font('bangers',28),fill=(240,233,221,255),stroke_width=2,stroke_fill=ink)
D.text((312,24),'100 / 100',font=font('barlow',24),fill=(240,233,221,255),anchor='ra')
D.rounded_rectangle((32,74,312,112),radius=7,fill=(11,9,14,255),outline=ink,width=4)
D.rounded_rectangle((37,79,307,107),radius=4,fill=(224,73,69,255))
D.polygon([(41,81),(150,81),(118,105),(41,105)],fill=(255,255,255,34))
D.text((48,82),'100',font=font('barlow',20),fill=(255,255,255,235))
box((12,140,330,186),r=10,shadow=(4,4))
dia(D,38,168,9,GOLD,ink,2); D.text((54,144),'KOR 0  ·  ESER 0',font=font('bangers',25),fill=GOLD,stroke_width=2,stroke_fill=ink)
# minimap
box((12,192,264,352),r=14)
nodes=[(58,244,'h'),(116,244,'x'),(176,244,'x'),(116,296,'x'),(228,296,'b')]
D.line([(58,244),(176,244)],fill=(164,124,83,255),width=4); D.line([(116,244),(116,296)],fill=(164,124,83,255),width=4); D.line([(176,244),(228,296)],fill=(164,124,83,255),width=4)
for mx,my,t in nodes:
    col=(58,42,20,255) if t!='b' else (11,9,14,255)
    D.rounded_rectangle((mx-17,my-17,mx+17,my+17),radius=6,fill=col,outline=(255,217,125,255) if t=='h' else ((216,177,132,255) if t=='x' else (167,154,157,255)),width=4)
dia(D,58,244,8,GOLD,ink,2)
skull(D,228,296,10,(167,154,157,255),ink,2)
# top-center title banner (covers old)
box((408,6,872,86),r=10,fill=(11,9,14,240),ow=4,shadow=(4,4))
D.text((640,8),'KÜLLÜ KATEDRAL',font=font('bangers',46),fill=(240,233,221,255),stroke_width=4,stroke_fill=ink,anchor='ma')
D.text((640,58),'KAT 1 · ODA 1/7 · GİRİŞ',font=font('barlow',20),fill=(167,154,157,255),anchor='ma')
# top-right buttons (cover old)
x=800
D.rectangle((1180,70,1280,120),fill=(11,9,14,255))
for t in ['DURAKLAT · ESC','BÜYÜ ÇEMBERİ · C','SES: AÇIK']:
    w=int(D.textlength(t,font=font('barlow',20)))+34
    box((x,72,x+w,116),r=8,shadow=(4,4)); D.text((x+17,80),t,font=font('barlow',20),fill=(240,233,221,255)); x+=w+10
# boss nameplate (covers old)
box((490,156,790,244),r=10,fill=(11,9,14,250),ow=4,shadow=(4,4))
D.text((640,162),'KÜL MUHAFIZI',font=font('bangers',36),fill=(255,217,125,255),stroke_width=4,stroke_fill=ink,anchor='ma')
D.rounded_rectangle((546,212,734,234),radius=5,fill=(11,9,14,255),outline=ink,width=4)
D.rounded_rectangle((551,217,640,229),radius=3,fill=(255,122,51,255))
# thumb controls (cover old ones)
def ring(cx,cy,r,fill=(27,21,32,255)):
    D.ellipse((cx-r-5,cy-r-5,cx+r+5,cy+r+5),fill=ink)
    D.ellipse((cx-r,cy-r,cx+r,cy+r),fill=fill,outline=(216,177,132,255),width=5)
    D.arc((cx-r+14,cy-r+14,cx+r-14,cy+r-14),start=205,end=325,fill=(255,255,255,55),width=7)
ring(160,600,100)
D.arc((160-62,600-62,160+62,600+62),start=0,end=360,fill=(164,124,83,255),width=4)
D.ellipse((144,584,176,616),fill=(255,217,125,255),outline=ink,width=4)
ring(985,410,74)
D.text((985,376),'BLOK',font=font('bangers',32),fill=(240,233,221,255),stroke_width=2,stroke_fill=ink,anchor='ma')
D.text((985,414),'ATILMA',font=font('barlow',20),fill=(167,154,157,255),anchor='ma')
ring(985,560,66)
# fire emblem flat cel
D.ellipse((950,550,1014,614),fill=(255,100,41,255),outline=ink,width=5)
D.polygon([(982,558),(998,586),(990,600),(982,606),(970,600),(964,586)],fill=(255,217,125,255),outline=ink)
ring(1120,560,66)
# pala icon
D.polygon([(1086,548),(1150,564),(1146,574),(1084,558)],fill=(216,177,132,255),outline=ink)
D.rectangle((1074,548,1092,570),fill=(164,124,83,255),outline=ink,width=4)
# caption
D.rounded_rectangle((470,676,810,708),radius=8,fill=(11,9,14,240),outline=(216,177,132,255),width=3)
D.text((640,679),'MOCKUP · BORDERLANDS × GRIMDARK',font=font('barlow',21),fill=(240,233,221,255),anchor='ma')
im.convert('RGB').save(OUT+'combat_new.png')
# ---------- comparison sheet: old | new
old=Image.open(SRC).convert('RGB')
sheet=Image.new('RGB',(W*2+24,H+70),(11,9,14))
sheet.paste(old,(0,70)); sheet.paste(im.convert('RGB'),(W+24,70))
sd=ImageDraw.Draw(sheet)
sd.text((24,14),'ESKİ · şimdiki kare (88)',font=font('barlow',34),fill=(167,154,157,255))
sd.text((W+48,14),'YENİ · Borderlands × grimdark (mockup)',font=font('barlow',34),fill=(255,217,125,255))
sheet.save(OUT+'compare_combat.png')
print('ok')
