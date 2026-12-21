from pathlib import Path
from PIL import Image
import io,random,math,cairosvg
base=Path(__file__).resolve().parent
s=(base.parent/'cover/Bun-Run.svg').read_text().splitlines()
bun=''.join(s[13:29]).replace('translate(306 283)','')+'</g>'
title=s[29][4:-6]
def group(x,y,z,content):
 return f'<g transform="translate({x} {y}) scale({z})">{content}</g>'
def use(id,x,y,z,r=0):
 return group(x,y,z,f'<use xlink:href="#{id}" transform="rotate({r})" fill="#ffeb93"/>')
def draw(name,w,h,scale):
 random.seed(13)
 page=name=='Background'
 a=[f'<svg xmlns:xlink="http://www.w3.org/1999/xlink" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}">',*s[1:10],f'<rect width="{w}" height="{h}" fill="url(#sky)"/>']
 if not page:
  for i in range(32):
   a.append(f'<path d="M0 0L-1150 -68L-1150 43Z" transform="translate({w/2} {h*.55}) rotate({11.25*i})" fill="#fff2ff" opacity=".045"/>')
 for _ in range(w*h//3400):
  x=random.randrange(w);y=random.randrange(h);l=random.randrange(14,135)
  a.append(f'<path d="M{x} {y}l{l} {-l*.14}" stroke="{random.choice(["#fd50ae","#9c67ff","#56dcff"])}" stroke-width="{random.choice([1,3,5])}" opacity=".18"/>')
 if page:
  a.append('<rect width="1920" height="1080" fill="#0c0525" opacity=".67"/>')
  for x in range(0,w,64):
   y=random.randint(730,988)
   a.append(f'<rect x="{x}" y="{y}" width="60" height="400" fill="#140d32"/>')
   for j in range(10):
    a.append(f'<path d="M{x+8} {y+12+j*19}h{random.randint(10,42)}" stroke="{random.choice(["#392666","#212452","#5f2063"])}" stroke-width="5"/>')
  a.append('<g opacity=".46">')
  for x,y,k in [(130,218,.95),(223,161,1.12),(328,133,1.2),(1570,531,1.2),(1670,576,1.1),(1760,650,.98)]:
   a.append(use('coin',x,y,k,13))
  for _ in range(61):
   a.append(use('star',random.randrange(w),random.randrange(h),random.uniform(.16,.68)))
  a.append('</g>')
 elif name=='Banner':
  a.append(group(200,94,.695,bun)+group(286,9,1.0,title))
  for x,y,k in [(892,45,.64),(53,99,.58),(267,28,.44),(660,161,.44),(103,150,.29),(424,175,.29)]:a.append(use('star',x,y,k))
  a.append(use('coin',913,103,1.04,18))
 else:
  a.append(group(370,22,.86,title))
  a.append(group(303,367,1.14,bun))
  for x,y,k in [(864,409,1.08),(960,339,1.21),(1070,290,1.42)]:a.append(use('coin',x,y,k,16))
  for x,y,k in [(92,175,.93),(290,208,.51),(1130,170,.71),(468,528,.73),(1045,246,.91),(892,234,.52),(772,525,.92),(655,620,.5),(104,481,.57)]:a.append(use('star',x,y,k))
  a.append('<path d="M0 629Q123 575 259 633T540 637T833 638T1130 630L1280 606V710H0Z" fill="url(#lava)" stroke="#ff4184" stroke-width="9"/>')
  for x,y in [(-44,534),(959,491)]:
   a.append(f'<g transform="translate({x} {y})"><rect width="369" height="220" fill="#1b123d"/><rect width="369" height="32" fill="#ff4d9c" stroke="#120a29" stroke-width="8"/><path d="M4 8H365" stroke="#ffc1e7" stroke-width="6"/>')
   for j in range(4):
    for i in range(6):
     a.append(group(i*61+2,37+j*50,1,'<rect width="57" height="46" fill="#463570"/><path d="M2 4h52" stroke="#7d6eae" stroke-width="4"/><path d="M7 19h25m-25 9h37" stroke="#251e49" stroke-width="6"/><rect x="38" y="13" width="13" height="5" fill="#ff5289"/>'))
   a.append('</g>')
 svg=''.join(a)+'</svg>'
 im=Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode(),output_width=w*2,output_height=h*2))).convert('RGB')
 im.resize((w*scale,h*scale),Image.Resampling.LANCZOS).save(base/(name+'.png'),optimize=True)
draw('Banner',960,192,2)
draw('Background',1920,1080,1)
draw('Embed-BG',1280,704,1)
