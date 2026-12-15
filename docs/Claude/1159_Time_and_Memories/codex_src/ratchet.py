"""Original short brass ratchet and locking pawl samples. Run at repo root."""
from pathlib import Path
import wave,struct,math,random
rng=random.Random(1159)
for key,base,dur in [('time_pawl',830,.069),('time_stop',490,.23),('time_notch',1100,.052)]:
 samples=[]
 for i in range(int(44100*dur)):
  t=i/44100
  y=0
  for off,g in ((0,1),(.009,.48),(.029,.27 if key=='time_stop' else 0)):
   u=t-off
   if u<0:continue
   k=1.8 if key=='time_stop' else 1
   y+=g*(.48*rng.uniform(-1,1)*math.exp(-770*u)+sum(v*math.sin(2*math.pi*base*m*u)*math.exp(-q*u/k) for m,v,q in [(1,.21,118),(2.32,.14,89),(4.43,.065,180),(.34,.24,175)]))
  samples.append(int(32760*math.tanh(y)*min(1,(dur-t)*180)))
 with wave.open('Game/Assets/Resources/Audio/Sfx/'+key+'.wav','wb') as f:
  f.setparams((1,2,44100,0,'NONE','NONE'));f.writeframes(struct.pack('<%dh'%len(samples),*samples))
