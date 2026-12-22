#!/usr/bin/env python3
"""Makes itch/Bun-Run-Trailer.mp4, or with --short and 1 bar itch/Bun-Run-X.mp4, from a picture and the list of its sounds: tools/trailer.py PICTURE.mp4 SOUNDS.txt OUTPUT.mp4 [BARS]
BARS is how long the music stays muffled at the start, 2 by default.
The game draws both. Build it with -p:Record=true, then run (on a private virtual display if you like):
  BunRun --trailer SOUNDS.txt [--short] | ffmpeg -f rawvideo -pix_fmt rgba -s 1920x1080 -r 60 -i - -vf vflip -crf 14 PICTURE.mp4
Needs FFmpeg and NumPy."""
import subprocess,sys,pathlib,wave,numpy as np
picture,sounds,out=sys.argv[1:4];quiet=float(sys.argv[4]) if len(sys.argv)>4 else 2;A=pathlib.Path(__file__).resolve().parent.parent/'assets';R=44100;BAR=240/154
def load(f):return np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',str(f),'-ac','2','-ar',str(R),'-f','f32le','-'],capture_output=True,check=True).stdout,np.float32).reshape(-1,2).copy()
cues=[(float(a),b,*map(float,c)) for a,b,*c in(l.split() for l in open(sounds))];end=next(c[0] for c in cues if c[1]=='END');n=int(end*R)
fx=np.zeros((n+R*3,2),np.float32);talk=np.zeros_like(fx);duck=np.ones(n+R*3,np.float32);cache={}
for t,name,vol,pitch,pan in cues:
    if name=='END' or vol<=0:continue
    a=cache.setdefault(name,load(A/f'{name}.wav'));i=int(t*R)
    if pitch!=1:x=np.arange(0,len(a)-1,pitch);a=np.stack([np.interp(x,np.arange(len(a)),a[:,c]) for c in(0,1)],1)
    if name.startswith('voice/'):talk[i:i+len(a)]+=a;duck[max(0,i-R//20):i+len(a)+R//10]=0
    else:fx[i:i+len(a)]+=a*vol*np.array([min(1,2-2*pan),min(1,2*pan)])
k=int(R*.05);duck=np.convolve(duck,np.ones(k)/k,'same')[:,None]
music=load(A/'rush.ogg')[:n];music=np.pad(music,((0,n+R*3-len(music)),(0,0)))
# Muffled until the logo lands, then wide open.
F=np.fft.rfft(music[:int(quiet*BAR*R)+R],axis=0);h=np.fft.rfftfreq(int(quiet*BAR*R)+R,1/R);soft=np.fft.irfft(F/(1+(h/420)**4)[:,None],int(quiet*BAR*R)+R,axis=0);d=int(quiet*BAR*R);music[:d]=soft[:d]*1.15
mix=music*(.34+.24*duck)+fx*(.34+.18*duck)+talk*1.15;mix=mix[:n]
f=int(.9*R);mix[-f:]*=np.linspace(1,0,f)[:,None]**1.5;mix=np.tanh(mix*.95)
tmp=pathlib.Path(out).with_suffix('.wav')
with wave.open(str(tmp),'wb') as w:w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((np.clip(mix,-1,1)*32000).astype('<i2').tobytes())
subprocess.run(['ffmpeg','-v','error','-y','-i',picture,'-i',tmp,'-map','0:v','-map','1:a','-c:v','libx264','-preset','slow','-crf','20','-maxrate','11M','-bufsize','22M','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-af','loudnorm=I=-14:TP=-1.2:LRA=9','-ar','48000','-c:a','aac','-b:a','256k','-movflags','+faststart',out],check=True);tmp.unlink()
