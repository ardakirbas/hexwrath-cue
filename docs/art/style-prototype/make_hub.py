import sys; sys.path.insert(0,'/tmp/style')
import math
from PIL import Image, ImageDraw
from helpers import *
OUT='/workspace/hexwrath-web/docs/art/style-prototype/'
SRC='/workspace/hexwrath-web/unity/Docs/overnight/87_hub844_cakisma_yok.png'
W,H=844,390
im=Image.new('RGBA',(W,H),(11,9,14,255)); D=ImageDraw.Draw(im,'RGBA'); ink=INK+(255,)
P=(20,16,24,255); P2=(27,21,32,255); P3=(43,34,50,255); SEL=(58,42,20,255); GOLD=(255,217,125,255); BR=(216,177,132,255); MUT=(167,154,157,255); INKC=(240,233,221,255); EMB=(255,179,110,255); FIRE=(255,100,41,255); WATER=(59,158,255,255)
# top bar
panel(D,(10,8,W-10,46),10,P,INK,4,shadow=(4,4))
dia(D,32,27,11,GOLD,ink,2); D.text((48,9),'ÇEMBER',font=font('bangers',32),fill=GOLD,stroke_width=3,stroke_fill=ink)
D.text((176,19),'DAİREYİ SEN ÇİZ · 12 DİLİM · KOR KIRIĞI',font=font('barlow',16),fill=MUT)
panel(D,(742,14,W-20,40),8,P2,INK,3,shadow=(3,3)); D.text((760,15),'‹ GERİ',font=font('bangers',22),fill=GOLD,stroke_width=2,stroke_fill=ink)
# left wheel panel
panel(D,(10,54,320,H-10),12,P,INK,4,shadow=(5,5))
D.text((24,60),'DAİREYİ SEN ÇİZ · 12 DİLİM',font=font('bangers',22),fill=INKC,stroke_width=2,stroke_fill=ink)
cx,cy,R=165,205,112
D.ellipse((cx-R-6,cy-R-6,cx+R+6,cy+R+6),fill=ink)
D.ellipse((cx-R,cy-R,cx+R,cy+R),fill=P2,outline=BR,width=4)
for i in range(12):
    a0=-90+i*30-13.5; a1=-90+i*30+13.5
    col=WATER if i==4 else (FIRE if i==3 else P3)
    D.pieslice((cx-94,cy-94,cx+94,cy+94),a0,a1,fill=col,outline=ink,width=3)
for i in range(12):
    a=math.radians(-90+i*30); x=cx+math.cos(a)*68; y=cy+math.sin(a)*68
    if i in (3,4):
        dia(D,x,y,8,GOLD,ink,2)
    else:
        D.rounded_rectangle((x-8,y-5,x+8,y+8),radius=3,fill=INK,outline=MUT,width=2); D.arc((x-5,y-12,x+5,y-1),180,360,fill=MUT,width=2)
D.ellipse((cx-60,cy-60,cx+60,cy+60),fill=P,outline=BR,width=4)
D.text((cx,cy-42),'DAİREYİ SEN ÇİZ',font=font('bangers',19),fill=GOLD,stroke_width=2,stroke_fill=ink,anchor='ma')
D.text((cx,cy-14),'3 / 36 OYMA · 0 AĞIR',font=font('barlow',15),fill=MUT,anchor='ma')
D.text((cx,cy+4),'12 DİLİM · DÖNGÜ 1',font=font('barlow',15),fill=MUT,anchor='ma')
# legend
D.rounded_rectangle((24,338,36,350),radius=3,fill=WATER,outline=ink,width=2); D.text((42,334),'Oyun içi dilim',font=font('barlow',15),fill=INKC)
D.rounded_rectangle((140,338,152,350),radius=3,fill=FIRE,outline=ink,width=2); D.text((158,334),'Oyulmuş',font=font('barlow',15),fill=INKC)
D.rounded_rectangle((222,338,234,350),radius=3,fill=P3,outline=MUT,width=2); D.text((240,334),'Kilitli',font=font('barlow',15),fill=MUT)
D.text((24,358),'Ateş dilimi kendi rengiyle yanıyor · 2/3 oyma.',font=font('barlow',15),fill=GOLD)
x0,x1=330,W-10
def section(y0,y1,title,sub,right):
    panel(D,(x0,y0,x1,y1),12,P,INK,4,shadow=(5,5))
    dia(D,x0+22,y0+17,8,GOLD,ink,2)
    D.text((x0+36,y0+2),title,font=font('bangers',24),fill=GOLD,stroke_width=3,stroke_fill=ink)
    tw=D.textlength(title,font=font('bangers',24))
    D.text((x0+44+tw,y0+12),sub,font=font('barlow',14),fill=MUT)
    panel(D,(x1-104,y0+6,x1-12,y0+32),7,P2,BR,3,shadow=(2,2)); D.text((x1-58,y0+8),right,font=font('barlow',15),fill=GOLD,anchor='ma')
# ---- section 1: ATEŞ DİLİMİ
section(54,170,'ATEŞ DİLİMİ','Oyma 2/3 · oyma 3 kuralı değiştirir','3 OYMA')
rows=[('1','Havuza yeni seçenek','Ateş: bitiş fırını ya da asit havuzuna girer.','2 kor','OYULDU',True),
      ('2','Başlangıç havuzuna sabit','Ateş fısıltısı: havuzu sabitler; rün açılmaz.','4 kor','OYULDU',True),
      ('3','Kuralı değiştir','Sıradaki oyma 3: Uyandırır: Kül Yarasası.','7 kor','OY',False)]
y=84
for n,t,sub,cost,btn,sel in rows:
    panel(D,(x0+8,y,x1-8,y+27),7,SEL if sel else P2,BR if sel else INK,3,shadow=(2,2))
    D.ellipse((x0+12,y+3,x0+33,y+24),fill=GOLD if sel else P3,outline=ink,width=3); D.text((x0+22,y+4),n,font=font('bangers',17),fill=INK,anchor='ma')
    D.text((x0+40,y-2),t,font=font('bangers',17),fill=INKC,stroke_width=2,stroke_fill=ink)
    D.text((x0+40,y+13),sub,font=font('barlow',12),fill=MUT if not sel else (240,233,221,230))
    assert x0+40+D.textlength(sub,font=font('barlow',12))<x1-150,(t,'overflow')
    panel(D,(x1-146,y+4,x1-74,y+23),6,P,INK,2,shadow=None); D.text((x1-110,y+5),cost,font=font('barlow',14),fill=GOLD,anchor='ma')
    panel(D,(x1-68,y+4,x1-14,y+23),6,GOLD if sel else P3,INK,3,shadow=(2,2)); D.text((x1-41,y+4),btn,font=font('bangers',15),fill=INK if sel else MUT,anchor='ma')
    y+=28
# ---- section 2: ELDİVEN OCAĞI
section(174,250,'ELDİVEN OCAĞI','4 kalıcı oyma · toplam 28 kor','2/4 AÇIK')
cards=[('Aydınlat','6 kor','AÇIK',True),('Kökleri Taşıma','6 kor','AÇIK',True),('Öz Yükle','9 kor','OY',False),('Fısıltılar','12 kor','KİLİTLİ',False)]
cw=120
for i,(t,c,btn,act) in enumerate(cards):
    x=x0+10+i*(cw+5)
    panel(D,(x,206,x+cw,246),7,SEL if act else P2,BR if act else (79,72,92,255),3,shadow=(2,2))
    D.text((x+8,207),t,font=font('bangers',18),fill=INKC if act else MUT,stroke_width=2,stroke_fill=ink)
    D.text((x+8,229),c,font=font('barlow',15),fill=GOLD if act else MUT)
    panel(D,(x+cw-58,227,x+cw-6,245),5,GOLD if act else P3,INK,2,shadow=None); D.text((x+cw-32,228),btn,font=font('bangers',14),fill=INK if act else MUT,anchor='ma')
# ---- section 3: SİLAH RAFI
section(254,380,'SİLAH RAFI','satın alınca kuşanılır · bronz raf','2/7 AÇIK')
ws=[('Kör Pala','—',True),('Paslı Pala','5',False),('Kırık Mızrak','6',False),('Savaş Baltası','7',False),('Zincirli Topuz','8',False),('Kemik Orak','10',False),('Taş Çekiç','12',False)]
cw=66
for i,(t,c,own) in enumerate(ws):
    x=x0+10+i*(cw+3)
    panel(D,(x,290,x+cw,376),7,SEL if own else P2,GOLD if own else INK,4 if own else 3,shadow=(3,3))
    D.rounded_rectangle((x+cw//2-17,298,x+cw//2+17,330),radius=5,fill=P2,outline=BR,width=3)
    D.line([(x+cw//2-10,322),(x+cw//2+11,304)],fill=BR,width=4)  # sword glyph
    D.line([(x+cw//2-12,312),(x+cw//2-4,320)],fill=BR,width=4)
    D.text((x+cw//2,337),t,font=font('barlow',14),fill=GOLD if own else INKC,anchor='ma')
    if own: D.text((x+cw//2,357),'KUŞANILI',font=font('barlow',13),fill=GOLD,anchor='ma')
    else:
        dia(D,x+cw//2-12,361,6,GOLD,ink,1); D.text((x+cw//2-2,352),c,font=font('barlow',14),fill=MUT)
im.convert('RGB').save(OUT+'hub_new.png')
old=Image.open(SRC).convert('RGB')
sheet=Image.new('RGB',(W*2+24,H+70),(11,9,14)); sheet.paste(old,(0,70)); sheet.paste(im.convert('RGB'),(W+24,70)); sd=ImageDraw.Draw(sheet)
sd.text((24,14),'ESKİ · ÇEMBER (87)',font=font('barlow',34),fill=MUT); sd.text((W+48,14),'YENİ · ÇEMBER, çizgi roman arayüzü (mockup)',font=font('barlow',34),fill=GOLD)
sheet.save(OUT+'compare_hub.png'); print('ok')
