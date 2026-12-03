import math, json, sys
CAP=[10,25,45,60,80]; BASE=[7,9,4,6]; FSPEED=[1,1,1,.75,.6]
ARMS=[120,1200,15000]
VALUE=[1,8,120,240]
def leap(l): return 1+0.5*(l//10)
def capacity(l): return round((8+l)*leap(l))
def speed(l,f): return (4+0.1*l)*FSPEED[f]
# Bot gather rates, scrap per minute while gathering: {form: {room: [[level, rate], ...]}}
MEAS=json.load(open(sys.argv[1])) if len(sys.argv)>1 else {}
SKILL=0.6       # an average player gathers at this share of the bot's rate (bot: perfect route, never hurt)
DIST={'near':12,'hall':38,'hangar':30,'foundry':62}   # metres dock -> room
OVER={'near':3,'hall':5,'hangar':8,'foundry':12}      # seconds per trip lost at the dock and doors
ROOMS={0:['near'],1:['hall'],2:['hangar'],3:['hangar','foundry'],4:['hangar','foundry']}
def rate(form, room, lvl, scale=1.0):
    pts=MEAS[str(form)][room]
    (l0,r0),(l1,r1)=pts[0],pts[-1]
    if l1==l0: r=r0
    else: r=r0+(r1-r0)*(lvl-l0)/(l1-l0)
    r=max(r, min(r0,r1)*0.5)
    return r*scale
class Eco:
    def __init__(s, capg, rngg, mult, evolve, foundry=1.0, rank4=True):
        s.g=[capg,rngg,[1.08]*5,[1.08]*5]; s.mult=mult; s.evolve=evolve; s.foundry=foundry; s.rank4=rank4
    def cost(s,t,level):
        band=0
        while band<4 and level>=CAP[band]: band+=1
        f=1.0; frm=0
        for b in range(band+1):
            upto=min(level,CAP[b]); f*=s.g[t][b]**(upto-frm); frm=upto
        return round(BASE[t]*f*s.mult[band])
    def income(s, form, lv, where=None):
        avg=sum(lv)/4; cap=capacity(lv[0]); sp=speed(lv[2],form)
        best=0
        for room in ROOMS[form]:
            if where and room!=where: continue
            if room=='foundry' and not s.rank4: continue
            val=VALUE[2] if room=='hangar' else VALUE[min(form,3)]
            tank=cap*val
            g=rate(form,room,avg, s.foundry if room=='foundry' else 1.0)*SKILL
            t=tank/g*60 + 2*DIST[room]/sp + OVER[room]
            best=max(best, tank/t*60)
        return best
def run(e):
    lv=[0,0,0,0]; arms=1; out=[]
    for form in range(5):
        t=0; spent=0; floor=CAP[form-1] if form else 0; capf=CAP[form]
        need=math.ceil((capf-floor)*4*0.8); done=0
        lv=[max(x,floor) for x in lv]
        target = need if form<4 else (capf-floor)*4
        i0=e.income(form,lv)
        while done<target:
            c,t_=min((e.cost(t_,lv[t_]),t_) for t_ in range(4) if lv[t_]<capf)
            if 0<form<3 and arms==form+1 and ARMS[form]<c*6:
                t+=ARMS[form]/e.income(form,lv); spent+=ARMS[form]; arms+=1; continue
            t+=c/e.income(form,lv); spent+=c; lv[t_]+=1; done+=1
        if form==0: arms=max(arms,2)
        if 0<form<3 and arms==form+1:
            t+=ARMS[form]/e.income(form,lv); spent+=ARMS[form]; arms+=1
        i1=e.income(form,lv)
        if form<4:
            t+=e.evolve[form]/i1; spent+=e.evolve[form]
        out.append((form,spent,i0,i1,t,list(lv)))
    return out
NAMES=["Vacuum Unit","Hacked Vacuum","Quadruped","Humanoid","War Machine"]
def show(title,e):
    print(title)
    for form,spent,i0,i1,t,lv in run(e):
        print(f"  {NAMES[form]:14s} spend {spent:>12,}  income/min {i0:>8,.0f} -> {i1:>8,.0f}  time {t:7.1f} min ({t/60:5.2f} h)  levels {lv}")
def times(e): return [r[4] for r in run(e)]
