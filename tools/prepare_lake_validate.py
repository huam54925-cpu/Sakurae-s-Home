"""Validate Source/Lake/Shore.bin against the playable areas in RoomFloor.
The ray test samples actual triangles on a 2 cm grid, independent of Unity.
"""
from pathlib import Path
import struct
import numpy as np

batches={}
with (Path(__file__).resolve().parents[1]/"Source/Lake/Shore.bin").open('rb') as f:
    for k in range(struct.unpack('<I',f.read(4))[0]):
        name=f.read(f.read(1)[0]).decode('ascii')
        nv,ni=struct.unpack('<II',f.read(8))
        v=np.fromfile(f,dtype=[("xyz","<f4",3),("normal","<f4",3),("color","u1",4)],count=nv)
        t=np.fromfile(f,dtype='<u2',count=ni).reshape(-1,3)
        p=v['xyz']
        assert t.max()<nv and nv<65536
        assert np.isfinite(p).all() and np.isfinite(v['normal']).all()
        assert np.all(np.linalg.norm(v['normal'],axis=1)>.99)
        batches[name]=(p,t,v)
    assert not f.read(1)
assert set(batches)=={'Pier','Porch','Orchard','Slope','Lake','Sky','Hills','Ducklings'}
for key in ('Porch','Orchard','Slope','Pier'):
    p,t,c=batches[key]
    x,y,z=p.T
    obstacles=(((abs(x)<2.84)&(abs(z)<1.92))|((abs(x)<.74)&(z>-6.90)&(z<0)))&(y>.013)&(y<1.9)
    assert not obstacles.any(), (key,p[obstacles][:4])

p,t,c=batches['Pier']
X=np.arange(-2.64,2.65,.02)
Z=np.arange(-6.70,1.73,.02)
x,z=np.meshgrid(X,Z)
y=np.full_like(x,-10.0)
test=(z>=-1.701)|(np.abs(x)<=.541)
parts=p[t]
for tri in parts[(parts[:,:,1].max(1)>-.05)&(parts[:,:,1].min(1)<.1)]:
    x0,z0=np.maximum([0,0],np.floor((tri[:,[0,2]].min(0)-[X[0],Z[0]])/.02).astype(int))
    x1,z1=np.minimum([len(X),len(Z)],np.ceil((tri[:,[0,2]].max(0)-[X[0],Z[0]])/.02).astype(int)+1)
    if x0>=x1 or z0>=z1:continue
    a,b,c=tri
    (u1,v1),(u2,v2)=((b-a)[[0,2]], (c-a)[[0,2]])
    denom=u1*v2-u2*v1
    if abs(denom)<1e-8:continue
    dx=x[z0:z1,x0:x1]-a[0]
    dz=z[z0:z1,x0:x1]-a[2]
    beta=(dx*v2-dz*u2)/denom
    gamma=(-dx*v1+dz*u1)/denom
    hit=(beta>=-1e-6)&(gamma>=-1e-6)&(beta+gamma<=1+1e-6)
    j=y[z0:z1,x0:x1]
    j[hit]=np.maximum(j[hit],a[1]+(b[1]-a[1])*beta[hit]+(c[1]-a[1])*gamma[hit])
assert np.max(np.abs(y[test]))<.01
print('LAKE PASS',sum(len(t) for p,t,v in batches.values()),'triangles',test.sum(),'supported floor cells', 
      np.round(1000*y[test].min()),'to',np.round(1000*y[test].max()),'mm')

