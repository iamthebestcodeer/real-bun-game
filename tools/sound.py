"""Synthesizes every effect and cuts the narrator remixes. Needs NumPy and SciPy. Run from the repository root.
The remixes only rearrange, repeat, pitch and echo the recorded clips in assets/voice. No speech is generated.
Music: pass a folder holding Juhani Junkala's two CC0 packs to rebuild the Ogg files (needs FFmpeg)."""
import numpy as np,wave,sys,subprocess,pathlib
from scipy.signal import butter,sosfilt
R=44100;rng=np.random.default_rng(7)
def T(d):return np.arange(int(R*d))/R
def osc(f,d,shape='sine',duty=.5):
 f=np.broadcast_to(f(np.linspace(0,1,int(R*d))) if callable(f) else f,(int(R*d),));ph=np.cumsum(f)/R%1
 if shape=='sine':return np.sin(2*np.pi*ph)
 if shape=='tri':return 4*np.abs(ph-.5)-1
 if shape=='saw':return sum(np.sin(2*np.pi*k*np.cumsum(f)/R)/k*(k*f<18000) for k in range(1,9))*.6
 return sum(np.sin(2*np.pi*k*np.cumsum(f)/R)*np.sin(np.pi*k*duty)/k*(k*f<18000) for k in range(1,14))*.9
def env(d,a=.004,k=5.):t=T(d);return np.minimum(t/a,1)*np.exp(-k*t/d)*np.minimum((d-t)/.006,1)
def noise(d,lo,hi):return sosfilt(butter(2,[lo,min(hi,20000)],'band',fs=R,output='sos'),rng.uniform(-1,1,int(R*d)))*1.6
def sweepnoise(d,f0,f1,q=.5):
 n=rng.uniform(-1,1,int(R*d));y=np.zeros_like(n);lp=bp=0.;f=2*np.sin(np.pi*np.geomspace(f0,f1,len(n))/R)
 for i in range(len(n)):lp+=f[i]*bp;hp=n[i]-lp-q*bp;bp+=f[i]*hp;y[i]=bp
 return y
def mix(*parts):
 n=max(int(R*at)+len(x) for at,x in parts);o=np.zeros(n)
 for at,x in parts:i=int(R*at);o[i:i+len(x)]+=x
 return o
def echo(x,gap=.13,fb=.4,n=4):return mix(*[(i*gap,x*fb**i) for i in range(n)])
def save(name,x,peak=.8):
 x=np.tanh(x/np.abs(x).max()*1.25)/np.tanh(1.25)*peak
 with wave.open(f'assets/{name}.wav','wb') as w:w.setparams((1,2,R,0,'NONE',''));w.writeframes((x*32767).astype('<i2').tobytes())
note=lambda n:440*2**((n-69)/12)
def pluck(n,d=.3,k=6,shape='pulse',duty=.25):return osc(note(n),d,shape,duty)*env(d,.002,k)+.35*osc(note(n+12),d)*env(d,.002,k*1.3)
up=lambda a,b:lambda u:a*(b/a)**u
if '--music' not in sys.argv:
 save('jump',osc(up(300,900),.17,'tri')*env(.17,.003,3)+.25*osc(up(600,1800),.17)*env(.17,.003,5)+.12*noise(.17,2000,8000)*env(.17,.002,14),.62)
 save('wall',osc(up(420,1150),.15,'tri')*env(.15,.002,3.500)+.4*noise(.15,900,5000)*env(.15,.001,16),.62)
 save('land',osc(up(170,60),.13)*env(.13,.002,5)+.35*noise(.13,300,2600)*env(.13,.001,12),.5)
 save('dash',sweepnoise(.3,700,5200)*env(.3,.012,4)*1.2+.45*osc(up(260,1300),.3,'saw')*env(.3,.01,7),.72)
 save('slam',osc(up(1500,240),.24,'tri')*env(.24,.01,2)*.7+.4*sweepnoise(.24,5000,900)*env(.24,.02,2),.55)
 save('boom',osc(up(150,34),.5)*env(.5,.002,5)*1.4+.7*noise(.5,60,1500)*env(.5,.001,9)+.3*noise(.5,2000,9000)*env(.5,.001,26),.92)
 save('coin',mix((0,pluck(83,.09,4)),(.06,pluck(88,.24,5))),.5)
 save('star',mix(*[(i*.055,pluck(n,.3,5)) for i,n in enumerate((76,80,83,88,92))]),.6)
 save('golden',echo(mix(*[(i*.09,pluck(n,.5,4)+.6*pluck(n-12,.5,4,'tri')) for i,n in enumerate((72,76,79,84,88,91,96))]),.17,.35),.72)
 save('box',mix((0,pluck(79,.08,4)),(.05,pluck(84,.08,4)),(.1,pluck(88,.2,5))),.55)
 save('stomp',mix((0,osc(up(520,130),.16,'pulse')*env(.16,.002,4)*.6+osc(up(230,70),.16)*env(.16,.002,4)+.4*noise(.16,800,7000)*env(.16,.001,18)),(.05,osc(up(400,950),.13,'tri')*env(.13,.004,4)*.8)),.75)
 save('smash',noise(.32,300,9000)*env(.32,.001,9)+osc(up(300,48),.32,'saw')*env(.32,.001,7)*.8+.5*osc(up(1900,300),.32,'pulse')*env(.32,.001,15),.85)
 save('crate',mix(*[(q,noise(.07,*b)*env(.07,.001,7)) for q,b in((0,(400,3500)),(.028,(900,6000)),(.061,(500,4000)),(.1,(1400,8000)))],(0,osc(up(210,90),.12,'tri')*env(.12,.001,5))),.7)
 save('spring',osc(lambda u:260+900*u+130*np.sin(u*55)*(1-u),.36,'tri')*env(.36,.003,3)+.3*osc(up(520,2100),.36,'pulse')*env(.36,.003,6),.7)
 save('orb',echo(osc(up(700,1900),.2)*env(.2,.004,3)+.4*osc(up(1400,3800),.2)*env(.2,.004,5),.07,.45,3),.55)
 save('flag',mix(*[(i*.08,pluck(n,.45,4)+.5*pluck(n-12,.45,4,'tri')) for i,n in enumerate((67,72,76,79,84))]),.72)
 save('hit',osc(up(480,60),.42,'pulse',.4)*env(.42,.002,4)+.6*noise(.42,200,5000)*env(.42,.001,9)+.5*osc(up(120,40),.42)*env(.42,.002,5),.85)
 save('respawn',echo(osc(up(300,1100),.22,'tri')*env(.22,.05,3),.08,.4,3),.5)
 save('near',sweepnoise(.26,900,6500,.25)*np.hanning(int(R*.26))+.18*osc(up(900,1700),.26)*np.hanning(int(R*.26)),.6)
 save('crack',mix(*[(q,noise(.035,1200,9000)*env(.035,.0005,6)) for q in(0,.03,.075,.13,.19)]),.55)
 save('warn',mix((0,osc(880,.07,'pulse')*env(.07,.002,2)),(.09,osc(880,.07,'pulse')*env(.07,.002,2))),.42)
 save('laser',osc(lambda u:1250+90*np.sign(np.sin(u*60)),.16,'pulse',.3)*env(.16,.002,2),.34)
 save('ready',echo(mix(*[(i*.06,pluck(n,.32,4,'saw')) for i,n in enumerate((72,79,84,91))]),.12,.4),.62)
 save('rush',mix((0,sweepnoise(.55,400,7000)*np.linspace(0,1,int(R*.55))**1.5),(.42,osc(up(180,38),.6)*env(.6,.002,4)*1.6),(.42,noise(.5,400,9000)*env(.5,.001,8)*.8),*[(.42+i*.05,pluck(n,.6,3,'saw')*.8) for i,n in enumerate((60,67,72,76,79,84))]),.95)
 save('rushend',osc(up(900,150),.45,'saw')*env(.45,.01,3),.4)
 save('tier',mix(*[(i*.045,pluck(n,.26,4)) for i,n in enumerate((79,84,88))]),.6)
 save('finish',echo(mix(*[(q,(pluck(n,.7,3)+pluck(n-12,.7,3,'tri')+.5*pluck(n+4,.7,3))) for q,n in((0,72),(.12,72),(.24,72),(.36,79),(.6,76),(.74,84))]),.2,.3,3),.8)
 save('move',pluck(81,.06,4),.3);save('select',mix((0,pluck(79,.07,4)),(.05,pluck(86,.18,4))),.45);save('back',mix((0,pluck(79,.07,4)),(.05,pluck(72,.16,4))),.4);save('deny',mix((0,pluck(55,.09,3)),(.09,pluck(52,.16,3))),.45)
 save('splash',noise(.4,200,4500)*env(.4,.01,5)+osc(up(120,500),.4,'tri')*env(.4,.01,5)*.7,.7)
 save('deflect',osc(up(1900,2600),.2)*env(.2,.001,6)+.6*osc(3170,.2)*env(.2,.001,9)+.4*noise(.2,3000,9000)*env(.2,.001,20),.6)
 save('bosshit',mix((0,osc(up(320,40),.6,'saw')*env(.6,.001,5)),(0,noise(.5,200,9000)*env(.5,.001,8)),(.04,osc(up(1500,200),.4,'pulse')*env(.4,.001,7)*.7)),.95)
 save('bossdie',mix(*[(q,noise(.5,80,6000)*env(.5,.001,6)+osc(up(200,30),.5)*env(.5,.001,5)*1.4) for q in(0,.22,.4,.62,.78,1.05)]),.95)
 save('alarm',mix(*[(i*.36,osc(lambda u:520+260*(u>.5),.34,'pulse')*env(.34,.01,.6)) for i in range(3)]),.5)
 save('shot',osc(up(900,300),.16,'pulse')*env(.16,.002,4),.4)
 # Narrator remixes
 def clip(n,a=0,b=9):
  w=wave.open(f'assets/voice/{n}.wav');x=np.frombuffer(w.readframes(-1),'<i2')/32768.;x=x[int(a*R):int(b*R)].copy();k=min(220,len(x)//3);x[:k]*=np.linspace(0,1,k);x[-k:]*=np.linspace(1,0,k);return x/np.abs(x).max()
 def pitch(x,s):n=2**(s/12);return np.interp(np.arange(0,len(x)-1,n),np.arange(len(x)),x)
 def chop(x,cut,gap,n):return [(i*gap,x[:int(cut*R)]*np.minimum(1,np.linspace(6,0,int(cut*R)))) for i in range(n)]
 # Gain in dB comes after the peak is set, so a dense remix is not louder than his plain voice.
 say=lambda n,x,db=0:save('voice/'+n,x,.9*10**(db/20))
 nice,love,whoa,upp,coins,clean,lets,spring=clip('nice',0,.32),clip('love'),clip('whoa'),clip('up'),clip('coins'),clip('clean'),clip('start',.775),clip('spring')
 say('nice2',mix(*chop(nice,.085,.1,3),(.3,echo(nice,.15,.35,3))))
 say('nice3',mix((0,nice),(.24,pitch(nice,3)),(.44,pitch(nice,5)),(.62,echo(pitch(nice,7),.12,.45,5))),-1)
 say('love2',mix(*chop(love,.09,.115,1),(.115,echo(love,.16,.22,2))),-1)
 say('whoa2',mix((0,whoa),(.2,pitch(whoa,2)),(.38,echo(pitch(whoa,4.500),.13,.42,4))),-3.5)
 say('up2',mix(*chop(upp,.1,.13,1),(.13,pitch(upp,1))),-3)
 say('move',lets,-2);say('move2',mix((0,whoa),(.25,echo(pitch(lets,1),.16,.2,2))),-2)
 say('ouch',mix((0,pitch(whoa,-2)),(.29,pitch(whoa,-5)*.8)),-4);say('ouch2',pitch(whoa,-3),-5)
 say('clean2',echo(clean,.22,.16,2),-1);say('coins2',mix(*chop(coins,.12,.13,2),(.26,coins)),-1.5)
 say('spring2',mix((0,spring),(len(spring)/R+.1,whoa)),-2)
 say('finale',mix((0,whoa),(.24,nice),(.52,pitch(love,2)),(.78,echo(pitch(nice,5),.14,.45,5))),-2)
if len(sys.argv)>2 and sys.argv[1]=='--music':
 src=pathlib.Path(sys.argv[2])
 for out,key,gain in(('title','Title Screen',-3.500),('select','Stage Select',1.500),('cloud','Level 1',-4.600),('jungle','Level 2',-4.800),('prod','Level 3',-4.600),('ending','Ending',.8)):
  f=next(f for f in sorted(src.rglob('*Junkala*')) if key in f.name and f.suffix in('.wav','.ogg'))
  subprocess.run(['ffmpeg','-loglevel','error','-y','-i',f,'-af',f'volume={gain}dB,alimiter=limit=0.95:level=0','-ar','44100','-c:a','libvorbis','-q:a','4','-map_metadata','-1',f'assets/{out}.ogg'],check=True)
