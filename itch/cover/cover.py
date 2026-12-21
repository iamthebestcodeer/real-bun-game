from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from PIL import Image
import cairosvg,random,math
random.seed(28)
s=['''<svg xmlns="http://www.w3.org/2000/svg" width="1260" height="1000" viewBox="0 0 630 500">
<defs>
<radialGradient id="sky" cx=".49" cy=".60" r=".72"><stop stop-color="#b53ae8"/><stop offset=".46" stop-color="#51238f"/><stop offset="1" stop-color="#10092d"/></radialGradient>
<linearGradient id="lava" x2="0" y2="1"><stop stop-color="#fffca0"/><stop offset=".17" stop-color="#ffb21d"/><stop offset=".42" stop-color="#ff4c26"/><stop offset="1" stop-color="#eb1056"/></linearGradient>
<linearGradient id="dough" x2=".2" y2="1"><stop stop-color="#fff"/><stop offset=".67" stop-color="#fffaf2"/><stop offset="1" stop-color="#ffd3b5"/></linearGradient>
<linearGradient id="band" x2=".2" y2="1"><stop stop-color="#8affff"/><stop offset=".45" stop-color="#32e6ff"/><stop offset="1" stop-color="#1492ee"/></linearGradient>
<linearGradient id="gold" x2=".4" y2="1"><stop stop-color="#fffba1"/><stop offset=".45" stop-color="#ffe435"/><stop offset="1" stop-color="#ff9720"/></linearGradient>
<path id="star" d="M0-18 Q3-3 14 0 Q3 3 0 18 Q-3 3-14 0 Q-3-3 0-18"/>
<g id="coin" stroke-linejoin="round"><ellipse cx="6" rx="25" ry="32" fill="#ec6915" stroke="#2a1034" stroke-width="5"/><ellipse rx="25" ry="32" fill="url(#gold)" stroke="#2a1034" stroke-width="4"/><ellipse rx="17" ry="24" fill="#ffaf00" stroke="#ff8a10" stroke-width="3"/><path d="M-8-11L0-17 6-16 5 10 11 10 11 16-9 16-9 10-3 10-2-7-8-4Z" fill="#e35d03"/><path d="M-8-13L0-19 6-18 5 7 11 7 11 13-9 13-9 7-3 7-2-10-8-7Z" fill="#fff58a"/><path d="M-20-8 Q-14-32 4-28" fill="none" stroke="#fff" stroke-width="4" stroke-linecap="round"/></g>
</defs>
<rect width="630" height="500" fill="url(#sky)"/>''']
a=s.append
for i in range(24):
 a(f'<path d="M300 306L-190 271 -190 323Z" transform="rotate({i*15} 300 306)" fill="#df76ff" opacity=".066"/>')
for i in range(84):
 x=random.randint(-30,600);y=random.randrange(10,466);w=random.randrange(8,79)
 a(f'<path d="M{x} {y}l{w} {-w*.15}" stroke="{random.choice(["#8a5aff","#fe53d8","#64d8ff"])}" opacity=".24" stroke-width="{random.choice([1,2,4])}"/>')
for x in range(-10,660,41):
 y=random.randint(337,421)
 a(f'<rect x="{x}" y="{y}" width="40" height="180" fill="#200f51" opacity=".8"/>')
 for j in range(7):
  a(f'<rect x="{x+5}" y="{y+8+j*12}" width="{random.randint(9,31)}" height="4" fill="{random.choice(["#6838b2","#5541b5","#0476a5","#ca4198"])}"/>')
for x,y,k in [(44,197,.8),(141,165,.5),(453,177,.65),(584,287,.84),(495,337,.5),(172,356,.63),(557,137,.44),(29,37,.55),(596,32,.45),(440,415,.58),(317,413,.48),(87,313,.42)]:
 a(f'<use href="#star" xlink:href="#star" transform="translate({x} {y}) scale({k})" fill="#fff49f"/>')
a('''<path d="M0 441L152 433Q194 435 202 398Q206 418 227 424Q255 429 269 411Q271 431 295 435L382 442Q416 441 428 425Q443 440 469 431L630 415V500H0Z" fill="url(#lava)" stroke="#ff6282" stroke-width="8"/>
<path d="M0 450L166 440Q196 436 201 418Q215 441 273 437L382 448Q424 445 426 435Q440 446 469 438L630 422" stroke="#fff7a0" stroke-width="6" fill="none"/>
<path d="M0 472L235 461 158 476 303 466 365 482 494 454 630 467V500H0Z" fill="#b60a54" opacity=".6"/>''')
for i in range(47):
 x=random.randrange(5,625);y=random.randrange(385,498)
 a(f'<rect x="{x}" y="{y}" width="{random.randint(2,6)}" height="{random.randint(3,10)}" fill="#ffdb68" transform="rotate(24 {x} {y})"/>')
for x,y,w in [(-60,368,210),(492,356,216)]:
 a(f'<g transform="translate({x} {y})"><rect y="12" width="{w}" height="164" fill="#170d39" stroke="#100622" stroke-width="7"/>')
 for j in range(4):
  for i in range(4):
   u=i*53;v=j*42+21
   a(f'<rect x="{u}" y="{v}" width="50" height="39" fill="#433574"/><path d="M{u+3} {v+4}h43" stroke="#7366a3" stroke-width="3"/><path d="M{u+6} {v+15}h22m-22 7h32" stroke="#2b2058" stroke-width="4"/><rect x="{u+34}" y="{v+9}" width="11" height="4" fill="#ff4589"/>')
 a(f'<rect x="-3" y="-4" width="{w+6}" height="26" rx="4" fill="#ff3796" stroke="#160d36" stroke-width="6"/><path d="M0 1H{w}" stroke="#ffb2e1" stroke-width="6"/><path d="M0 14H{w}" stroke="#791664" stroke-width="5" stroke-dasharray="10 4"/></g>')
for x,y,k,r in [(78,267,.91,-19),(470,250,1.04,14),(548,215,1.26,20)]:
 a(f'<use xlink:href="#coin" transform="translate({x} {y}) rotate({r}) scale({k})"/>')
a('''<use xlink:href="#star" transform="translate(541 177) scale(.95)" fill="white"/>
<g transform="translate(306 283) rotate(-11)" stroke="#180e32" stroke-width="8" stroke-linecap="round" stroke-linejoin="round">
<path d="M-87-46Q-122-86-163-77L-150-62-186-53Q-136-50-105-19Z" fill="url(#band)"/>
<path d="M-87-42Q-114-22-180-14L-164-4-184 9Q-127 10-92-14Z" fill="#24b8ff"/>
<path d="M-144-66L-114-54M-147-4L-118-14" stroke="#abffff" stroke-width="4"/>
<path d="M-63 55Q-103 46-129 76Q-148 103-116 106Q-91 109-53 81Z" fill="url(#dough)"/>
<path d="M65 63Q118 35 126 68Q132 95 87 100L62 88Z" fill="url(#dough)"/>
<path d="M-109 15C-110-25-90-54-49-77Q-64-81-66-95Q-72-121-45-117Q-28-115-24-91Q-16-85 2-84C75-81 113-34 112 21C110 68 69 98 4 98C-54 98-107 72-109 15Z" fill="url(#dough)"/>
<path d="M-96 33C-67 93 36 89 91 51Q65 91 5 91Q-72 91-96 33" fill="#ffdbc9" stroke="none"/>
<path d="M-103-25Q-30-47 92-29L77-52Q-5-71-88-49Z" fill="url(#band)" stroke-width="6"/>
<path d="M-83-45Q-31-59 48-49" fill="none" stroke="#baffff" stroke-width="5"/>
<g fill="#1e1236" stroke="none"><ellipse cx="-7" cy="4" rx="10" ry="15"/><ellipse cx="69" cy="4" rx="10" ry="15"/></g>
<g fill="white" stroke="none"><circle cx="-10" cy="-1" r="3.5"/><circle cx="66" cy="-1" r="3.5"/></g>
<g fill="#ff90a8" stroke="none"><ellipse cx="-32" cy="25" rx="16" ry="8"/><ellipse cx="87" cy="24" rx="12" ry="7"/></g>
<path d="M16 22Q32 31 49 21C46 51 24 56 16 22Z" fill="#482243" stroke-width="5"/>
<path d="M24 35Q32 30 42 34Q32 52 24 35" fill="#ff7e95" stroke="none"/>
<path d="M-86 7Q-78-13-65-12" fill="none" stroke="white" stroke-width="9"/>
</g>''')
font=TTFont('/usr/share/fonts/truetype/lilita-one/LilitaOne-Regular.ttf')
gs=font.getGlyphSet()
letters=[]
for i,(ch,c) in enumerate(zip('BUNRUN',['#ff5267','#5ae4ff','#ffe066','#ffce49','#6cf590','#62eaff'])):
 glyph=gs[font.getBestCmap()[ord(ch)]];pen=SVGPathPen(gs);glyph.draw(pen)
 x=[93,175,257,365,447,531][i];y=[137,128,124,124,128,137][i];r=[-9,-5,-3,3,5,9][i]
 letters.append((f'translate({x} {y}) rotate({r}) scale(.139 -.139) translate({-glyph.width/2} 0)',pen.getCommands(),c))
for layer in range(4):
 for transform,d,c in letters:
  color=['#120a28','#120a28','#fff8f0',c][layer]
  a(f'<path transform="translate(0 {[10,0,-2,1][layer]}) {transform}" d="{d}" fill="{color}" stroke="{color}" stroke-linejoin="round" stroke-width="{[165,154,20,10][layer]}"/>')
a('</svg>')
svg=''.join(s).replace('<svg xmlns=', '<svg xmlns:xlink="http://www.w3.org/1999/xlink" xmlns=')
open('Bun-Run.svg','w').write(svg)
cairosvg.svg2png(bytestring=svg.encode(),write_to='Bun-Run-HD.png',output_width=2520,output_height=2000)
im=Image.open('Bun-Run-HD.png').convert('RGB')
for w,name in [(630,'Bun-Run-itch'),(315,'thumb'),(1260,'Bun-Run-HD')]:
 im.resize((w,w*500//630),Image.Resampling.LANCZOS).save(name+'.png')
