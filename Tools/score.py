import numpy as np, soundfile as sf
from pathlib import Path
out=Path("Assets/Resources/Voices")
sr=24000
rng=np.random.default_rng(67)
mel='01234321213210002343432102131000'
def pitch(n):return [261.626,293.665,329.628,391.995,440][n%5]*2**(n//5)
def hit(at,n,kind,vol,d=1):
 t=np.arange(int(d*sr))/sr
 r=rng.normal(size=len(t))
 a=t*pitch(n)*2*np.pi
 s=np.sin
 if kind=='harp': w=(s(a)+.34*s(a*2.002)+.13*s(a*3.01)+.08*s(a*5.01))*np.exp(-3*t)
 if kind=='reed':
  u=a+.09*s(32*t)+.19*np.exp(-t*35)
  w=(s(u)+.2*s(2*u)+.06*s(3*u)+r*.025)*np.minimum(t*12,1)*np.exp(-.75*t)
 if kind=='wire':w=(s(a)+.37*s(a*2)+.32*s(a*3.004)+.11*s(a*6))*np.exp(-6*t)
 if kind=='strings': w=(s(a)+s(a*1.004)+.3*s(2*a))*.5*np.sin(np.pi*t/d)**.8
 if kind=='bell': w=(s(a)+.42*s(a*2.72)*np.exp(-3*t)+.2*s(a*4.1))*np.exp(-1.9*t)
 if kind=='drum':
  u=2*np.pi*((64+n*5)*t+2.6*(1-np.exp(-32*t)))
  w=(s(u)+.34*s(u*1.54)+.18*s(2.02*u))*np.exp(-8*t)+r*.3*np.exp(-60*t)
 if kind=='bad':w=(s(a)+s(a*1.077))*.6*np.exp(-6*t)
 if kind=='air':w=np.convolve(r,np.ones(22)/7,'same')*np.sin(t*np.pi/d)**2
 w*=np.clip(t*260,0,1)*np.clip((d-t)*14,0,1)*vol
 np.add.at(b,(np.arange(len(w))+round(at*sr))%len(b),w)
def save(i):
 z=np.array([b.copy(),b.copy()])
 for j in range(1,14):
  for k in range(2):z[k]+=np.roll(b,int(sr*(.047*j+.008*k*j**.4)))*(.26*.80**j)
 sf.write(str(out/f's{i}.ogg'),z.T,sr)
for layer in range(6):
 b=np.zeros(sr*(16 if layer==5 else 24))
 for j in range(32):
  t=j*.75
  root=[0,-1,-2,-3,-1,0,-2,0][j//4]
  if layer==0:
   if j%4==0:hit(t,root-5,'harp',.145,3);hit(t,root-5,'strings',.05,3)
   hit(t,root+[0,2,3,2][j%4],'harp',.094,2)
   if j%4!=3:hit(t+.375,root+5,'harp',.045,1.35)
  if layer==1 and j%8!=7:hit(t,int(mel[j])+5,'reed',.079,1.32 if j%8==6 else .71)
  if layer==2:
   if j%4!=1:hit(t,0,'drum',.143 if j%4==0 else .093)
   if j%4==3:hit(t+.375,7,'drum',.078)
  if layer==3:
   if j%4==0:hit(t,root,'strings',.074,3.1);hit(t,root+3,'strings',.06,3.1)
   hit(t+.375,root+[3,5,7,5][j%4],'wire',.073)
  if layer==4 and j%4==0:hit(t,int(mel[j])+10,'bell',.05,2.8)
  if layer==5:
   t=j*.5
   hit(t,0 if j%2==0 else 5,'drum',.39 if j%4==0 else .23)
   if j%4 in (1,3):hit(t+.25,8,'drum',.19)
   if j%8==7:hit(t+.375,6,'drum',.16)
   for k in range(4):hit(t+k*.125,root-5+[0,3,5,3][k],'wire',.13,.48)
   if j%2==0:hit(t,int(mel[j]),'reed',.118,.96);hit(t,root-5,'strings',.14,1)
 if layer==0:
  for j in range(6):hit(j*4,0,'air',.008,8)
 save(layer)
for i in range(10):
 b=np.zeros(sr)
 if i<5:hit(0,i+5,'reed',.24,.69);hit(0,i+5,'wire',.10,.54)
 if i==5:hit(0,6,'bad',.21,.41)
 if i==6:hit(0,2,'drum',.34);hit(0,0,'air',.24,.23)
 if i==7:
  for j in range(5):hit(j*.105,j+5,'bell',.13,.53)
 if i==8:hit(0,0,'air',.19,.21)
 if i==9:hit(0,8,'bell',.19,.85)
 save(6+i)
