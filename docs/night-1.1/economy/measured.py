# Reads the two scripted games and projects their times onto another price set.
# A form that needs more scrap than it did is charged for the extra at the rate the bot was
# banking in the last 40% of its time in that form (the rooms' standing stock is gone by then
# and income is what the lab respawns), not at the form's average rate.
# Usage: python3 measured.py <boosted log> <unboosted log> [k] [evolve costs] [war machine factor]
import re, sys
import retune14 as R

OLD = dict(capacityGrowth=[1.18, 1.18, 1.18, 1.05, 1.03], rangeGrowth=[1.18, 1.18, 1.18, 1.05, 1.03],
           speedGrowth=[1.11, 1.11, 1.11, 1.11, 1.06], damageGrowth=[1.11, 1.11, 1.11, 1.11, 1.06],
           formCostMultiplier=[0.28, 2.24, 8.0, 17.75, 11.42], evolveCosts=[120, 12600, 781000, 1420000])
AD_SECONDS = 30.0

def read(path):
    beats = []; evolved = [0.0]; ads_at = []; end = None
    for line in open(path):
        m = re.match(r'(\d+)s beat form (\d) .* banked (\d+) ', line)
        if m: beats.append((int(m.group(1)) / 60.0, int(m.group(2)), int(m.group(3))))
        m = re.match(r'(\d+)s EVOLVED to .*; ads (\d+) ', line)
        if m: evolved.append(int(m.group(1)) / 60.0); ads_at.append(int(m.group(2)))
        if line.startswith('END'): end = line.strip()
    return beats, evolved, ads_at, end

def late_rate(beats, f, t0, t1):
    """Scrap banked per minute over the last 40% of the form (or the whole form when it is short)."""
    cut = t0 + (t1 - t0) * 0.6
    pts = [(t, b) for t, ff, b in beats if ff == f and t >= cut and t <= t1]
    if len(pts) < 2: pts = [(t, b) for t, ff, b in beats if ff == f and t <= t1]
    if len(pts) < 2: return None
    return (pts[-1][1] - pts[0][1]) / (pts[-1][0] - pts[0][0])

def project(path, new):
    beats, ev, ads_at, end = read(path)
    old_spend, new_spend = R.shop(OLD), R.shop(new)
    out = []
    for f in range(len(ev) - 1):
        t = ev[f + 1] - ev[f]
        r = late_rate(beats, f, ev[f], ev[f + 1])
        extra = new_spend[f] - old_spend[f]
        tn = t + (extra / r if r and extra else 0.0) if r else t * new_spend[f] / old_spend[f]
        out.append((R.NAMES[f], t, r, tn))
    war = [(t, b) for t, ff, b in beats if ff == 4]
    wr = (war[-1][1] - war[0][1]) / (war[-1][0] - war[0][0]) if len(war) > 1 else None
    return out, ads_at, wr, end, old_spend, new_spend

if __name__ == '__main__':
    k = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
    evolve = [int(x) for x in sys.argv[4].split(',')] if len(sys.argv) > 4 else OLD['evolveCosts']
    wm = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
    new = R.solve(OLD, k, evolve, wm) if k != 1.0 else OLD
    print('prices', new['formCostMultiplier'], new['evolveCosts'])
    for label, path in (('EVERY BOOST', sys.argv[1]), ('NO BOOST', sys.argv[2])):
        rows, ads_at, wr, end, os_, ns_ = project(path, new)
        print(label)
        tot = totn = 0.0
        for name, t, r, tn in rows:
            tot += t; totn += tn
            print('  %-14s measured %6.1f min   late rate %8.0f/min   on the new prices %6.1f min' % (name, t, r or 0, tn))
        ads = ads_at[-1] if len(ads_at) == 4 else 0
        adn = ads * totn / tot if tot else 0
        print('  to the final form: measured %.1f min (%.2f h), with %d ads at %.0f s each %.2f h;  new prices %.1f min (%.2f h), about %.0f ads, %.2f h with them' % (
            tot, tot / 60, ads, AD_SECONDS, (tot + ads * AD_SECONDS / 60) / 60, totn, totn / 60, adn, (totn + adn * AD_SECONDS / 60) / 60))
        if wr: print('  War Machine: %.0f scrap/min; to MAX from the last Evolve: old %.1f h, new %.1f h of play' % (wr, os_[4] / wr / 60, ns_[4] / wr / 60))
        print('  ' + (end or 'no END line'))
