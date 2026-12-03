# Build 12: Evolve no longer lifts skipped levels; they stay for sale at their old price
# and are owed before the next Evolve. Re-solves the Evolve prices and the War Machine
# multiplier for the same targets. Usage: python3 retune12.py [foundry scale]
import sys, math
F=float(sys.argv[1]) if len(sys.argv)>1 else 1.0
sys.argv=['x','meas.json']
import econ2 as E
TARGET=[5,30,90,240,600]
G=[1.18,1.18,1.18,1.16,1.06]
B11=dict(mult=[0.28,1.6,4.0,4.0,1.37],evolve=[120,8900,404000,1210000])
SD=[1.11,1.11,1.11,1.11,1.06]   # Speed and Damage growth in build 12 (1.08 before)
def mk(p,sd=None):
    e=E.Eco(G,G,list(p['mult']),list(p['evolve']),foundry=F)
    e.g[2]=e.g[3]=list(sd or SD)
    return e
def run12(e):
    lv=[0,0,0,0]; arms=1; out=[]
    for form in range(5):
        t=0; floor=E.CAP[form-1] if form else 0; capf=E.CAP[form]
        target=floor*4+math.ceil((capf-floor)*4*0.8) if form<4 else capf*4
        while sum(lv)<target:
            c,i=min((e.cost(i,lv[i]),i) for i in range(4) if lv[i]<capf)
            if 0<form<3 and arms==form+1 and E.ARMS[form]<c*6:
                t+=E.ARMS[form]/e.income(form,lv); arms+=1; continue
            t+=c/e.income(form,lv); lv[i]+=1
        if form==0: arms=max(arms,2)
        if 0<form<3 and arms==form+1:
            t+=E.ARMS[form]/e.income(form,lv); arms+=1
        if form<4: t+=e.evolve[form]/e.income(form,lv)
        out.append(t)
    return out
def bis(setter, lo, hi, form, p):
    for _ in range(60):
        m=(lo+hi)/2; setter(m)
        if run12(mk(p))[form]>TARGET[form]: hi=m
        else: lo=m
    return (lo+hi)/2
if __name__=='__main__':
    print('foundry',F)
    print('build 11 rule, build 11 prices:',[round(x,1) for x in E.times(mk(B11,[1.08]*5))])
    print('build 12 rule, build 11 prices:',[round(x,1) for x in run12(mk(B11,[1.08]*5))])
    p=dict(mult=list(B11['mult']),evolve=list(B11['evolve']))
    for f in (1,2,3):
        def se(v,f=f): p['evolve'][f]=v
        v=bis(se,0,5e7,f,p); p['evolve'][f]=int(round(v,-2 if f<3 else -4))
    # Humanoid: Evolve held above the Quadruped's; Capacity and Range growth takes up the rest.
    p['evolve'][3]=500000
    def sg(v): G[3]=v
    G[3]=round(bis(sg,1.02,1.18,3,p),3); print('capacity/range growth',G)
    def sm(v): p['mult'][4]=v
    p['mult'][4]=round(bis(sm,0.05,4,4,p),2)
    e=mk(p)
    for t,n in enumerate(['Capacity','Range','Speed','Damage']): print(f'{n:9s}',[e.cost(t,l) for l in (0,9,24,44,59,79)])
    print(p); print('build 12 rule, new prices:   ',[round(x,1) for x in run12(mk(p))])
