"""Draws the four worlds, enemies, bosses, Bun's expressions, hats and interface as vector art.
Needs Google Chrome or Chromium, Pillow and NumPy. Fonts come from bun-trailer/media.
Writes assets/world.png, assets/bg/*.png and src/WorldAtlas.cs. Run from the repository root."""
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np,random,shutil,subprocess,tempfile,pathlib,sys,math
from concurrent.futures import ThreadPoolExecutor
CHROME=next(filter(None,map(shutil.which,['google-chrome','chromium','chromium-browser'])))
LILITA=pathlib.Path('bun-trailer/media/LilitaOne-Regular.ttf').resolve()
MONO=pathlib.Path('bun-trailer/media/DMMono-Medium.ttf').resolve()
S,PAD,SIZE=3,8,(4096,2048)
K='#0e051c'
CSS=f"<style>*{{margin:0}}svg{{display:block}}@font-face{{font-family:L;src:url('{LILITA.as_uri()}')}}@font-face{{font-family:M;src:url('{MONO.as_uri()}')}}</style>"
def render(svg,size,scale=1):
 with tempfile.TemporaryDirectory() as d:
  p=pathlib.Path(d);(p/'a.html').write_text('<!doctype html><meta charset=utf8>'+CSS+svg)
  subprocess.run([CHROME,'--headless=new','--disable-gpu','--hide-scrollbars','--allow-file-access-from-files','--force-device-scale-factor=1','--default-background-color=00000000',f'--user-data-dir={d}/p',f'--window-size={size[0]},{size[1]}',f'--screenshot={d}/o.png',(p/'a.html').as_uri()],check=True,capture_output=True)
  im=Image.open(p/'o.png').convert('RGBA');im.load()
 assert im.size==size,im.size
 return im
def r(x,y,w,h,f,rx=0,o=1,e=''):return f'<rect x="{x:.2f}" y="{y:.2f}" width="{w:.2f}" height="{h:.2f}" fill="{f}" rx="{rx}" opacity="{o}" {e}/>'
def p(d,f='none',e=''):return f'<path d="{d}" fill="{f}" {e}/>'
def c(x,y,q,f,o=1,e=''):return f'<circle cx="{x:.2f}" cy="{y:.2f}" r="{q:.2f}" fill="{f}" opacity="{o}" {e}/>'
def el(x,y,a,b,f,o=1,e=''):return f'<ellipse cx="{x:.2f}" cy="{y:.2f}" rx="{a:.2f}" ry="{b:.2f}" fill="{f}" opacity="{o}" {e}/>'
def t(x,y,s,size,f,font='M',a='middle',o=1,e=''):return f'<text x="{x:.2f}" y="{y:.2f}" font-family="{font}" font-size="{size}" fill="{f}" text-anchor="{a}" opacity="{o}" xml:space="preserve" {e}>{s}</text>'
def lg(i,*stops,x2=0,y2=1):return f'<linearGradient id="{i}" x2="{x2}" y2="{y2}">'+''.join(f'<stop offset="{o}" stop-color="{k}"'+(f' stop-opacity="{a[0]}"' if a else '')+'/>' for o,k,*a in stops)+'</linearGradient>'
def rg(i,*stops,cx=.5,cy=.5,q=.5):return f'<radialGradient id="{i}" cx="{cx}" cy="{cy}" r="{q}">'+''.join(f'<stop offset="{o}" stop-color="{k}"'+(f' stop-opacity="{a[0]}"' if a else '')+'/>' for o,k,*a in stops)+'</radialGradient>'
OUT=f'stroke="{K}" stroke-width="3" stroke-linejoin="round"'
defs='<defs>'+''.join([
 rg('dough',(0,'#fff'),(.62,'#fffdf8'),(1,'#f3d9c4'),cx=.42,cy=.34,q=.75),rg('gdough',(0,'#fffbd0'),(.5,'#ffd83a'),(1,'#f08a08'),cx=.4,cy=.32,q=.78),
 rg('bug',(0,'#ff9a6d'),(.45,'#f4502f'),(1,'#b81f2b'),cx=.38,cy=.25,q=.85),rg('spk',(0,'#d58bff'),(.5,'#8a35d8'),(1,'#4a1690'),cx=.38,cy=.25,q=.85),
 rg('orb',(0,'#fff'),(.35,'#9ff6ff'),(1,'#15a5e8'),cx=.4,cy=.35,q=.7),lg('steel',(0,'#fff'),(.3,'#cfcbdc'),(1,'#8982a0')),lg('dark',(0,'#4b4468'),(1,'#1f1934')),
 lg('ts',(0,'#6bb4ff'),(.18,'#3178c6'),(1,'#1d4f8c')),lg('box',(0,'#e0aa6c'),(1,'#a86d38')),lg('gold',(0,'#fff59a'),(.5,'#ffd52e'),(1,'#ffab12')),
 lg('silver',(0,'#fff'),(1,'#9aa4c8')),lg('bronze',(0,'#ffcf9a'),(1,'#b8612c')),lg('glass',(0,'#ffffff',.95),(1,'#bfe4ff',.75)),lg('hot',(0,'#fff3a0'),(.3,'#ffb02e'),(1,'#ff4a1c')),
 lg('machine',(0,'#7d86c4'),(.5,'#4a4f8c'),(1,'#262555')),lg('glitch',(0,'#ff4d7d'),(.5,'#b1105a'),(1,'#3d0638')),lg('gate',(0,'#7ff6ff'),(1,'#2f7bff')),
 lg('belly',(0,'#2c1f94'),(.55,'#1d1168'),(1,'#120742')),lg('wood',(0,'#7ee0a0'),(.25,'#3f9e78'),(1,'#1d5a55'))])+'</defs>'
art={};names={}
def add(name,w,h,svg,opaque=False):names[name]=len(art);art[name]=(w,h,svg,opaque)

# --- Masonry, six faces per world. World 1 keeps the original stones from tools/art.py. ---
def pack(i,label,tape):
 base,lit,dk=[('#b98350','#dcae78','#7d5230'),('#a97247','#cf9c69','#70462a'),('#c39061','#e6bd8a','#845b38')][i%3]
 s=r(-1,-1,50,50,'#3c2718')+r(0,0,47,46.5,base)+r(0,0,47,2.5,lit)+r(0,0,1.4,46,lit,0,.6)+r(45.4,2,1.6,44,dk)+r(0,43,47,3.6,dk,0,.7)
 s+=r(19,0,9,47,tape,0,.55)+r(19,0,9,47,'#fff',0,.08)
 s+=r(5,15,37,16,'#fff4dd',1.5,.94)+t(23.5,26.5,label,min(11,37/(len(label)*.62)),'#4a2d18')
 return s+p('M7 38l3-4 3 4M9 38v3h2v-3','none',f'stroke="{dk}" stroke-width="1.4"')
for i,(l,k) in enumerate([('lodash','#38b28f'),('left-pad','#2f9fa8'),('is-odd','#c65a7a'),('is-even','#38b28f'),('chalk','#d8a13a'),('leftpad2','#2f9fa8')]):add(f'W2_{i}',48,48,pack(i,l,k),True)
def cloud(i,label):
 a,b=[('#eef4ff','#c3d3f7'),('#e4ecff','#b6c6f2'),('#f6f1ff','#cdc5f4')][i%3]
 s=r(-1,-1,50,50,'#8e9fdc')+r(0,0,47,46.6,b)+r(1.6,1.6,43.8,42,a,5)+r(1.6,1.6,43.8,3,'#fff',2)
 s+=r(5,31,37,8,b,3)+c(10,35,2,'#5fe3b0')+c(16,35,2,'#ffb45e' if i%2 else '#5fe3b0')+r(22,33.6,16,2.6,'#8fa3dd',1)
 return s+t(23.5,21,label,min(12,38/(len(label)*.62)),'#6377bd')
for i,l in enumerate(['edge','cdn','cache','zone-a','lb','fn()']):add(f'W3_{i}',48,48,cloud(i,l),True)
def prod(i,label):
 s=r(-1,-1,50,50,'#0c0710')+r(0,0,47,46.6,['#3a2a3c','#332436','#412d3b'][i%3])+r(0,0,47,2.4,'#7a5566')+r(0,0,1.3,46,'#6a4a5b',0,.7)+r(45.4,2,1.6,44.6,'#150b18')+r(0,43,47,3.6,'#150b18',0,.7)
 for x,y in((4,5.5),(42,5.5),(4,39),(42,39)):s+=c(x,y,1.7,'#8a6474')
 if i==5:s+='<g>'+''.join(p(f'M{x} 34L{x+9} 34L{x-1} 14L{x-10} 14Z','#ffb02e') for x in(12,30,48))+'</g>'+r(45.4,2,1.6,44.6,'#150b18')
 else:s+=t(23.5,27,label,min(12,38/(len(label)*.62)),'#ff6a5e' if i%2 else '#c79aa8')+r(9,33,14,2.2,'#6d4b5a',1)+r(26,33,7,2.2,'#ff4d4d' if i%2 else '#6d4b5a',1)
 return s
for i,l in enumerate(['prod','panic','main','500','0xDEAD','!']):add(f'W4_{i}',48,48,prod(i,l),True)
# Bright caps laid over the top of exposed ground, tileable
def cap(w):
 if w==1:return r(0,0,48,9,'#3c3560')+r(0,0,48,5,'#8ff7ff')+r(0,0,48,1.7,'#fff')+''.join(r(x,6,7,2,'#5a5290') for x in(3,15,27,39))
 if w==2:
  s=r(0,0,48,7,'#3fa772')+r(0,0,48,2.4,'#a5f5b0')
  for x,h in((0,12),(7,9),(14,15),(21,10),(28,13),(35,8),(42,12)):s+=p(f'M{x} 5h6v{h-7}q-3 4 -6 0Z','#3fa772')
  return s
 if w==3:return ''.join(el(x,8,9,7,'#fff') for x in(0,12,24,36,48))+r(0,3,48,5,'#fff')+''.join(el(x,11,8,3,'#cfdcff',.8) for x in(6,18,30,42))+r(0,1,48,4,'#fff')
 return r(0,0,48,10,'#1b0f16')+''.join(p(f'M{x} 0h12l-8 10h-12Z','#ffb02e') for x in(0,24,48))+r(0,0,48,1.8,'#ffe08a')
for w in(1,2,3,4):add(f'Cap{w}',48,20,cap(w),True)

# --- One-way platforms: left, middle, right slices ---
def slab(w,part):
 a=8 if part==0 else 0;b=40 if part==2 else 48
 if w==1:
  s=p({0:'M20 20H48V58H34Q24 58 22 42Z',1:'M0 20H48V58H0Z',2:'M0 20H28L26 42Q24 58 14 58H0Z'}[part],'url(#belly)')
  q=random.Random(part)
  for j in range(3):
   for i in range(4):
    x=i*12+1.3
    if part==0 and x<24+j*4 or part==2 and x>14-j*3:continue
    s+=r(x,23+j*11.5,9.4,8.6,q.choice(['#2f7bff','#29a5ff','#5b5cf0','#8d45e0','#3a2ba6','#3a2ba6']),1.8,1-.2*j)+r(x+1,24+j*11.5,7.4,1.5,'#fff',.6,.35)
  s+=r(0,0,48,23,'#4c4563',0)+r(0,0,48,20,'url(#steel)')+r(0 if part else 4,6.5,48 if part==1 else 44,9.5,'#241b3a')
  for i in range(6):
   x=i*8+1
   if part==0 and i==0 or part==2 and i==5:continue
   s+=r(x,8,6,6.5,['#46deff','#7ee9ff','#a6a0ba'][(i+part)%3],.8)
  return s
 if w==2:
  s=r(0,4,48,18,'#7b5236')+r(0,18,48,5,'#513420')+''.join(r(x,8,14,2,'#93683f',1) for x in(4,26))+c(8,14,2,'#3a2415')+c(40,14,2,'#3a2415')
  s+=r(0,0,48,7,'#46b37a')+r(0,0,48,2.4,'#b2f7b8')
  for x,h in((2,10),(10,20),(19,9),(27,26),(36,12),(43,17)):s+=p(f'M{x} 5v{h}','none','stroke="#3a9a6c" stroke-width="3" stroke-linecap="round"')+c(x,5+h,2.4,'#7ee0a0')
  if part==0:s+=r(0,4,4,19,'#513420')
  if part==2:s+=r(44,4,4,19,'#513420')
  return s
 if w==3:
  s=''.join(el(x,24,12,10,'#dfe9ff') for x in((16,30,44) if part==0 else (4,18,32) if part==2 else (4,20,36,48)))
  s+=r(a/2 if part==0 else 0,0,48-a/2 if part==0 else (44 if part==2 else 48),20,'#8fb0ff',6 if part!=1 else 0)+(r(24,0,24,20,'#8fb0ff') if part==0 else r(0,0,24,20,'#8fb0ff') if part==2 else '')
  x0=4 if part==0 else 0;x1=44 if part==2 else 48
  s+=r(x0,0,x1-x0,16,'url(#glass)',5 if part!=1 else 0)+(r(24,0,24,16,'#eef7ff') if part==0 else r(0,0,24,16,'#eef7ff') if part==2 else '')
  return s+r(x0+2 if part==0 else x0,2,x1-x0-(2 if part else 2),3,'#fff')+''.join(c(x,10.5,1.8,'#7fa2ff') for x in(12,24,36))
 s=r(0,0,48,22,'#1b0f16')+''.join(p(f'M{x} 5h13l-10 14h-13Z','#ffb02e') for x in(0,26,52))+r(0,0,48,5,'#59404e')+r(0,0,48,1.8,'#ffb3a0')+r(0,19,48,4,'#59404e')
 s+=p('M0 23L24 44L48 23','none','stroke="#59404e" stroke-width="5"')+r(0,42,48,5,'#40303b')+c(24,43,4,'#ff4d4d')
 if part==0:s+=r(0,0,4,46,'#40303b')
 if part==2:s+=r(44,0,4,46,'#40303b')
 return s
for w in(1,2,3,4):
 for i in range(3):add(f'Slab{w}_{i}',48,60,slab(w,i))
def brittle(stage):
 s=p('M4 24H92L84 34L70 30L60 42L46 32L34 44L24 31L12 36Z','#5b3a34')+r(0,0,96,25,'#6d4a42',3)+r(0,0,96,21,'#d9a57f',3)+r(0,0,96,4,'#ffdcb8',2)+t(48,16,'deprecated',12,'#8a5a45')
 cr='stroke="#3a1c1c" stroke-width="2.4" stroke-linejoin="round" stroke-linecap="round"'
 if stage:s+=p('M20 0L26 9L18 14L25 25M70 0L64 8L73 15L66 25','none',cr)
 if stage>1:s+=p('M40 0L46 10L38 16L46 25M8 0L12 12L6 24M84 0L88 10L82 24M26 9L38 12M64 8L52 13','none',cr)+p('M20 0L26 9L18 14L25 25M70 0L64 8L73 15L66 25M40 0L46 10L38 16L46 25','none','stroke="#ff8a3c" stroke-width="1.2"')
 return s
for i in range(3):add(f'Brittle{i}',96,46,brittle(i))
s=p('M10 22H134L122 44Q118 50 108 50H36Q26 50 22 44Z','#2a2350',OUT)+r(1.5,1.5,141,22,'url(#steel)',9,1,OUT)+r(9,8,126,8,'#2a2350',4)
s+=''.join(p(f'M{x} 9.500l6 2.500-6 2.500Z','#8ff7ff') for x in range(16,128,13))+el(40,50,13,5,'#8ff7ff')+el(104,50,13,5,'#8ff7ff')+el(40,50,7,3,'#fff')+el(104,50,7,3,'#fff')
add('Mover',144,58,s)

# --- Props ---
def crate(label,tint):
 s=r(1,1,46,46,'url(#box)',3,1,OUT)+r(4,4,40,40,'none',2,.35,'stroke="#fff2d8" stroke-width="2"')+p('M4 4L44 44M44 4L4 44','none','stroke="#7d4c26" stroke-width="5" opacity=".45"')
 return s+r(6,16,36,16,tint,2,1,f'stroke="{K}" stroke-width="1.6"')+t(24,27.5,label,min(11.5,34/(len(label)*.62)),'#fff')
for i,(l,k) in enumerate([('npm i','#c8375f'),('v0.0.1','#2f7fa8'),('6.2 GB','#7a4fc0'),('eslint','#4a55c8')]):add(f'Crate{i}',48,48,crate(l,k))
add('Spring',52,48,r(2,30,48,16,'#173a66',4,1,OUT)+p('M10 32L42 27M10 27L42 22','none','stroke="#cfe6ff" stroke-width="3.6" stroke-linecap="round"')+r(2,2,48,24,'url(#ts)',5,1,OUT)+r(6,4.500,40,3,'#bfe0ff',1.5)+t(34,22.500,'TS',17,'#fff','L'))
add('Spike',48,32,''.join(p(f'M{x} 31L{x+8} 3L{x+16} 31Z','url(#silver)',f'stroke="{K}" stroke-width="2.200" stroke-linejoin="round"')+p(f'M{x+8} 6L{x+4.500} 28','none','stroke="#fff" stroke-width="1.800" opacity=".8"') for x in(0,16,32))+r(0,28,48,4,'#3a2f55'))
add('Fan',96,26,r(3,8,90,17,'url(#dark)',6,1,OUT)+el(48,9,38,6,'#0e1130',1,'stroke="#8ff7ff" stroke-width="2.500"')+p('M14 9L82 9M26 5.500L70 12.500M26 12.500L70 5.500','none','stroke="#bff8ff" stroke-width="2.500" stroke-linecap="round"'))
add('Emitter',48,26,p('M8 1H40L45 13L34 24H14L3 13Z','url(#dark)',OUT)+el(24,19,9,4.500,'#ff3b5c')+el(24,19,4.500,2.200,'#fff')+r(12,5,24,3,'#8a80b0',1.500))
add('Belt',48,20,r(0,0,48,20,'#17112a')+r(0,0,48,12,'#4b4368')+r(0,0,48,2,'#b7afd8')+r(0,10,48,2,'#2a2342')+''.join(c(x,15.500,3.200,'#6e6594') for x in(8,24,40)),True)
add('Chevron',20,12,p('M2 1H8L15 6L8 11H2L9 6Z','#ffd84a'))
add('Orb',52,52,c(26,26,23,'#0e3a66',.45)+c(26,26,18,'url(#orb)',1,OUT)+p('M20 17L30 26L20 35','none','stroke="#fff" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"')+p('M20 17L30 26L20 35','none','stroke="#1273c4" stroke-width="2.400" stroke-linecap="round" stroke-linejoin="round"'))
body='M42 16C62 16 77.500 28 77.500 48C77.500 67 62 78.500 42.500 78.500S7.500 67 7.500 48C7.500 28 22 16 42 16Z'
knot='M35 21C31 21 30 27 23 27C14 27 9 20 11 12C13 4 23 1 30 5C36 9 35 14 42 17Z'
bk=f'stroke="{K}" stroke-width="2.600" stroke-linejoin="round"'
def bun(f,sh):return p(knot,f,bk)+p(body,f,bk)+p('M12 58C20 75 60 79 73 57C68 72 57 77 42.500 77S17 71 12 58',sh,'opacity=".55"')+p('M15 9Q19 5 25 6.500','none','stroke="#fff" stroke-width="3" stroke-linecap="round"')
add('Golden',85,82,bun('url(#gdough)','#d06a00')+p('M22 36Q28 25 41 23','none','stroke="#fff" stroke-width="4.500" stroke-linecap="round" opacity=".9"')+el(38,46,4,5,'#7a3c00')+el(61,44.500,4,5,'#7a3c00')+p('M44 53Q51 60 57 52','none','stroke="#7a3c00" stroke-width="2.800" stroke-linecap="round"'))
add('GoldenEmpty',85,82,p(knot,'#1d1236','stroke="#8d7cc0" stroke-width="3" stroke-dasharray="6 5"')+p(body,'#1d1236','stroke="#8d7cc0" stroke-width="3" stroke-dasharray="6 5"'))
s=r(6,40,26,216,'#1c2260',8,1,OUT)+r(168,40,26,216,'#1c2260',8,1,OUT)+p('M4 62Q4 6 100 6T196 62V84H4Z','url(#gate)',OUT)+p('M14 58Q18 16 100 15','none','stroke="#fff" stroke-width="4" opacity=".8" stroke-linecap="round"')
s+=t(100,62,'SHIP IT',38,'#fff','L',e=f'stroke="{K}" stroke-width="8" paint-order="stroke" stroke-linejoin="round"')
for y in range(96,250,22):s+=r(12,y,14,10,'#8ff7ff',3)+r(174,y,14,10,'#8ff7ff',3)
add('Gate',200,258,s)
add('Post',14,120,r(3,4,8,116,'url(#steel)',3,1,OUT)+c(7,7,5.500,'url(#gold)',1,f'stroke="{K}" stroke-width="2"'))

# --- Enemies ---
def eyes(x1,x2,y,angry=True,q=6):
 s=''
 for x,m in((x1,1),(x2,-1)):s+=c(x,y,q,'#fff',1,f'stroke="{K}" stroke-width="1.600"')+c(x-1.600,y+1,q*.45,K)+(p(f'M{x-q-1} {y-q-(1 if m>0 else -3.500)}L{x+q+1} {y-q+(3.500 if m>0 else -1)}','none',f'stroke="{K}" stroke-width="3.400" stroke-linecap="round"') if angry else '')
 return s
for fr in range(2):
 k=[-3,3][fr]
 legs=''.join(p(f'M{x} 38L{x+(k if i%2 else -k)} 50','none',f'stroke="{K}" stroke-width="5.500" stroke-linecap="round"') for i,x in enumerate((16,28,40,52)))
 s=legs+p('M20 14Q14 3 6 5M34 12Q34 2 26 0','none',f'stroke="{K}" stroke-width="3.200" stroke-linecap="round"')+c(6,5,3.400,'#ffd84a')+c(26,2.500,2.500,'#ffd84a')
 s+=p('M6 40Q6 12 34 11T62 40Q62 44 56 44H12Q6 44 6 40Z','url(#bug)',OUT)+p('M38 12Q42 28 40 43','none',f'stroke="{K}" stroke-width="2.200" opacity=".6"')+c(50,25,4.500,'#7e1420')+c(52,36,3.200,'#7e1420')+p('M14 24Q19 17 28 15.500','none','stroke="#ffd9c4" stroke-width="3" stroke-linecap="round"')
 add(f'Bug{fr}',68,54,s+eyes(17,31,29))
 s=legs+''.join(p(f'M{x-6} {y+8}L{x+dx} {y-9}L{x+7} {y+7}Z','url(#silver)',f'stroke="{K}" stroke-width="2.200" stroke-linejoin="round"') for x,y,dx in((14,22,-6),(26,14,-2),(40,14,3),(54,22,8)))
 s+=p('M6 42Q6 18 34 17T62 42Q62 46 56 46H12Q6 46 6 42Z','url(#spk)',OUT)+p('M14 29Q19 23 28 21.500','none','stroke="#f0d2ff" stroke-width="3" stroke-linecap="round"')+t(49,39,'!',15,'#f6e2ff','L')
 add(f'Spiker{fr}',68,54,s+eyes(17,31,33))
s=p('M6 31Q6 5 32 5T58 31Q58 42 47 42H17Q6 42 6 31Z','url(#bug)',OUT)+p('M12 20Q17 11 27 9','none','stroke="#ffd9c4" stroke-width="3.200" stroke-linecap="round"')+p('M20 42L23 52M32 43V55M44 42L41 52','none',f'stroke="{K}" stroke-width="4" stroke-linecap="round"')+t(32,14.5,'BUG',8.500,'#ffe9d8','L')
add('Drone',64,58,s+eyes(22,38,28,q=6.500))
add('Wing',44,20,el(22,10,20,8,'#dff6ff',.75,'stroke="#8fd3ff" stroke-width="1.600"')+p('M5 10H37M14 5L18 10L12 15','none','stroke="#8fd3ff" stroke-width="1.400" opacity=".8"'))
s=r(12,34,48,22,'url(#dark)',6,1,OUT)+c(38,28,21,'url(#machine)',1,OUT)+r(1.500,19,24,19,'url(#dark)',4,1,OUT)+r(1.500,17,7,23,'#6e6594',3,1,OUT)+c(42,25,8,'#ff4d6a',1,OUT)+c(40,23,2.600,'#fff')+p('M26 14Q34 8 44 10','none','stroke="#c9d0ff" stroke-width="3" stroke-linecap="round"')
add('Cannon',64,58,s)
add('Null',58,34,p('M8 17Q8 4 24 4H44Q55 4 55 17T44 30H24Q8 30 8 17Z','#ff3b5c',OUT)+p('M14 11Q18 7.500 26 7.500H40','none','stroke="#ffc0c8" stroke-width="2.600" stroke-linecap="round"')+t(32,22,'null',14,'#fff')+p('M7 12L1 9M6 18H0M7 24L1 27','none','stroke="#ff9aa8" stroke-width="2.600" stroke-linecap="round"'))
s=p('M2 50Q8 26 20 34Q22 6 32 22Q40 2 44 26Q54 24 50 50Z','url(#hot)',OUT)+p('M14 48Q18 36 25 40Q28 24 33 34Q39 26 40 48Z','#fff6c0')
add('Wave',52,52,s)

# --- Bosses ---
def bundler(mood):
 s=''.join(r(x,146,30,20,'url(#dark)',5,1,OUT) for x in(20,86,150))
 s+=r(6,34,188,118,'url(#machine)',16,1,f'stroke="{K}" stroke-width="5"')+r(16,41,168,6,'#c9d0ff',3,.7)
 for x in(22,56,112,146):s+=r(x,8,30,30,'url(#box)',3,1,OUT)+r(x+11,8,8,30,'#38b28f',0,.7)
 s+=r(84,0,32,38,'url(#dark)',4,1,OUT)+''.join(r(89,y,22,4,'#ff5a4a' if mood else '#ffb02e',2) for y in(7,15,23))
 s+=r(24,56,152,54,'#0c0a24',10,1,OUT)
 col={0:'#ffb02e',1:'#ff3b4a',2:'#8ff7ff'}[mood]
 if mood==2:s+=''.join(p(f'M{x-12} 71L{x+12} 95M{x+12} 71L{x-12} 95','none',f'stroke="{col}" stroke-width="7" stroke-linecap="round"') for x in(64,136))+p('M90 100Q100 90 110 100','none',f'stroke="{col}" stroke-width="5" stroke-linecap="round"')
 else:
  s+=p('M44 68L84 78V94H50Z',col)+p('M156 68L116 78V94H150Z',col)+c(68,86,5,'#0c0a24')+c(132,86,5,'#0c0a24')
  s+=p('M88 101L94 96L100 101L106 96L112 101','none',f'stroke="{col}" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"')
 s+=r(24,118,152,24,'#20204a',5,1,OUT)+''.join(p(f'M{x} 119h14l-12 22h-14Z','#ffb02e') for x in range(44,176,32))
 s+=t(100,136,'BUNDLER',17,'#fff','L',e=f'stroke="{K}" stroke-width="6" paint-order="stroke"')
 return s+''.join(c(x,y,3.500,'#c9d0ff') for x,y in((14,44),(186,44),(14,142),(186,142)))
for i in range(3):add(f'Bundler{i}',200,168,bundler(i))
def seg(mood):
 q=random.Random(4);s=''
 for i in range(16):
  x,y=q.randrange(0,176),q.randrange(4,140);s+=r(x,y,q.choice([14,22,30]),q.choice([5,8,11]),q.choice(['#ff4d7d','#46deff','#ffd84a','#b1105a']),0,.85)
 s+=p('M22 146V42L36 26L48 38L62 8L80 30L98 4L112 32L132 12L140 38L156 30L164 46V146L150 132L136 150L120 134L104 152L90 134L74 152L58 134L42 150Z','url(#glitch)',f'stroke="{K}" stroke-width="5" stroke-linejoin="round"')
 s+=p('M34 44L38 38L50 48L64 20','none','stroke="#ffc0d6" stroke-width="4" stroke-linecap="round" stroke-linejoin="round" opacity=".8"')
 if mood==2:s+=''.join(p(f'M{x-11} 58L{x+11} 80M{x+11} 58L{x-11} 80','none','stroke="#fff" stroke-width="7" stroke-linecap="round"') for x in(66,120))+el(93,104,13,10,'#1a0418',1,OUT)
 else:
  s+=p('M44 52L86 66L80 84L52 82Z','#fff',OUT)+p('M142 52L100 66L106 84L134 82Z','#fff',OUT)+r(64,68,11,11,'#ff1f4a' if mood else K)+r(110,68,11,11,'#ff1f4a' if mood else K)
  s+=p('M50 100L62 94L74 104L86 94L98 104L110 94L122 104L136 96L130 120L118 112L106 122L94 112L80 122L68 112L56 120Z','#1a0418',OUT)
 return s+t(93,131,'0x0000',13,'#ffc0d6')
for i in range(3):add(f'Seg{i}',186,156,seg(i))

# --- Bun: body, tintable headband and faces are separate layers ---
add('Body',85,82,bun('url(#dough)','#efcfb8'))
add('Band',85,82,p('M9.500 36.500Q35 32 66 13L71.500 21.500Q40 41 8.200 47Q7.600 41 9.500 36.500Z','#fff',f'stroke="{K}" stroke-width="1.500" stroke-linejoin="round"')+p('M9 45Q40 39 70 20L71.500 21.500Q40 41 8.200 47Z','#000','opacity=".18"'))
I='#170b22'
def cheeks():return el(28.5,53.5,5.4,3.2,'#ff9db4')+el(69,51.5,4.8,3.2,'#ff9db4')
def eye(x,y,a=4,b=5.2):return el(x,y,a,b,I)+c(x-1.3,y-2,1.5,'#fff')
smile=p('M44.500 52.500Q51 59.500 57 51.500','none',f'stroke="{I}" stroke-width="2.500" stroke-linecap="round"')
line=lambda d,w=2.8:p(d,'none',f'stroke="{I}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"')
faces=dict(Idle=eye(38,44)+eye(61,42.5)+smile,Blink=line('M33 45Q38 48 43 44.500')+line('M56 43.500Q61 46 66 42.500')+smile,
 Up=eye(39,41,4.4,6)+eye(62,39.500,4.4,6)+el(51.500,54,5,5.500,'#a3243f',1,f'stroke="{I}" stroke-width="2"')+el(51.500,57,3,2,'#ff8aa0'),
 Down=eye(38,46,4.600,6)+eye(61,44.500,4.600,6)+line('M46 57Q51.500 52 57 56'),
 Dash=line('M32 38L43 42')+line('M67 36L57 41')+eye(39,46,3.800,4)+eye(61,44.500,3.800,4)+p('M44 53L58 51Q56 60 50 59.500T44 53Z','#fff',f'stroke="{I}" stroke-width="2"'),
 Hurt=line('M33 40L43 49M43 40L33 49',3.2)+line('M56 38.500L66 47.500M66 38.500L56 47.500',3.2)+el(51,57,4.500,5,I),
 Happy=line('M32 46Q38 37 43.500 45',3)+line('M55.500 44Q61 35.500 67 43',3)+p('M43 51Q51 53 59 50Q58 62 51 62T43 51Z','#a3243f',f'stroke="{I}" stroke-width="2"')+el(51,58.500,4,2.500,'#ff8aa0'),
 Star=''.join(p(f'M{x} {y-9}L{x+2.600} {y-2.800}L{x+9} {y-2.500}L{x+4} {y+1.800}L{x+5.800} {y+8.500}L{x} {y+4.800}L{x-5.800} {y+8.500}L{x-4} {y+1.800}L{x-9} {y-2.500}L{x-2.600} {y-2.800}Z','#ffd52e',f'stroke="{I}" stroke-width="1.800" stroke-linejoin="round"') for x,y in((38,43),(62,41.500)))+p('M43 53Q51 55 59 52Q58 63 51 63T43 53Z','#a3243f',f'stroke="{I}" stroke-width="2"'))
for n,s in faces.items():add('Face'+n,85,82,s+cheeks())
hats=dict(
 Party=p('M20 46L40 4L58 40Q40 52 20 46Z','#ff5ca8',OUT)+p('M27 32L50 24M33 18L45 14','none','stroke="#ffe066" stroke-width="5"')+c(40,5,5.500,'#ffe066',1,OUT),
 Crown=p('M12 44L8 14L24 27L38 6L52 27L68 14L64 44Q38 52 12 44Z','url(#gold)',OUT)+c(24,38,3.500,'#ff3b5c')+c(38,39,4,'#46deff')+c(52,38,3.500,'#ff3b5c'),
 Wizard=p('M16 44Q34 8 62 2Q52 12 58 40Z','#5b3fd0',OUT)+el(38,44,32,7,'#4730ae',1,OUT)+p('M38 18l2 5 5 .5-4 3.500 1 5-4-3-4 3 1-5-4-3.500 5-.5Z','#ffe066'),
 Prop=p('M14 44Q14 18 38 18T62 44Q38 50 14 44Z','#ff5a4a',OUT)+p('M38 18Q28 28 28 47M38 18Q48 28 48 47','none','stroke="#ffe066" stroke-width="6"')+r(36,8,4,11,K)+el(24,8,14,4.500,'#46deff',1,OUT)+el(52,8,14,4.500,'#46deff',1,OUT),
 Santa=p('M14 42Q18 10 46 8Q66 10 68 30Q54 22 58 42Z','#e8283c',OUT)+r(8,37,56,13,'#fff',6.500,1,OUT)+c(68,33,7,'#fff',1,OUT),
 Phones=p('M8 46Q6 8 38 8T68 46','none',f'stroke="{K}" stroke-width="10"')+p('M8 46Q6 8 38 8T68 46','none','stroke="#46deff" stroke-width="5"')+r(1.500,34,15,20,'#ff5ca8',6,1,OUT)+r(60,34,15,20,'#ff5ca8',6,1,OUT),
 Viking=p('M14 42Q14 14 38 14T62 42Q38 50 14 42Z','url(#silver)',OUT)+p('M15 32Q2 28 4 6Q10 20 20 22ZM61 32Q74 28 72 6Q66 20 56 22Z','#fff1d0',OUT)+r(12,36,52,9,'#b8862c',3,1,OUT),
 Halo=el(38,18,26,9,'none',1,f'stroke="{K}" stroke-width="10"')+el(38,18,26,9,'none',1,'stroke="#ffe066" stroke-width="5.500"'))
for n,s in hats.items():add('Hat'+n,76,56,s)

# --- Interface ---
add('Panel',72,72,r(2,2,68,68,'#fff',18))
add('Ring',96,96,c(48,48,42,'none',1,'stroke="#fff" stroke-width="7"'))
add('Lock',52,60,p('M14 28V19Q14 5 26 5T38 19V28','none',f'stroke="{K}" stroke-width="12"')+p('M14 28V19Q14 5 26 5T38 19V28','none','stroke="#cfcbdc" stroke-width="6"')+r(5,26,42,31,'url(#gold)',7,1,OUT)+c(26,39,5,K)+r(24,40,4,10,K,2))
def medal(f,e=''):return p('M16 2L27 22L38 2H50L36 30H18L4 2Z','#ff4d6a',OUT)+c(27,40,18,f,1,OUT)+p('M27 29l3.300 7 7.700.8-5.800 5 1.700 7.600-6.900-4-6.900 4 1.700-7.600-5.800-5 7.700-.8Z','#fff',f'opacity=".85" {e}')
for n,f in(('Gold','url(#gold)'),('Silver','url(#silver)'),('Bronze','url(#bronze)')):add('Medal'+n,54,62,medal(f))
add('Mic',52,60,p('M9 28Q9 46 26 46T43 28M26 46V56M15 56H37','none',f'stroke="{K}" stroke-width="10" stroke-linecap="round"')+p('M9 28Q9 46 26 46T43 28M26 46V56M15 56H37','none','stroke="#cfcbdc" stroke-width="5" stroke-linecap="round"')+r(15,3,22,36,'#ff5ca8',11,1,OUT)+p('M20 14H32M20 21H32M20 28H32','none','stroke="#fff" stroke-width="2.600" opacity=".8"'))
add('Arrow',48,48,p('M14 6L36 24L14 42Z','#fff',f'stroke="#fff" stroke-width="7" stroke-linejoin="round"'))
add('Clock',48,48,c(24,26,18,'#fff',1,OUT)+p('M24 15V26L32 31','none',f'stroke="{K}" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"')+r(20,1,8,7,'#ff5ca8',2,1,OUT))
add('Bolt',40,56,p('M24 2L4 32H18L14 54L37 22H22Z','url(#gold)',OUT))
add('Skull',48,48,p('M6 22Q6 4 24 4T42 22Q42 31 35 33V42H13V33Q6 31 6 22Z','#fff',OUT)+c(17,22,5,K)+c(31,22,5,K)+p('M20 42V36M28 42V36','none',f'stroke="{K}" stroke-width="2.600"'))

bitmaps={};glyphs="',:()%&#@=<>_*\"$[]"
for i,ch in enumerate(glyphs):
 k=8;im=Image.new('RGBA',(96*k,96*k),(14,5,28,0));g=ImageDraw.Draw(im)
 g.text((48*k,69*k),ch,font=ImageFont.truetype(str(LILITA),66*k),anchor='ms',fill='white',stroke_width=8*k,stroke_fill=K)
 bitmaps[f'Glyph{i}']=im.resize((96*S,96*S),Image.Resampling.LANCZOS).crop((8*S,9*S,88*S,81*S))
widths=[round(ImageFont.truetype(str(LILITA),66).getlength(ch)) for ch in glyphs]
def sheet():
 sizes={i:(w*S,h*S) for i,(w,h,_,_) in art.items()}|{i:b.size for i,b in bitmaps.items()}
 # Skyline packing on an 8px grid
 at={};sky=[0]*(SIZE[0]//8)
 for i in sorted(sizes,key=lambda i:(-sizes[i][1],-sizes[i][0])):
  w,h=[-(-(v+PAD*2)//8) for v in sizes[i]]
  y,x=min((max(sky[x:x+w]),x) for x in range(len(sky)-w+1))
  sky[x:x+w]=[y+h]*w;at[i]=(x*8+PAD,y*8+PAD)
 assert max(sky)*8<=SIZE[1],max(sky)*8
 svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE[0]}" height="{SIZE[1]}">{defs}'
 for i,(w,h,b,_) in art.items():x,y=at[i];svg+=f'<svg x="{x}" y="{y}" width="{w*S}" height="{h*S}" viewBox="0 0 {w} {h}">{b}</svg>'
 im=render(svg+'</svg>',SIZE)
 for i,b in bitmaps.items():im.paste(b,at[i])
 for i,(w,h,_,op) in art.items():
  if op:
   x,y=at[i];w*=S;h*=S;a=np.array(im.crop((x,y,x+w,y+h)));im.paste(Image.fromarray(np.pad(a,((0,0),(PAD,PAD),(0,0)),'edge')),(x-PAD,y))
   if w==h:a=np.array(im.crop((x-PAD,y,x+w+PAD,y+h)));im.paste(Image.fromarray(np.pad(a,((PAD,PAD),(0,0),(0,0)),'edge')),(x-PAD,y-PAD))
 im.save('assets/world.png',optimize=True)
 ids=list(art)+list(bitmaps)
 out='// Generated by tools/world.py: names and rectangles of the sprites in assets/world.png.\nstatic class Art\n{\n'
 out+='    public const int '+', '.join(f'{n} = {200+i}' for i,n in enumerate(ids) if not n.startswith('Glyph') or n=='Glyph0')+';\n'
 out+='    public const string Glyphs = "'+glyphs.replace('"','\\"')+'";\n'
 out+='    public static ReadOnlySpan<byte> GlyphWidths => ['+', '.join(map(str,widths))+'];\n    public static readonly short[] Rects = [\n'
 out+=''.join('        '+', '.join(map(str,at[n]+sizes[n]))+f', // {n}\n' for n in ids)+'    ];\n}\n'
 pathlib.Path('src/WorldAtlas.cs').write_text(out)

# --- Backdrops: three layers per world, 1408 x 704 units, repeating horizontally ---
W,H=1408,704
def wrap(x,w,f):return f(x)+(f(x-W) if x+w>W else '')
def soft(n):return f'<filter id="b{n}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="{n}"/></filter>'
bd='<defs>'+''.join(map(soft,(1,3,8,18,40)))+''.join([
 lg('s1',(0,'#12032e'),(.55,'#2a0b57'),(1,'#5a1266')),lg('s2',(0,'#03141c'),(.5,'#0a3340'),(1,'#16605a')),
 lg('s3',(0,'#4a55c8'),(.38,'#a07ae0'),(.66,'#ff9dbd'),(1,'#ffd9a8')),lg('s4',(0,'#12040e'),(.5,'#4a0d1c'),(1,'#c2371c'))])+'</defs>'
def far(w):
 q=random.Random(w);s=r(0,0,W,H,f'url(#s{w})')
 if w==1:
  s+=c(980,250,250,'#7a2bd0',.35,'filter="url(#b40)"')+c(980,250,150,'#ff5fb0',.55,'filter="url(#b18)"')+c(980,250,132,'#ffc2dd',.9)
  s+=c(934,212,26,'#ffa8cf',.6)+c(1030,300,18,'#ffa8cf',.5)+c(1010,196,12,'#ffa8cf',.5)
  for i in range(9):s+=r(840,258+i*13,290,2+i*1.100,'#2a0b57',0,.85)
  for i in range(90):x=q.randrange(W);s+=c(x,q.randrange(400),q.choice([.8,1.2,1.8]),'#dcd0ff',q.uniform(.2,.8))
  for i in range(26):
   x,y,w0=q.randrange(W),q.randrange(60,640),q.randrange(60,240);k=q.choice(['#a02bb8','#2b6fd0','#5b2bc0']);s+=wrap(x,w0,lambda v:r(v,y,w0,q.choice([2,3]),k,1,.28))
 if w==2:
  s+=el(520,330,420,230,'#1f8a78',.5,'filter="url(#b40)"')+el(520,350,190,120,'#8af0c0',.35,'filter="url(#b40)"')
  for lay,(k,o) in enumerate((('#0f4a50',.9),('#0b3a42',1))):
   x=0
   while x<W:
    n,z=q.randrange(2,6+lay),q.randrange(46,90)
    for j in range(n):
     xx,yy=x+q.randrange(-9,9),H-90-lay*-40-j*z;s+=wrap(xx,z,lambda v:r(v,yy,z-4,z-4,k,3,o)+r(v+z*.4,yy,z*.14,z-4,'#1a6a66',0,.5))
    x+=z+q.randrange(-6,30)
  for i in range(60):s+=c(q.randrange(W),q.randrange(H),q.uniform(1,3),'#b8ffd8',q.uniform(.1,.5))
 if w==3:
  s+=c(420,430,260,'#fff0c0',.6,'filter="url(#b40)"')+c(420,430,92,'#fff8e0',.95)
  for i in range(7):
   x,y=q.randrange(W),q.randrange(90,420);s+=wrap(x,500,lambda v:''.join(el(v+j*58,y+q.randrange(-4,5),76,9+j%3*4,'#fff',.22,'filter="url(#b8)"') for j in range(5)))
  for i in range(16):x=i*100;s+=''.join(wrap(x+k*46,140,lambda v:el(v,H-20-q.randrange(0,60),74,54,'#ffe9e4',.55,'filter="url(#b8)"')) for k in range(2))
 if w==4:
  s+=el(700,660,900,190,'#ff6a1c',.5,'filter="url(#b40)"')+c(1050,220,170,'#ff3a1c',.35,'filter="url(#b40)"')
  x=0
  while x<W:
   w0,h=q.randrange(40,96),q.randrange(130,360);s+=wrap(x,w0,lambda v:r(v,H-h,w0,h,'#2a0a16',0,.95));
   for a in range(6,w0-10,11):
    for b in range(10,h-60,17):
     if q.random()<.32:s+=r(x+a,H-h+b,5,8,q.choice(['#ff7a3c','#ffb35c','#ff3a4a']),0,q.uniform(.35,.95)) if x+a<W else ''
   x+=w0+q.randrange(0,14)
  for i in range(8):x=q.randrange(W);s+=''.join(wrap(x+j*14,200,lambda v:c(v,330-j*46,34+j*11,'#1a0710',.35,'filter="url(#b18)"')) for j in range(6))
 return s
def mid(w):
 q=random.Random(w+20);s=''
 if w==1:
  x=0
  while x<W:
   w0,h=q.choice([92,116,140]),q.randrange(230,470);y=H-h
   def tower(v):
    s=r(v,y,w0,h,'#1a0a3c')+r(v,y,w0,5,'#5b36b0')+r(v,y,3,h,'#3a2080')
    g=random.Random(int(x))
    for j in range(int(h//26)):
     s+=r(v+9,y+14+j*26,w0-18,18,'#26104f',2)
     for i in range(int((w0-34)//11)):s+=r(v+15+i*11,y+19+j*26,6,3,g.choice(['#46deff','#ff5ca8','#7cf5a0','#39206f','#39206f','#39206f']),1,.9)
     s+=c(v+w0-16,y+23+j*26,2.200,g.choice(['#7cf5a0','#ff5a4a']))
    return s
   s+=wrap(x,w0,tower);x+=w0+q.randrange(16,90)
 if w==2:
  for i in range(17):
   x,l=i*83+q.randrange(40),q.randrange(90,360);s+=p(f'M{x} -4Q{x+q.randrange(-40,40)} {l*.6} {x+q.randrange(-16,16)} {l}','none',f'stroke="{q.choice(["#0a4a44","#0d5a4c","#083c40"])}" stroke-width="{q.randrange(4,9)}" stroke-linecap="round"')+c(x,l,7,'#5fe0a0',.5,'filter="url(#b3)"')
  x=0
  while x<W:
   z=q.randrange(84,132);n=q.randrange(1,5)
   for j in range(n):
    xx,yy=x+q.randrange(-10,10),H-(j+1)*z+30;lab=q.choice(['is-number','left-pad','rimraf','isarray','kind-of','once','wrappy','ms','inherits']);s+=wrap(xx,z,lambda v:r(v,yy,z-3,z-3,'#3a4436',4)+r(v,yy,z-3,5,'#6d7a52',3)+r(v+z*.41,yy,z*.16,z-3,'#2a7a68',0,.7)+r(v+10,yy+z*.36,z-23,z*.24,'#cfc39a',2,.55)+t(v+z/2-1,yy+z*.53,lab,z*.125,'#25301f'))
   x+=z+q.randrange(-4,60)
 if w==3:
  for i in range(5):
   x,y,z=i*282+q.randrange(90),q.randrange(180,430),q.uniform(.8,1.300)
   def isle(v):
    s=''.join(el(v+k*z,y+(26 if k in(0,160) else 36)*z,48*z,28*z,'#d9ddff',.95) for k in(0,40,80,120,160))
    for j in range(4):s+=r(v+(8+j*38)*z,y-(50+(j*37)%60)*z,30*z,(74+(j*37)%60)*z,'#8d97e0',4)+''.join(r(v+(13+j*38)*z,y-(40+(j*37)%60-k*12)*z,20*z,5*z,['#c8f7ff','#6f7bd0'][(j+k)%2],1) for k in range(5))
    return s+''.join(el(v+k*z,y+34*z,38*z,20*z,'#f7f4ff') for k in(-6,34,76,118,164))
   s+=wrap(x,300,isle)
 if w==4:
  x=0
  while x<W:
   w0,h=q.choice([110,150,180]),q.randrange(220,430);y=H-h
   def block(v):
    g=random.Random(int(x));s=r(v,y,w0,h,'#22081a')+r(v,y,w0,6,'#8a2436')+r(v+w0*.3,y-46,5,46,'#22081a')+c(v+w0*.3+2,y-48,7,'#ff3a3a')+c(v+w0*.3+2,y-48,22,'#ff3a3a',.5,'filter="url(#b8)"')
    for j in range(int(h//34)):
     for i in range(int((w0-20)//24)):s+=r(v+12+i*24,y+20+j*34,14,18,g.choice(['#ff5a2c','#5a1428','#5a1428','#ffa23c','#3a0c20']),1)
    if g.random()<.6:s+=r(v+18,y+66,w0-36,34,'#0c040c',4,1,'stroke="#ff4d4d" stroke-width="3"')+t(v+w0/2,y+90,g.choice(['ERR 500','ON CALL','REVERT','P0']),18,'#ff6a5e')
    return s
   s+=wrap(x,w0,block);x+=w0+q.randrange(10,110)
 return s
def near(w):
 q=random.Random(w+40);s=''
 if w==1:
  for i in range(7):x=i*201;d=q.randrange(90,190);s+=wrap(x,260,lambda v:p(f'M{v} -6Q{v+115} {d} {v+240} -6','none','stroke="#0f0428" stroke-width="7"')+p(f'M{v} -6Q{v+115} {d-3} {v+240} -6','none','stroke="#4b2a98" stroke-width="1.600"'))
  for i in range(3):
   x=120+i*470;s+=wrap(x,220,lambda v:r(v+92,0,8,128,'#0f0428')+r(v,120,200,116,'#0f0428',8)+r(v+9,129,182,98,'#1c1050',4)+''.join(r(v+20,142+j*13,q.randrange(40,140),5,q.choice(['#46deff','#ff5ca8','#7cf5a0','#ffd84a']),2,.75) for j in range(6)))
 if w==2:
  for i in range(9):
   x,l=i*157+q.randrange(50),q.randrange(120,300);s+=p(f'M{x} -6C{x+40} {l*.4} {x-40} {l*.7} {x+10} {l}','none','stroke="#04181c" stroke-width="13" stroke-linecap="round"')
   for k in range(4):s+=el(x+(-1)**k*13,l*(.3+k*.2),16,7,'#07282a',1,f'transform="rotate({(-1)**k*28} {x} {l*(.3+k*.2)})"')
  s+=''.join(c(q.randrange(W),q.randrange(500),q.uniform(1.500,3.500),'#aaffcf',.7) for _ in range(26))
 if w==3:
  for i in range(6):
   x,y=i*235+q.randrange(60),q.randrange(560,640);s+=wrap(x,360,lambda v:''.join(el(v+k,y+e,90,46,'#fff',.8,'filter="url(#b3)"') for k,e in((0,20),(70,-8),(140,4),(210,24)))+el(v+100,y+46,190,30,'#ffd6e2',.7,'filter="url(#b8)"'))
 if w==4:
  s+=r(0,64,W,16,'#0c0309')+r(0,64,W,3,'#6a2030')
  for i in range(16):s+=p(f'M{i*88} 80L{i*88+44} 118L{i*88+88} 80','none','stroke="#0c0309" stroke-width="8"')
  s+=r(0,114,W,10,'#0c0309')
  for i in range(4):x=70+i*352;s+=r(x,118,6,52,'#0c0309')+p(f'M{x-22} 184Q{x+3} 146 {x+28} 184Z','#ff3a3a')+c(x+3,186,52,'#ff3a3a',.35,'filter="url(#b18)"')
 return s
def backdrop(name,f,w):
 im=render(f'<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="1024" viewBox="0 0 {W} {H}" preserveAspectRatio="none">{bd}<g id="wrap">{f(w)}</g><use href="#wrap" x="-{W}"/><use href="#wrap" x="{W}"/></svg>',(2048,1024))
 if name=='far':im=im.convert('RGB')
 im.save(f'assets/bg/{name}{w}.png',optimize=True)
pathlib.Path('assets/bg').mkdir(exist_ok=True)
jobs=[lambda n=n,f=f,w=w:backdrop(n,f,w) for n,f in(('far',far),('mid',mid),('near',near)) for w in(1,2,3,4)] if 'sheet' not in sys.argv else []
with ThreadPoolExecutor(3) as ex:
 for j in [ex.submit(sheet)]*(('bg' not in sys.argv))+[ex.submit(j) for j in jobs]:j.result()
