from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np, math
FD='/tmp/comicfonts/'
def font(name,size):
    m={'bangers':'bangers/Bangers-Regular.ttf','barlow':'barlowcondensed/BarlowCondensed-SemiBold.ttf','barlowm':'barlowcondensed/BarlowCondensed-Medium.ttf','anton':'anton/Anton-Regular.ttf','archivo':'archivonarrow/ArchivoNarrow[wght].ttf'}
    f=ImageFont.truetype(FD+m[name],size)
    return f
def hexrgb(h): h=h.lstrip('#'); return tuple(int(h[i:i+2],16) for i in (0,2,4))
INK=hexrgb('#0b090e')
def halftone_mask(size, poly_mask, period=5.0, angle=27, color=INK, strength=0.75, rmax=0.62, scale=1):
    """returns RGBA image with dots inside mask (L mode, 255=inside)."""
    w,h=size
    yy,xx=np.mgrid[0:h,0:w].astype(np.float32)
    a=np.deg2rad(angle); u=(xx*np.cos(a)+yy*np.sin(a)); v=(-xx*np.sin(a)+yy*np.cos(a))
    cu=((u%period)/period)-0.5; cv=((v%period)/period)-0.5
    d=np.sqrt(cu*cu+cv*cv)*2
    dots=np.clip((rmax-d)/0.10,0,1)
    m=np.asarray(poly_mask).astype(np.float32)/255.0
    al=dots*m*strength
    rgba=np.zeros((h,w,4),np.uint8); rgba[...,0]=color[0]; rgba[...,1]=color[1]; rgba[...,2]=color[2]; rgba[...,3]=(al*255).astype(np.uint8)
    return Image.fromarray(rgba,'RGBA')
def glow(layer_size, ellipses, blur=18):
    """ellipses: list of (cx,cy,rx,ry,color,alpha) additive-ish on RGBA layer"""
    lay=Image.new('RGBA',layer_size,(0,0,0,0)); d=ImageDraw.Draw(lay)
    for (cx,cy,rx,ry,col,al) in ellipses:
        d.ellipse((cx-rx,cy-ry,cx+rx,cy+ry),fill=(col[0],col[1],col[2],al))
    return lay.filter(ImageFilter.GaussianBlur(blur))
def stroke_text(d,xy,txt,fnt,fill,stroke_w=0,stroke_fill=INK,anchor='la',spacing=0):
    x,y=xy
    if stroke_w>0:
        d.text((x,y),txt,font=fnt,fill=fill,stroke_width=stroke_w,stroke_fill=stroke_fill,anchor=anchor)
    else:
        d.text((x,y),txt,font=fnt,fill=fill,anchor=anchor)
def panel(d,box,r,fill,outline=INK,ow=4,shadow=(5,5),shadow_col=INK,radius=None):
    x0,y0,x1,y1=box; rr=r if radius is None else radius
    if shadow:
        d.rounded_rectangle((x0+shadow[0],y0+shadow[1],x1+shadow[0],y1+shadow[1]),radius=rr,fill=shadow_col)
    d.rounded_rectangle(box,radius=rr,fill=fill,outline=outline,width=ow)

def dia(d,cx,cy,r,fill,outline=None,ow=0):
    pts=[(cx,cy-r),(cx+r*0.82,cy),(cx,cy+r),(cx-r*0.82,cy)]
    d.polygon(pts,fill=fill)
    if outline is not None: d.line(pts+[pts[0]],fill=outline,width=ow,joint='curve')
def skull(d,cx,cy,r,fill,outline=None,ow=0):
    d.ellipse((cx-r,cy-r,cx+r,cy+r*0.9),fill=fill,outline=outline,width=ow)
    d.rectangle((cx-r*0.55,cy+r*0.4,cx+r*0.55,cy+r*1.15),fill=fill,outline=outline,width=ow)
    d.ellipse((cx-r*0.55,cy-r*0.25,cx-r*0.15,cy+r*0.15),fill=(11,9,14))
    d.ellipse((cx+r*0.15,cy-r*0.25,cx+r*0.55,cy+r*0.15),fill=(11,9,14))
