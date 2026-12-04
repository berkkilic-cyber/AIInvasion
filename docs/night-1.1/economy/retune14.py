# Build 12, third pass: prices scaled from the two scripted games (run-boosted-b12.log,
# run-unboosted-b12.log) instead of from the model. Time in a form is proportional to its
# prices (the gather rate depends on levels, not on prices), so a form that took the bot
# T minutes takes k*T after its prices are multiplied by k.
# Usage: python3 retune14.py [multipliers] [evolve costs]     prints the old and the new price tables
import math, sys

BASE = [7.0, 9.0, 4.0, 6.0]                 # Capacity, Range, Speed, Damage
CAPS = [10, 25, 45, 60, 80]
NAMES = ['Vacuum Unit', 'Hacked Vacuum', 'Quadruped', 'Humanoid', 'War Machine']

def cost(e, t, level):
    band = 0
    while band < len(CAPS) - 1 and level >= CAPS[band]: band += 1
    g = [e['capacityGrowth'], e['rangeGrowth'], e['speedGrowth'], e['damageGrowth']][t]
    f = 1.0; frm = 0
    for b in range(band + 1):
        up = min(level, CAPS[b]); f *= g[b] ** (up - frm); frm = up
    return int(round(BASE[t] * f * e['formCostMultiplier'][band]))

def form_levels(f):
    lo = 0 if f == 0 else CAPS[f - 1]
    return lo, CAPS[f]

def upgrades(e, f):
    lo, hi = form_levels(f)
    return sum(cost(e, t, l) for t in range(4) for l in range(lo, hi))

def path_to_evolve(e, f):
    """What a cheapest-first buyer pays before Evolve opens (80% of the form's levels)."""
    lo, hi = form_levels(f)
    need = math.ceil((hi - lo) * 4 * 0.8)
    prices = sorted(cost(e, t, l) for t in range(4) for l in range(lo, hi))
    return sum(prices[:need])

def table(e, label):
    print(label, 'formCostMultiplier', e['formCostMultiplier'], 'evolveCosts', e['evolveCosts'])
    for f in range(5):
        lo, hi = form_levels(f)
        last = [cost(e, t, hi - 1) for t in range(4)]
        first = [cost(e, t, lo) for t in range(4)]
        ev = e['evolveCosts'][f] if f < 4 else 0
        print('  %-14s upgrades %11d  to open Evolve %11d  Evolve %9d  first %s  last %s' % (NAMES[f], upgrades(e, f), path_to_evolve(e, f), ev, first, last))

if __name__ == '__main__':
    old = dict(capacityGrowth=[1.18, 1.18, 1.18, 1.05, 1.03], rangeGrowth=[1.18, 1.18, 1.18, 1.05, 1.03],
               speedGrowth=[1.11, 1.11, 1.11, 1.11, 1.06], damageGrowth=[1.11, 1.11, 1.11, 1.11, 1.06],
               formCostMultiplier=[0.28, 2.24, 8.0, 17.75, 11.42], evolveCosts=[120, 12600, 781000, 1420000])
    new = dict(old)
    new['formCostMultiplier'] = [float(x) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 else old['formCostMultiplier']
    new['evolveCosts'] = [int(x) for x in sys.argv[2].split(',')] if len(sys.argv) > 2 else old['evolveCosts']
    table(old, 'OLD')
    table(new, 'NEW')
    for f in range(1, 5):
        o = path_to_evolve(old, f) + (old['evolveCosts'][f] if f < 4 else upgrades(old, f) - path_to_evolve(old, f))
        n = path_to_evolve(new, f) + (new['evolveCosts'][f] if f < 4 else upgrades(new, f) - path_to_evolve(new, f))
        print('  %-14s scrap to leave the form: old %11d  new %11d  x%.3f' % (NAMES[f], o, n, n / o))

# ---- The scripted player's shopping, exactly: cheapest level first, Evolve as soon as it opens,
# skipped levels bought later (they are owed before the next Evolve only through the level total).
ARMS = [120, 1200, 15000]

def shop(e):
    """Scrap the cheapest-first buyer spends in each form: [upgrades+arms+Evolve] for forms 0..3,
    then everything left to MAX for form 4."""
    lv = [0, 0, 0, 0]; spent = []; arms = 0
    for f in range(5):
        s = 0
        lo, hi = form_levels(f)
        need = lo * 4 + math.ceil((hi - lo) * 4 * 0.8) if f < 4 else hi * 4
        while sum(lv) < need:
            t = min((t for t in range(4) if lv[t] < hi), key=lambda t: cost(e, t, lv[t]))
            s += cost(e, t, lv[t]); lv[t] += 1
        while arms < len(ARMS) and arms <= f + 1 - 1 + 1 and f >= arms: s += ARMS[arms]; arms += 1
        if f < 4: s += e['evolveCosts'][f]
        spent.append(s)
    return spent

def solve(old, k, evolve, wm):
    """New multipliers so that each of forms 1..3 costs k times what it did, with the given Evolve prices."""
    base = shop(old); new = dict(old); m = list(old['formCostMultiplier']); new['formCostMultiplier'] = m
    new['evolveCosts'] = list(evolve)
    for f in (1, 2, 3):
        lo_, hi_ = 0.01, 500.0
        for _ in range(60):
            m[f] = (lo_ + hi_) / 2
            if shop(new)[f] > k * base[f]: hi_ = m[f]
            else: lo_ = m[f]
        m[f] = round(m[f], 2)
    m[4] = round(old['formCostMultiplier'][4] * wm, 2)
    return new
