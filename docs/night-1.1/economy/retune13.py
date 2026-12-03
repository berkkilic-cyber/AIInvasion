# Build 12, second pass: multipliers add (x1 unboosted, x4 with Double Scrap and the top
# of the ad ladder). Targets, unboosted, to REACH the final form: 16 h in all.
# Usage: python3 retune13.py
import sys, math
_a=sys.argv[1:]
sys.argv=['x','1.5']
import retune12 as R
sys.argv=['x']+_a
E=R.E
TARGET=[5,45,195,715,1200]            # minutes per form, unboosted; the first four sum to 16 h
R.TARGET=TARGET
R.G[3]=float(sys.argv[1]) if len(sys.argv)>1 else 1.131
R.G[4]=float(sys.argv[2]) if len(sys.argv)>2 else 1.06
p=dict(mult=[0.28,1.6,4.0,4.0,1.5],evolve=[120,7500,324500,1420000])
before=R.run12(R.mk(p))
def bis(setter, lo, hi, form):
    for _ in range(60):
        m=(lo+hi)/2; setter(m)
        if R.run12(R.mk(p))[form]>TARGET[form]: hi=m
        else: lo=m
    return (lo+hi)/2
# Hacked Vacuum, Quadruped: upgrades and Evolve scaled together, then Evolve finishes the job.
for f,k in ((1,1.4),(2,2.0)):
    p['mult'][f]=round(p['mult'][f]*k,2); p['evolve'][f]=int(p['evolve'][f]*k)
    def se(v,f=f): p['evolve'][f]=v
    v=bis(se,0,5e8,f); p['evolve'][f]=int(round(v,-2 if f==1 else -3))
# Humanoid: the Evolve price is the owner's (1,420,000); the upgrades carry the rest.
def sm3(v): p['mult'][3]=v
p['mult'][3]=round(bis(sm3,0.5,200,3),2)
def sm4(v): p['mult'][4]=v
p['mult'][4]=round(bis(sm4,0.05,200,4),2)
after=R.run12(R.mk(p))
if __name__=='__main__':
    print('growth',R.G,R.SD); print(p)
    e=R.mk(p)
    for t,n in enumerate(['Capacity','Range','Speed','Damage']): print(f'{n:9s}',[e.cost(t,l) for l in (0,9,24,44,59,79)])
    for n,b,a in zip(E.NAMES,before,after):
        print(f'{n:14s} before {b:7.1f} min  after x1 {a:7.1f} min ({a/60:5.2f} h)   x4 {a/4:6.1f} min   x3 {a/3:6.1f} min')
    print('to reach the final form: x1 %.1f h, x3 %.1f h, x4 %.1f h; to max it: x1 %.1f h, x4 %.1f h'%(sum(after[:4])/60,sum(after[:4])/180,sum(after[:4])/240,sum(after)/60,sum(after)/240))
