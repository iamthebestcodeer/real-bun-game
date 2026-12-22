"""Draws the version 2 cover from the first cover's Bun and logo and the game's own bosses: python3 itch/cover/v2.py, from the repository root.
Needs Google Chrome or Chromium, Pillow and NumPy. Writes Bun-Run-v2.png (1260 x 1000) and Bun-Run-v2-itch.png (630 x 500)."""
import base64,math,pathlib,random,re
from PIL import Image
here=pathlib.Path('itch/cover');W={'__name__':'parts'};source=pathlib.Path('tools/world.py').read_text()
exec(source[:source.index('def sheet():')],W)
old=(here/'Bun-Run.svg').read_text().splitlines();defs=''.join(old[2:9]);bun=''.join(old[14:29])+'</g>'
title=re.sub(r'^</g>','',old[29]).replace('</svg>','')
own=lambda s:re.sub(r'url\(#(\w+)\)',r'url(#w\1)',s).replace(' id="',' id="w')
def g(x,y,k,s,a=0,e=''):return f'<g transform="translate({x} {y}) rotate({a}) scale({k})" {e}>{s}</g>'
def part(n,x,y,k,a=0,e=''):w,h,s,_=W['art'][n];return g(x,y,k,f'<g transform="translate({-w/2} {-h/2})">{own(s)}</g>',a,e)
def picture(f,x,y,w,h,e=''):return f'<image href="data:image/png;base64,{base64.b64encode(pathlib.Path(f).read_bytes()).decode()}" x="{x}" y="{y}" width="{w}" height="{h}" preserveAspectRatio="none" {e}/>'
random.seed(6)
s=[f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="2520" height="2000" viewBox="0 0 630 500"><defs>{defs}{own(W["defs"])[6:-7]}',
 '<linearGradient id="dusk" x2="0" y2="1"><stop stop-color="#1b0838"/><stop offset=".35" stop-color="#5a1478"/><stop offset=".62" stop-color="#d42a78"/><stop offset=".85" stop-color="#ff7a3c"/></linearGradient>',
 '<radialGradient id="aura"><stop stop-color="#ff2f6e" stop-opacity=".95"/><stop offset=".55" stop-color="#ff2f6e" stop-opacity=".38"/><stop offset="1" stop-color="#ff2f6e" stop-opacity="0"/></radialGradient>',
 '<radialGradient id="shine"><stop stop-color="#fff" stop-opacity=".95"/><stop offset=".45" stop-color="#ffe98a" stop-opacity=".5"/><stop offset="1" stop-color="#ffe98a" stop-opacity="0"/></radialGradient>',
 '<linearGradient id="sun" x2="0" y2="1"><stop stop-color="#fff3b0"/><stop offset="1" stop-color="#ff8fb8"/></linearGradient><linearGradient id="fade" x2="1"><stop stop-color="#fff" stop-opacity="0"/><stop offset=".55" stop-color="#fff"/></linearGradient><mask id="tail"><rect x="-60" width="500" height="500" fill="url(#fade)"/></mask>',
 '<linearGradient id="top" x2="0" y2="1"><stop stop-color="#12062a" stop-opacity=".85"/><stop offset="1" stop-color="#12062a" stop-opacity="0"/></linearGradient></defs>',
 '<rect width="630" height="500" fill="url(#dusk)"/>']
a=s.append
for i in range(20):a(f'<path d="M395 285L-420 235V335Z" transform="rotate({i*18+4} 395 285)" fill="#ffd9f2" opacity=".07"/>')
a('<circle cx="430" cy="270" r="128" fill="url(#sun)"/>'+''.join(f'<rect x="295" y="{300+i*17}" width="270" height="{3+i*1.7}" fill="#d42a78" opacity=".85"/>' for i in range(6)))
# The skyline, in three depths.
for depth,(low,high,color,light) in enumerate([(300,350,'#7a1c6e','#ff7fb0'),(330,392,'#3f1056','#ffb347')]):
 x=-14
 while x<640:
  w=random.randint(34,62);y=random.randint(low,high);a(f'<rect x="{x}" y="{y}" width="{w}" height="260" fill="{color}"/>')
  for j in range(9):
   for i in range(int(w/11)-1):
    if random.random()<.42:a(f'<rect x="{x+6+i*11}" y="{y+9+j*13}" width="6" height="6.500" fill="{light}" opacity="{.35+.5*depth*random.random()}"/>')
  x+=w+random.randint(-3,10)
# SEGFAULT, far too close.
a('<ellipse cx="168" cy="262" rx="250" ry="205" fill="url(#aura)"/>');a(part('Seg1',156,258,1.86,-7))
for x,y,k,r in((38,372,1.25,24),(296,182,.95,-22)):a(part('Null',x,y,k,r))
a(part('Bundler1',571,250,.74,9))
# A rush leaves a rainbow behind.
a('<g mask="url(#tail)" fill="none" stroke-linecap="butt">'+''.join(f'<path d="M-20 {452+i*0-i*13}C110 {470-i*13} 215 {436-i*13} 345 {372-i*13}" stroke="{c}" stroke-width="14"/>' for i,c in enumerate(['#b06bff','#4fb8ff','#5ff0a0','#ffe04a','#ff9a3c','#ff4f78']))+'</g>')
a('<path d="M-20 456L152 447Q194 449 202 422Q206 438 227 440Q255 445 269 430Q271 447 295 449L382 456Q416 455 428 441Q443 456 469 447L650 434V520H-20Z" fill="url(#lava)" stroke="#ff6282" stroke-width="7"/><path d="M-20 464L166 454Q196 450 201 438Q215 455 273 451L382 462Q424 459 426 449Q440 460 469 452L650 441" stroke="#fff7a0" stroke-width="5" fill="none"/>')
for i in range(60):x=random.randrange(5,625);y=random.randrange(392,498);a(f'<rect x="{x}" y="{y}" width="{random.uniform(2,5):.1f}" height="{random.uniform(3,8):.1f}" fill="#ffe27a" transform="rotate(24 {x} {y})"/>')
a('<circle cx="392" cy="312" r="190" fill="url(#shine)"/>')
star=lambda n,q,R:'M'+'L'.join(f'{(R if i%2==0 else q)*math.sin(i*math.pi/n):.1f} {-(R if i%2==0 else q)*math.cos(i*math.pi/n):.1f}' for i in range(2*n))+'Z'
a(f'<path d="{star(14,122,152)}" transform="translate(394 312) rotate(7)" fill="#ffe04a" stroke="#fff6c0" stroke-width="5" opacity=".92"/>')
a(g(392,316,1.06,bun,-11,'stroke="#180e32" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"')[:-4]+'</g>' if not bun.endswith('</g></g>') else g(392,316,1.06,bun[:-4],-11,'stroke="#180e32" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"'))
for x,y,k,r in((545,404,.86,14),(590,350,.72,20)):a(f'<use xlink:href="#coin" transform="translate({x} {y}) rotate({r}) scale({k})"/>')
for x,y,k in((40,215,.7),(520,196,.75),(610,190,.55),(268,404,.7),(498,452,.5),(92,428,.55),(318,206,.6)):a(f'<use xlink:href="#star" transform="translate({x} {y}) scale({k})" fill="#fffbe0"/>')
a('<rect width="630" height="190" fill="url(#top)"/>');a(g(-6,2,1.02,title));a('</svg>')
im=W['render'](''.join(s),(2520,2000)).convert('RGB')
im.resize((1260,1000),Image.Resampling.LANCZOS).save(here/'Bun-Run-v2.png',optimize=True);im.resize((630,500),Image.Resampling.LANCZOS).save(here/'Bun-Run-v2-itch.png',optimize=True)
