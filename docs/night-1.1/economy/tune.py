import sys, json
sys.argv=[sys.argv[0],'meas.json']
exec(open('econ2.py').read())
TARGET=[5,30,90,240,600]
OLD=dict(capg=[1.18]*5,rngg=[1.18]*5,mult=[1,1.6,4,4,4],evolve=[430,7600,90000,5000000])
def mk(p,**k): return Eco(list(p['capg']),list(p['rngg']),list(p['mult']),list(p['evolve']),**k)
def solve(p, foundry=1.0, g4=1.06):
    p=json.loads(json.dumps(p))
    def bis(setter, lo, hi, form, target, n=50):
        for _ in range(n):
            m=(lo+hi)/2; setter(m)
            if times(mk(p,foundry=foundry))[form]>target: hi=m
            else: lo=m
        return (lo+hi)/2
    # Vacuum: upgrades and Evolve scaled together
    def s0(k): p['mult'][0]=k; p['evolve'][0]=430*k
    k=bis(s0,0.02,1.0,0,TARGET[0]); k=round(k,2); p['mult'][0]=k; p['evolve'][0]=int(round(430*k,-1))
    # Hacked Vacuum, Quadruped: Evolve price only
    for f in (1,2):
        def se(e,f=f): p['evolve'][f]=e
        e=bis(se,0,5e7,f,TARGET[f]); p['evolve'][f]=int(round(e,-2))
    # Humanoid: growth so the upgrades take 65% of the time, Evolve the rest
    def sg(g): p['capg'][3]=p['rngg'][3]=g
    ev=p['evolve'][3]; p['evolve'][3]=0
    g=bis(sg,1.02,1.18,3,TARGET[3]*0.65); sg(round(g,3))
    def se3(e): p['evolve'][3]=e
    e=bis(se3,0,5e7,3,TARGET[3]); p['evolve'][3]=int(round(e,-4))
    # War Machine: gentle growth, then the form multiplier
    p['capg'][4]=p['rngg'][4]=g4
    def sm(m): p['mult'][4]=m
    m=bis(sm,0.05,4.0,4,TARGET[4]); p['mult'][4]=round(m,2)
    return p
if __name__=='__main__':
    f=float(sys.argv[2]) if len(sys.argv)>2 else 1.0
    show('1.0 (no Foundry)',mk(OLD,rank4=False)); show('before',mk(OLD)); 
    p=solve(OLD,f); print(p); show('after',mk(p,foundry=f))
