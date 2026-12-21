from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np,random,subprocess,wave
random.seed(17)
rng=np.random.default_rng(10)
def frame(t):
 import io
 return Image.open(io.BytesIO(subprocess.check_output(['ffmpeg','-loglevel','error','-ss',str(t),'-i','reference/realbun.mp4','-frames:v','1','-f','image2pipe','-vcodec','png','-'])))
a,b,c,d=map(frame,[.5,1.5,3.5,9])
sheet=Image.new('RGBA',(1536,960))
def put(i,im):
 sheet.paste(im,(i%16*96,i//16*96))
def crop(i,f,x,y,w,h,W=48,H=48):
 put(i,f.crop((x,y,x+w,y+h)).resize((W,H),Image.Resampling.LANCZOS))
for i,(x,y) in enumerate([(247,527),(295,527),(343,527),(295,575),(247,575),(295,479),(343,431),(390,383),(247,479),(535,623),(583,623),(871,430)]):crop(i,d,x,y,48,48)
crop(12,c,527,338,377,22,384,22)
crop(16,b,365,403,333,113,336,114)
crop(20,c,395,164,123,67,144,72)
crop(22,c,628,361,175,51,192,56)
crop(24,d,31,416,142,90,144,90)
crop(26,a,834,571,47,51,48,52)
crop(27,c,330,480,97,94,96,94)
def cut(i,f,box,limit):
 im=f.crop(box).convert('RGBA')
 mask=im.convert('L').point(lambda p:255 if p>limit else 0).filter(ImageFilter.MaxFilter(5))
 ImageDraw.floodfill(mask,(0,0),128)
 im.putalpha(mask.point(lambda p:0 if p==128 else 255).filter(ImageFilter.GaussianBlur(.65)))
 put(i,im)
cut(32,d,(610,218,695,300),100)
cut(33,b,(798,184,855,244),95)
cut(34,d,(181,21,243,82),130)
cut(35,a,(935,140,972,198),100)
# Recover the outline of the title and life counter from the brighter surrounds
for i,box in [(36,(480,16,747,87)),(39,(31,19,94,84)),(40,(756,28,883,82))]:
 im=cropim=a.crop(box).convert('RGBA')
 m=im.convert('L').point(lambda p:255 if p<24 else 0).filter(ImageFilter.MaxFilter(3))
 for x in range(m.width):
  for y in [0,m.height-1]:
   if m.getpixel((x,y))==0:ImageDraw.floodfill(m,(x,y),128)
 for y in range(m.height):
  for x in [0,m.width-1]:
   if m.getpixel((x,y))==0:ImageDraw.floodfill(m,(x,y),128)
 im.putalpha(m.point(lambda p:0 if p==128 else 255).filter(ImageFilter.GaussianBlur(.55)))
 put(i,im)
# Gradients used for light bloom and particles
y,x=np.mgrid[-48:48,-48:48]
glow=Image.new('RGBA',(96,96),'white')
glow.putalpha(Image.fromarray((255*np.maximum(0,1-np.hypot(x,y)/48)**2).astype('uint8')))
put(42,glow)
for i,ch in enumerate("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ!?+.-/"):
 im=Image.new('RGBA',(96,96)); g=ImageDraw.Draw(im)
 font=ImageFont.truetype('/usr/share/fonts/truetype/lilita-one/LilitaOne-Regular.ttf',66)
 g.text((48,45),ch,font=font,anchor='mm',fill='white',stroke_width=8,stroke_fill='#0e051c')
 put(i+48,im.resize((96,84),Image.Resampling.LANCZOS))
sheet.save('assets/sheet.png')
bg=Image.new('RGB',(1536,704),'#1b0431')
g=ImageDraw.Draw(bg,'RGBA')
for j in range(235):
 x=random.randrange(1536);y=random.randrange(704)
 col=random.choice([(147,8,121),(18,131,181),(91,36,164)])
 for k in range(random.randint(2,10)):
  w=random.randint(4,110);h=random.choice([2,4,6,9]);yy=y+random.randrange(-12,13)
  for z in [x,x-1536]:g.rectangle((z,yy,z+w,yy+h),col+(random.randrange(6,39),))
  x+=w+random.randrange(2,12)
for x in range(0,1536,512):
 for j in range(4):g.arc((x+24*j,-260,x+495,165+j*19),0,180,(40,110,174,42),4)
for y in range(0,704,4):g.line((0,y,1536,y),(4,1,34,32))
bg=bg.filter(ImageFilter.GaussianBlur(1.3))
bg.save('assets/grid.png')
# Short synthesized effects
for name,f0,f1,dur in [('jump',280,890,.17),('coin',1350,1820,.15),('hit',370,49,.38),('bounce',180,540,.12),('flag',560,1680,.44),('warn',520,420,.1)]:
 t=np.arange(int(44100*dur))/44100;u=t/dur
 freq=f0+(f1-f0)*(np.floor(u*3)/2 if name in ('flag','coin') else u)
 phase=np.cumsum(freq)*2*np.pi/44100
 s=(np.sin(phase)+.24*np.sin(2*phase)+.12*np.sin(3*phase))*np.minimum(t*300,1)*(1-u)**1.3
 with wave.open('assets/'+name+'.wav','wb') as w:
  w.setparams((1,2,44100,0,'NONE',''));w.writeframes((s*20000).astype('<i2').tobytes())
# Keep tall console artwork on its own rows, clear HUD backgrounds.
crop(96,b,365,403,333,113,336,114)
for i,im,ellipse in [(34,d.crop((181,21,243,82)),(4,4,57,56)),(39,a.crop((31,19,94,84)),(6,12,58,59))]:
 m=Image.new('L',im.size)
 g=ImageDraw.Draw(m);g.ellipse(ellipse,fill=255)
 if i==39:g.ellipse((11,6,28,22),fill=255)
 im.putalpha(m.filter(ImageFilter.GaussianBlur(.8)));put(i,im)
# Separate feet from the body to animate the stride.
body=sheet.crop((0,192,85,274))
mask=Image.new('L',body.size)
g=ImageDraw.Draw(mask);g.ellipse((7,17,76,78),fill=255);g.rectangle((5,0,70,44),fill=255)
body.putalpha(Image.fromarray(np.minimum(np.array(body.getchannel('A')),np.array(mask.filter(ImageFilter.GaussianBlur(.6))))))
put(100,body)
sheet.save('assets/sheet.png')
