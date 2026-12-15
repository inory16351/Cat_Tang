"""Bake a separate default outfit from the weight-corrected Unity mesh (numpy).
Keeps the original mesh, skeleton, skin weights, index order and UVs for mirror scenes.
"""
from pathlib import Path
import numpy as np
import re

folder=Path(__file__).resolve().parents[2]/'Game/Assets/Art/Characters/CatHero'
src=(folder/'CatHero_FixedWeights.asset').read_text(encoding='utf-8')
count=int(re.search(r'm_VertexCount: (\d+)',src)[1])
block=re.search(r'_typelessdata: ([0-9a-fA-F]+)',src)
data=bytearray.fromhex(block[1])
assert len(data)==count*80 and 'offset: 24' in src
stream=np.frombuffer(data,dtype='<f4',count=count*10).reshape(-1,10)
positions=stream[:,:3].astype(float)
assert np.allclose(positions.max(0),[.385,.981,.329],atol=.002)

def ramp(lo,hi,v):
    t=np.clip((v-lo)/(hi-lo),0,1)
    return t*t*(3-2*t)

def shape(p):
    x,y,z=p.T
    a=abs(x+.014)
    # Smooth falloffs keep duplicated UV seams coincident on both sides.
    ear=ramp(.77,.938,y)*ramp(.083,.173,a)*(1-ramp(.088,.173,abs(z)))
    brim=ramp(.62,.712,y)*(1-ramp(.765,.82,y))
    curl=brim*ramp(.215,.38,a)
    front=brim*ramp(.175,.324,z)
    scarf=ramp(.405,.525,y)*(1-ramp(.564,.615,y))*ramp(.162,.29,x)*ramp(.02,.106,-z)
    return np.stack((x+(x+.014)*.24*ear+.091*scarf,
                     y+.071*ear+.043*curl+.037*front+.026*scarf,
                     z-.054*front-.105*scarf),axis=1)

def unit(v):
    return v/np.maximum(1e-10,np.linalg.norm(v,axis=1,keepdims=True))
new=shape(positions)
jac=np.stack([(shape(positions+d)-shape(positions-d))/.00002 for d in np.eye(3)*.00001],axis=2)
assert np.linalg.det(jac).min()>0
stream[:,:3]=new
stream[:,3:6]=unit(np.einsum('nji,nj->ni',np.linalg.inv(jac),stream[:,3:6]))
stream[:,6:9]=unit(np.einsum('nij,nj->ni',jac,stream[:,6:9]))
assert np.isfinite(stream).all()
dst=src[:block.start(1)]+data.hex()+src[block.end(1):]
dst=dst.replace('m_Name: CatHero_FixedWeights','m_Name: CatHero_Sheriff')
for label,values in [('Center',(new.max(0)+new.min(0))/2),('Extent',(new.max(0)-new.min(0))/2+.0001)]:
    text=', '.join(f'{k}: {v:.9g}' for k,v in zip('xyz',values))
    dst=re.sub('m_'+label+r': \{[^}]+\}','m_'+label+': {'+text+'}',dst)
(folder/'CatHero_Sheriff.asset').write_text(dst,encoding='utf-8',newline='\n')
print('Sheriff:',np.count_nonzero(np.linalg.norm(new-positions,axis=1)>1e-6),'reshaped vertices.',new.min(0),new.max(0))