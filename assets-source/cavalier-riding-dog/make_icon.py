# Draws src/KingmakerMountedCombat/Assets/CavalierRidingDog.png (128 px) from this mod's own saddle master. Not part of any build. usage: make_icon.py [output]
from PIL import Image, ImageDraw, ImageFilter
import os,sys
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
A=os.path.join(ROOT,'src','KingmakerMountedCombat','Assets')+os.sep
base=Image.open(A+'MountSaddleIconMaster.png').convert('RGB').resize((512,512),Image.LANCZOS)
# the saddle a little smaller, up and to the right, over its own dark ground
bg=base.crop((0,0,60,60)).resize((512,512),Image.BICUBIC).filter(ImageFilter.GaussianBlur(30))
s=base.resize((400,400),Image.LANCZOS)
m=Image.new('L',(400,400),0); ImageDraw.Draw(m).rounded_rectangle((26,26,374,374),60,fill=255); m=m.filter(ImageFilter.GaussianBlur(18))
bg.paste(s,(124,-10),m)
def paw(cx,cy,r,ang,col):
    l=Image.new('RGBA',(int(r*4),)*2,(0,0,0,0)); d=ImageDraw.Draw(l); c=r*2
    d.ellipse((c-r*.62,c-r*.05,c+r*.62,c+r*.85),fill=col)
    d.ellipse((c-r*.80,c+r*.25,c-r*.05,c+r*.95),fill=col); d.ellipse((c+r*.05,c+r*.25,c+r*.80,c+r*.95),fill=col)
    for dx,dy,w,h in ((-.95,-.30,.24,.36),(-.38,-.75,.26,.40),(.38,-.75,.26,.40),(.95,-.30,.24,.36)): d.ellipse((c+dx*r-w*r,c+dy*r-h*r,c+dx*r+w*r,c+dy*r+h*r),fill=col)
    l=l.rotate(ang,resample=Image.BICUBIC); return l,(int(cx-c),int(cy-c))
for cx,cy,r,ang in ((120,385,92,18),(300,430,62,-14)):
    g,p=paw(cx,cy,r*1.10,ang,(20,12,6,235)); g=g.filter(ImageFilter.GaussianBlur(5)); bg.paste(g,p,g)
    g,p=paw(cx,cy,r,ang,(190,120,40,255)); bg.paste(g,p,g)
    # light from above, inside the same outline
    W=g.size[0]; shade=Image.linear_gradient('L').resize((W,W)).rotate(180); hi=Image.new('RGBA',g.size,(255,222,140,255)); hi.putalpha(Image.composite(shade.point(lambda v:int(v*.8)),Image.new('L',g.size,0),g.getchannel('A'))); bg.paste(hi,p,hi)
bg.resize((128,128),Image.LANCZOS).save(sys.argv[1] if len(sys.argv)>1 else A+'CavalierRidingDog.png',optimize=True)
