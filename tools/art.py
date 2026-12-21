"""Draws every sprite as vector art and packs a 3x atlas (sharp up to a 3840px-wide screen).
Needs Google Chrome or Chromium, Pillow, NumPy, and the Lilita One and DejaVu Sans Mono fonts.
Writes assets/sheet.png, assets/grid.png, the effects, and Atlas.cs."""
from PIL import Image,ImageDraw,ImageFont
import numpy as np,random,shutil,subprocess,tempfile,wave,pathlib
FONT='/usr/share/fonts/truetype/lilita-one/LilitaOne-Regular.ttf'
CHROME=next(filter(None,map(shutil.which,['google-chrome','chromium','chromium-browser'])))
S,PAD=3,8
SIZE=(4096,2048)
DARK='#0e051c'
def render(svg,size):
 with tempfile.TemporaryDirectory() as d:
  p=pathlib.Path(d)
  (p/'a.html').write_text('<!doctype html><style>*{margin:0}svg{display:block}</style>'+svg)
  subprocess.run([CHROME,'--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=1','--default-background-color=00000000',f'--user-data-dir={d}/p',f'--window-size={size[0]},{size[1]}',f'--screenshot={d}/o.png',(p/'a.html').as_uri()],check=True,capture_output=True)
  im=Image.open(p/'o.png').convert('RGBA');im.load()
 assert im.size==size,im.size
 return im
def r(x,y,w,h,f,rx=0,o=1,extra=''):
 return f'<rect x="{x:.2f}" y="{y:.2f}" width="{w:.2f}" height="{h:.2f}" fill="{f}" rx="{rx}" opacity="{o}" {extra}/>'
def text(x,y,s,size,f,anchor='middle',o=1,extra=''):
 return f'<text x="{x}" y="{y}" font-family="DejaVu Sans Mono" font-weight="700" font-size="{size}" fill="{f}" text-anchor="{anchor}" opacity="{o}" xml:space="preserve" {extra}>{s}</text>'
def path(d,f='none',extra=''): return f'<path d="{d}" fill="{f}" {extra}/>'

art={} # id: (width,height,svg,opaque)
def add(i,w,h,svg,opaque=False): art[i]=(w,h,svg,opaque)

# Masonry
def block(face,lit,shade,ink,body):
 return (r(-1,-1,50,50,shade)+r(0,0,47,46.6,face)+r(0,0,47,2.6,lit)+r(0,0,1.2,46.6,lit,0,.55)
  +r(0,42,47,4.6,ink,0,.10)+r(45.6,2.6,1.4,44,ink,0,.16)+body)
def stone(label,tab=None):
 b=text(23.5,24.5,label,11.5,'#fff',o=.34)+text(23.5,23.7,label,11.5,'#393249')
 b+=r(9,31,15,2,'#575069',1)+r(27,31,6,2,'#575069',1)+r(37,37,3,2,'#575069',1)
 if tab:b+=r(24,0,17,5.4,tab)+r(24,0,17,1.5,'#fff',0,.35)
 return block('#918ba5','#c9c4d9','#4a4260','#1b1230',b)
for i,(s,t) in enumerate([('bun',None),('run',None),('.ts',None),('test','#e5476f'),('http',None),('.tsx','#3aa6dd'),('json',None),('add',None)]):add(i+1,48,48,stone(s,t),True)
add(0,48,48,block('#b8962c','#f0d667','#5c4310','#3b2400',text(23.5,22,'bun','13','#4b3205')+text(23.5,34,'.lock',10.5,'#4b3205')),True)
def rack(a,b):
 s=''
 for j in range(3):
  y=8+j*11.5
  s+=r(7,y,15,7,a,1)+r(25,y,15,7,a,1)+r(7,y,15,1.7,'#fff',1,.4)+r(25,y,15,1.7,'#fff',1,.4)
  s+=r(10,y+3.5,6,1.6,b)+r(28,y+3.5,9,1.6,b)
 return block('#cdb7d6','#fff1ff','#574665','#34143c',s)
add(9,48,48,rack('#e8446c','#7d1c43'),True)
add(10,48,48,rack('#ee5673','#54cdbf'),True)
add(11,48,48,block('#c4b2cf','#fff1ff','#574665','#34143c',''.join(r(6,8+j*7,35,3.4,['#6fa7ab','#da7c97'][j%2],1.4)+r(6,8+j*7,35,1,'#fff',.5,.4) for j in range(5))),True)

# Keyboard underside shared by the hovering platforms
defs="""<defs>
<linearGradient id="belly" x2="0" y2="1"><stop stop-color="#2c1f94"/><stop offset=".55" stop-color="#1d1168"/><stop offset="1" stop-color="#120742"/></linearGradient>
<linearGradient id="pink" x2="0" y2="1"><stop stop-color="#ff9fd2"/><stop offset=".2" stop-color="#ff3d9c"/><stop offset="1" stop-color="#c4116f"/></linearGradient>
<linearGradient id="steel" x2="0" y2="1"><stop stop-color="#fff"/><stop offset=".3" stop-color="#cfcbdc"/><stop offset="1" stop-color="#8982a0"/></linearGradient>
<linearGradient id="teal" x2="0" y2="1"><stop stop-color="#7ff0e6"/><stop offset=".25" stop-color="#2ea7ae"/><stop offset="1" stop-color="#1b6c8a"/></linearGradient>
<linearGradient id="screen" x2="1" y2="1"><stop stop-color="#1c4d78"/><stop offset=".5" stop-color="#3a3478"/><stop offset="1" stop-color="#1b4f7c"/></linearGradient>
<linearGradient id="cab" x2="0" y2="1"><stop stop-color="#a5ccff"/><stop offset="1" stop-color="#5a78cc"/></linearGradient>
<radialGradient id="spot"><stop stop-color="#3fe0ff"/><stop offset="1" stop-color="#3fe0ff" stop-opacity="0"/></radialGradient>
<linearGradient id="heat" x2="0" y2="1"><stop stop-color="#ff1a62" stop-opacity="0"/><stop offset=".55" stop-color="#e8135f" stop-opacity=".75"/><stop offset="1" stop-color="#ff2e55"/></linearGradient>
<linearGradient id="melt" x2="0" y2="1"><stop stop-color="#fff3a0"/><stop offset=".25" stop-color="#ffc22e"/><stop offset="1" stop-color="#ff6a25"/></linearGradient>
<radialGradient id="dough" cx=".42" cy=".34" r=".75"><stop stop-color="#fff"/><stop offset=".62" stop-color="#fffdf8"/><stop offset="1" stop-color="#f3d9c4"/></radialGradient>
<linearGradient id="band" x2="0" y2="1"><stop stop-color="#6fe2ff"/><stop offset="1" stop-color="#1f9fe0"/></linearGradient>
<linearGradient id="gold" x2=".5" y2="1"><stop stop-color="#fff59a"/><stop offset=".5" stop-color="#ffd52e"/><stop offset="1" stop-color="#ffab12"/></linearGradient>
<radialGradient id="cap" cx=".38" cy=".25" r=".85"><stop stop-color="#ff9a6d"/><stop offset=".45" stop-color="#f4502f"/><stop offset="1" stop-color="#b81f2b"/></radialGradient>
<linearGradient id="crate" x2="0" y2="1"><stop stop-color="#5a4b5c"/><stop offset="1" stop-color="#352a3c"/></linearGradient>
</defs>"""
def keys(w,h,seed,hot,y0=0):
 q=random.Random(seed);s=path(f'M2 {y0}H{w-2}L{w-7} {y0+h*.55}Q{w-11} {y0+h-1} {w-27} {y0+h-1}H27Q11 {y0+h-1} 7 {y0+h*.55}Z','url(#belly)')
 rows=3 if h>44 else 2;step=12
 for j in range(rows):
  inset=9+j*j*4.5;n=int((w-inset*2)//step);left=(w-n*step)/2;yy=y0+5+j*(h-8)/rows
  for i in range(n):
   near=1-abs((i+.5)/n-.5)*2
   c=q.choice(hot) if q.random()<.2+near*.55 else q.choice(['#3a2ba6','#3324a0','#4735b8'])
   kh=(h-8)/rows-3.6
   s+=r(left+i*step+1.3,yy,step-2.6,kh,c,1.8,1-.22*j)+r(left+i*step+2.2,yy+.8,step-4.4,1.3,'#fff',.6,.32-.08*j)
 return s
cool=['#2f7bff','#29a5ff','#5b5cf0','#8d45e0']
for n in (3,4,5,6,8):
 w=n*48;s=keys(w-24,53,n,cool,21).replace('<path',f'<g transform="translate(12 0)"><path',1)+'</g>'
 s+=r(0,0,w,23,'#4c4563',2)+r(0,0,w,20.5,'url(#steel)',2)+r(4,6.5,w-8,9.5,'#241b3a',1.5)
 m=int((w-10)//8);left=(w-m*8)/2
 for i in range(m):
  k=max(0,1-abs((i+.5)/m-.55)*3.2);c=[int(a+(b-a)*k) for a,b in zip((166,160,186),(70,222,255))]
  s+=r(left+i*8+1,8,6,6.5,'#%02x%02x%02x'%tuple(c),.8)
 s+=f'<ellipse cx="{w*.55}" cy="11" rx="{w*.24}" ry="10" fill="url(#spot)" opacity=".5"/>'
 add(110+n,w,75,s)
for n in (3,4):
 w=n*48;s=f'<g transform="translate(5 0)">{keys(w-10,50,n+20,["#4048e8","#3f6bff","#7a3ce0"],21)}</g>'
 s+=r(0,0,w,25,'#7d0a50',2.5)+r(0,0,w,22.5,'url(#pink)',2.5)+r(4,7.5,w-8,9.5,'#a80f61',1.5)
 m=int((w-10)//8);left=(w-m*8)/2
 q=random.Random(n)
 for i in range(m):s+=r(left+i*8+1,9,6,6.5,q.choice(['#ff5cae','#ff72ba','#ff5cae','#ffc3df']),.8)
 add(120+n,w,72,s)
add(22,166,52,keys(166,51,9,cool))

# Teal console desks
def console(w,seed):
 q=random.Random(seed)
 s=path(f'M0 76H{w}L{w-5} 96Q{w-8} 107 {w-20} 107H20Q8 107 5 96Z','#1b1156')
 for j in range(2):
  m=int((w-16-j*14)//12);left=(w-m*12)/2
  for i in range(m):
   c=q.choice(['#4aa9c4','#6a8fd0','#5a78c8','#8b7bd4','#3fbfc0']);yy=80+j*13
   s+=r(left+i*12+1.2,yy,9.6,9.8,c,2,1-.2*j)+r(left+i*12+2.2,yy+1,7.6,1.8,'#fff',.8,.45)
 s+=r(0,18,w,61,'#1a5478')+r(0,70,w,7,'#36bfd0')+r(0,70,w,1.8,'#a5fbff')
 a,b=36,w-36
 s+=r(a,25,b-a,42,'#0d2147',3)+r(a+1.5,26.5,b-a-3,39,'url(#screen)',2)
 # Real little programs instead of smeared video text
 lines=[[('import','#ff7ab8'),('bun','#8ff7ff')],[('serve','#ffd866'),('({','#dfe9ff')],[('port:','#a6b7ff'),('3000','#7cf5a0')],[('})','#dfe9ff'),('// fast','#8a94c9')]]
 size=6.6;adv=size*.602
 for j,l in enumerate(lines):
  x=a+6+(4 if j==2 else 0)
  for t,c in l:s+=text(x,35+j*8.6,t,size,c,'start');x+=(len(t)+(0 if t in('serve',) else 1))*adv
 if b-a>110:
  x=a+62;m=int((b-x-10)//7)
  for i in range(m):
   h=6+22*abs(np.sin(i*1.3+seed));s+=r(x+i*7,61-h,4.6,h,['#38e0d8','#ff5f9e','#9a7bff'][i%3],1,.9)
  s+=path(f'M{x} 33h{m*7-3}','none','stroke="#8ff7ff" stroke-width="1.6" stroke-dasharray="9 3 4 3" opacity=".8"')
 for x in (1.5,w-33.5):
  s+=r(x,27,32,50,'#26407f',2.5)+r(x+1.2,28.2,29.6,46,'url(#cab)',2)+r(x+1.2,28.2,29.6,2.2,'#e4f3ff',1)
  s+=r(x+6,36,20,2,'#3d58a8',1)+r(x+6,41,20,2,'#3d58a8',1)+r(x+6,46,20,2,'#3d58a8',1)
  s+=r(x+6,56,20,11,'#26123c',1.5)+r(x+8.5,59.8,4,3.6,'#ff4a78',1)+r(x+14.5,59.8,4,3.6,'#ff4a78',1)+r(x+20.5,59.8,3,3.6,'#7cf5a0',1)
 s+=r(0,0,w,25,'#123f5c',2)+r(0,0,w,22.5,'url(#teal)',2)+r(4,7,w-8,11.5,'#0f4560',1.5)
 m=int((w-10)//6);left=(w-m*6)/2
 for i in range(m):
  h=q.choice([4,6,8,8]);s+=r(left+i*6+1,12.8-h/2,4,h,q.choice(['#7ff0e6','#4fd0d4','#b9fff5','#4fd0d4']),.8)
 return s
for n in (3,4,5,7):add(100+n,n*48,108,console(n*48,n))

# Lava with a seamless 144px period
q=random.Random(5);s=r(0,0,144,52,'url(#heat)')
for i in range(34):
 x,w=q.randrange(0,144),q.choice([5,8,12,17]);y=q.randrange(16,46);c=q.choice(['#ff4b86','#c81f86','#ff7a59','#8e1f86'])
 for z in(x,x-144):s+=r(z,y,w,q.choice([2.5,4,6]) if z==x else 4,c,0,.55) if x+w<=144 else ''
for i in range(24):
 h=[4,9,15,7,3,6,20,30,17,8,4,7,12,6,3,5,13,24,11,5,8,16,8,3][i];x=i*6
 s+=r(x,53-h,6.05,h+2,'#ff7a2b')+r(x,53-h*.55,6.05,h*.55+2,'#ffc22e')
 if h>14:s+=r(x+1.5,53-h-8,3,3.4,'#ffd95a')+r(x+3,53-h-14,2,2.4,'#ff8d4d')
s+=r(0,50,144,17,'url(#melt)')
for x,w in[(9,22),(48,12),(77,30),(121,14)]:s+=r(x,56,w,2.4,'#fffbd0',1.2,.85)+r(x+7,61,w*.6,1.8,'#d93a1c',.9,.5)
s+=r(0,65,144,3.2,'#eaf6ff')+r(0,68.2,144,2.4,'#5560c8')+r(0,70.5,144,20,'#1d7f93')+r(0,70.5,144,1.6,'#64dbe0')
s+=text(0,83.5,'bun --hot lava.ts ',13.29,'#0c3e55','start')+text(0,82.6,'bun --hot lava.ts ',13.29,'#d9fffb','start')
add(24,144,90,s,True)

# Pickups and props
s=path('M5 27Q5 24 8 24H40Q43 24 43 27V51H5Z','#4b3a4c',f'stroke="{DARK}" stroke-width="1.6"')+r(7.5,26.5,33,2.2,'#8a7288',1)+r(5.8,45,36.4,5.4,'#2f2436')
for x in(10,35):s+=r(x,32,3,3,'#8a7288',1.5)
q1='<text x="24" y="42" font-family="Lilita One" font-size="47" text-anchor="middle" '
s+=q1+f'fill="{DARK}" stroke="{DARK}" stroke-width="6" stroke-linejoin="round">?</text>'+q1+'fill="#a80f2e" transform="translate(0 1.6)">?</text>'+q1+'fill="#ff3b46">?</text>'
s+=path('M15 14Q17 9 23 8.6','none','stroke="#ffb0a6" stroke-width="2.4" stroke-linecap="round"')
add(26,48,52,s)
s=r(4,4,88,80,'#1d1226',3)+r(14,2,68,82,'url(#crate)',3)+r(14,2,68,3,'#8a7488',1.5)+r(4,14,9,66,'#2c1f36',1.5)+r(83,14,9,66,'#2c1f36',1.5)
for y in(22,34,46,58,70):s+=r(6,y,5,2.6,'#6a4f66',1)+r(85,y,5,2.6,'#6a4f66',1)
s+=r(29,36,38,31,'#20142a',2,1,'stroke="#ffc53a" stroke-width="3"')+path('M48 36V67M36 34Q33 25 40 26Q46 27 48 35Q50 27 56 26Q63 25 60 34','none','stroke="#ffc53a" stroke-width="3" stroke-linecap="round"')
s+=r(18,75,60,4,'#1d1226',2)+r(0,84,96,10,'#8a5a0c',2)+r(0,84,96,7.4,'#ffc22e',2)+r(2,84.8,92,2,'#fff0a0',1)
add(27,96,94,s)
s=path('M17 36H40L37 50Q28.5 60 20 50Z','#4fc7e8',f'stroke="{DARK}" stroke-width="3" stroke-linejoin="round"')+path('M22 39H35L33 49Q28.5 54 24 49Z','#d6fbff')
s+=path('M3 32C3 14 14 3.5 28.5 3.5S54 14 54 32Q54 41 43 41H14Q3 41 3 32Z','url(#cap)',f'stroke="{DARK}" stroke-width="3"')
s+=path('M11 21Q15 10 26 8','none','stroke="#ffd0b0" stroke-width="3.2" stroke-linecap="round"')+path('M6 34Q28 41 51 34','none','stroke="#8c1624" stroke-width="2.2" opacity=".6"')
s+=f'<text x="28.5" y="31" font-family="Lilita One" font-size="17" text-anchor="middle" fill="#fff4e2" stroke="#8c1624" stroke-width="3" paint-order="stroke" stroke-linejoin="round">BUG</text>'
add(33,57,60,s)
s=f'<ellipse cx="33.5" cy="30.5" rx="26.5" ry="28.5" fill="#d8481a" stroke="{DARK}" stroke-width="2.4"/><ellipse cx="29.5" cy="30.5" rx="27" ry="28.5" fill="url(#gold)" stroke="{DARK}" stroke-width="1.4"/><ellipse cx="29.5" cy="30.5" rx="20" ry="21.5" fill="#ffa615" stroke="#ef7d0c" stroke-width="2.4"/>'
one='M22 24L30 16H35V38H40V44H21V38H27V25L22 28Z'
s+=path(one,'#c9540a','transform="translate(1 1.8)"')+path(one,'#fff3a0')+path('M7.5 24Q11 10 23 6.5','none','stroke="#fff" stroke-width="3.4" stroke-linecap="round" opacity=".95"')
add(34,62,61,s)
def bun(band):
 k=f'stroke="{DARK}" stroke-width="2.6" stroke-linejoin="round"'
 s=path('M35 21C31 21 30 27 23 27C14 27 9 20 11 12C13 4 23 1 30 5C36 9 35 14 42 17Z','url(#dough)',k)
 s+=path('M42 16C62 16 77.500 28 77.500 48C77.500 67 62 78.500 42.500 78.500S7.500 67 7.500 48C7.500 28 22 16 42 16Z','url(#dough)',k)
 s+=path('M12 58C20 75 60 79 73 57C68 72 57 77 42.500 77S17 71 12 58','#efcfb8','opacity=".55"')+path('M15 9Q19 5 25 6.500','none','stroke="#fff" stroke-width="3" stroke-linecap="round"')
 if band:s+=path('M9.500 36.500Q35 32 66 13L71.500 21.500Q40 41 8.200 47Q7.600 41 9.500 36.500Z','url(#band)',f'stroke="{DARK}" stroke-width="1.5" stroke-linejoin="round"')+path('M13 39Q38 34 64 18','none','stroke="#c8f7ff" stroke-width="2" stroke-linecap="round"')
 return s
def face(dx,dy):
 return f'<g transform="translate({dx} {dy})"><ellipse cx="38" cy="42" rx="4" ry="5.200" fill="#170b22"/><ellipse cx="61" cy="40.500" rx="4" ry="5.200" fill="#170b22"/><circle cx="36.700" cy="40" r="1.500" fill="#fff"/><circle cx="59.700" cy="38.500" r="1.500" fill="#fff"/><ellipse cx="28.500" cy="51.500" rx="5.400" ry="3.200" fill="#ff9db4"/><ellipse cx="69" cy="49.500" rx="4.800" ry="3.200" fill="#ff9db4"/><path d="M44.500 50.500Q51 57.500 57 49.500" fill="none" stroke="#170b22" stroke-width="2.500" stroke-linecap="round"/></g>'
add(100,85,82,bun(True)+face(0,2))
s='<g transform="translate(2 1) scale(.7 .76)">'
halo=f'stroke="{DARK}" stroke-width="11" stroke-linejoin="round"'
s+=path('M42 16C36 14 37 8 30 5C23 1 13 4 11 12C9 20 14 27 20 26C10 32 7.500 40 7.500 48C7.500 67 23 78.500 42.500 78.500S77.500 67 77.500 48C77.500 28 62 16 42 16Z',DARK,halo)
add(39,63,65,s+bun(False)+face(2,0)+'</g>')
s=''
for dy,f,sw in((4,DARK,13),(0,DARK,12),(2,'#b9b2c9',0),(0,'#fff',0)):
 s+=f'<text x="63.5" y="{41+dy}" font-family="Lilita One" font-size="42" text-anchor="middle" textLength="104" fill="{f}" stroke="{f}" stroke-width="{sw}" stroke-linejoin="round">TIME</text>'
add(40,127,54,s)
s='<g transform="scale(.6897 .6839) translate(-25 -10)">'
for dy,sw,shade in((10,165,DARK),(0,154,DARK),(-2,20,'#fff8f0'),(1,10,None)):
 for ch,c,x,y,a in zip('BUNRUN',['#ff5267','#5ae4ff','#ffe066','#ffce49','#6cf590','#62eaff'],[93,175,257,365,447,531],[137,128,124,124,128,137],[-9,-5,-3,3,5,9]):
  f=shade or c
  s+=f'<text transform="translate({x} {y+dy}) rotate({a})" font-family="Lilita One" font-size="139" text-anchor="middle" fill="{f}" stroke="{f}" stroke-width="{sw*.139:.2f}" stroke-linejoin="round">{ch}</text>'
add(36,400,106,s+'</g>')
# White shapes are tinted at draw time
add(43,40,40,'<circle cx="20" cy="20" r="20" fill="#fff"/>')
add(44,60,60,path('M30 0Q34 26 60 30Q34 34 30 60Q26 34 0 30Q26 26 30 0Z','#fff'))
add(45,54,38,path('M0 0L54 19L0 38Z','#fff')+path('M0 0L54 19L46 22L0 6Z','#fff'))
add(46,20,16,f'<ellipse cx="10" cy="8" rx="9.300" ry="7.300" fill="url(#dough)" stroke="{DARK}" stroke-width="1.300"/>')

# Letters keep the original advance widths and proportions. Glow is a radial alpha ramp.
bitmaps={}
for i,ch in enumerate("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ!?+.-/"):
 k=8;im=Image.new('RGBA',(96*k,96*k),(14,5,28,0));g=ImageDraw.Draw(im)
 g.text((48*k,45*k),ch,font=ImageFont.truetype(FONT,66*k),anchor='mm',fill='white',stroke_width=8*k,stroke_fill=DARK)
 # Crop the 96x84 cell to the part glyphs use.
 bitmaps[48+i]=im.resize((96*S,84*S),Image.Resampling.LANCZOS).crop((8*S,4*S,88*S,76*S))
yy,xx=np.mgrid[-127.5:128,-127.5:128]
glow=Image.new('RGBA',(256,256),'white');glow.putalpha(Image.fromarray((255*np.maximum(0,1-np.hypot(xx,yy)/128)**2).round().astype('uint8')));bitmaps[42]=glow

# Shelf packing, tallest first
sizes={i:(w*S,h*S) for i,(w,h,_,_) in art.items()}|{i:b.size for i,b in bitmaps.items()}
at={};shelves=[];top=0
for i in sorted(sizes,key=lambda i:(-sizes[i][1],-sizes[i][0])):
 w,h=sizes[i][0]+PAD*2,sizes[i][1]+PAD*2
 for sh in shelves:
  if sh[0]+w<=SIZE[0] and h<=sh[2]:break
 else:sh=[0,top,h];shelves.append(sh);top+=h
 at[i]=(sh[0]+PAD,sh[1]+PAD);sh[0]+=w
assert top<=SIZE[1],top
svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE[0]}" height="{SIZE[1]}">{defs}'
for i,(w,h,body,_) in art.items():
 x,y=at[i];svg+=f'<svg x="{x}" y="{y}" width="{w*S}" height="{h*S}" viewBox="0 0 {w} {h}">{body}</svg>'
sheet=render(svg+'</svg>',SIZE)
for i,b in bitmaps.items():sheet.paste(b,at[i])
# Repeat the edges of tiling art so filtering and mipmaps never show seams.
for i,(w,h,_,opaque) in art.items():
 if opaque:
  x,y=at[i];w*=S;h*=S;im=np.array(sheet.crop((x,y,x+w,y+h)))
  sheet.paste(Image.fromarray(np.pad(im,((PAD,PAD),(PAD,PAD),(0,0)),'edge')),(x-PAD,y-PAD))
sheet.save('assets/sheet.png',optimize=True)
cells=[at.get(i,(0,0))+sizes.get(i,(0,0)) for i in range(max(sizes)+1)]
pathlib.Path('Atlas.cs').write_text('// Generated by tools/art.py: x, y, width, height of each sprite in assets/sheet.png.\npartial class Game\n{\n    static readonly short[] Atlas = [\n'+''.join(f'        {a}, {b}, {c}, {d}, // {i}\n' for i,(a,b,c,d) in enumerate(cells))+'    ];\n}\n')

# Parallax backdrop: 1536x704 game units, stored at 4096x2048 and repeated horizontally.
q=random.Random(17);b=r(0,0,1536,704,'#1b0431')
def wrap(f,x):return f(x)+f(x-1536)
for j in range(235):
 x,y=q.randrange(1536),q.randrange(704);c=q.choice(['#93087a','#1283b5','#5b24a4'])
 for k in range(q.randint(2,10)):
  w,h=q.randint(4,110),q.choice([2,4,6,9]);z=y+q.randrange(-12,13);o=q.randrange(6,39)/255
  b+=wrap(lambda v:r(v,z,w,h,c,0,o),x);x+=w+q.randrange(2,12)
code=['const server = Bun.serve({','await Bun.build(config)','import { Database } from "bun:sqlite"','return new Response(body)','bun install --frozen-lockfile','export default { port: 3000 }','bun test --watch','for await (const row of rows)']
for j in range(58):
 x,y,t=q.randrange(1536),q.randrange(110,690),q.choice(code);c=q.choice(['#d13aa8','#2fa4d8','#7a4fe0'])
 o=q.uniform(.14,.3);b+=wrap(lambda v:text(v,y,t,8.5,c,'start',round(o,2)),x)
for x in range(0,1536,512):
 for j in range(4):
  rx,ry=(495-24*j)/2,(425+j*19)/2
  b+=f'<ellipse cx="{x+24*j+rx}" cy="{-260+ry}" rx="{rx}" ry="{ry}" fill="none" stroke="#3a7fc4" stroke-width="2.600" opacity=".2"/>'
render(f'<svg xmlns="http://www.w3.org/2000/svg" width="4096" height="2048" viewBox="0 0 1536 704" preserveAspectRatio="none">{b}</svg>',SIZE).convert('RGB').save('assets/grid.png',optimize=True)
# Short synthesized effects
for name,f0,f1,dur in [('jump',280,890,.17),('coin',1350,1820,.15),('hit',370,49,.38),('bounce',180,540,.12),('flag',560,1680,.44),('warn',520,420,.1)]:
 t=np.arange(int(44100*dur))/44100;u=t/dur
 freq=f0+(f1-f0)*(np.floor(u*3)/2 if name in ('flag','coin') else u)
 phase=np.cumsum(freq)*2*np.pi/44100
 s=(np.sin(phase)+.24*np.sin(2*phase)+.12*np.sin(3*phase))*np.minimum(t*300,1)*(1-u)**1.3
 with wave.open('assets/'+name+'.wav','wb') as w:
  w.setparams((1,2,44100,0,'NONE',''));w.writeframes((s*20000).astype('<i2').tobytes())
