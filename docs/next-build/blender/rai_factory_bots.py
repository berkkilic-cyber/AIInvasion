# Robovore 1.3: the player's factory family. Built with the project's own builder (rai_lib,
# rai_mats, rai_r4_bots: Builder, Loc, model, fit, surface, AO bake). Forward -Y, up Z, origin
# on the floor under the middle of the body. Same part names the game already reads:
#   vehicle forms (F0 to F2): <name>_Body root with _Wheels (pivot on the axle, so the game can
#   grow it and keep it on the floor), _Tank, _Antenna, _Tool (+_Muzzle).
#   walking forms (F3, F4): the Humanoid's names: _Head, _Leg_L/R, _Shin_L/R, _Arm_L/R,
#   _Forearm_L/R, _Tank, _Antenna, _Wheels (thrusters), _Tool, _Slot_L/R, _Muzzle.

def _haz(b, x0, y, z, n, w=0.09, h=0.08, d=0.03, axis='X'):
    for i in range(n):
        c = (x0+i*w, y, z) if axis == 'X' else (y, x0+i*w, z)
        s = (w, d, h) if axis == 'X' else (d, w, h)
        b.box(c, s, "Yellow" if i % 2 == 0 else "Rubber")

def _wheel(b, x, y, r, w, hub="Yellow", n=10, z=0.0):
    xs = sorted([x-w/2, x+w/2])
    b.lathe([(r-0.03, xs[0]), (r, xs[0]+0.015), (r, xs[1]-0.015), (r-0.03, xs[1])], n, "Rubber", axis='X', centre=(0, y, z))
    xo = xs[1]+0.005 if x > 0 else xs[0]-0.005
    hs = sorted([xo, xo + (0.012 if x > 0 else -0.012)])
    b.lathe([(r*0.55, hs[0]), (r*0.55, hs[1])], 8, hub, axis='X', centre=(0, y, z))
    b.lathe([(r*0.2, hs[0]-0.004), (r*0.2, hs[1]+0.01)], 6, "Metal", axis='X', centre=(0, y, z))

# ---------------- F0 Hacked Forklift ----------------
FL_R = 0.15  # wheel radius: every wheel the same, so the wheel part can grow about the axle

def F0_root(b):
    # chassis tub
    b.box((0, 0.02, 0.24), (0.62, 0.92, 0.2), "Yellow")
    b.box((0, 0.02, 0.13), (0.56, 0.86, 0.06), "Body")
    for s in (-1, 1):
        b.box((s*0.315, 0.02, 0.3), (0.02, 0.5, 0.06), "Rubber")          # side rub strip
        b.box((s*0.3, -0.3, 0.36), (0.07, 0.26, 0.05), "Body")             # wheel arch
        b.box((s*0.3, 0.32, 0.36), (0.07, 0.26, 0.05), "Body")
    # counterweight: the heavy rounded rear
    b.box((0, 0.44, 0.4), (0.6, 0.2, 0.42), "Body", taper=0.92)
    b.box((0, 0.548, 0.36), (0.5, 0.02, 0.18), "Body")
    _haz(b, -0.225, 0.56, 0.36, 6, w=0.075, h=0.06, d=0.02)
    for s in (-1, 1): b.box((s*0.2, 0.56, 0.5), (0.06, 0.02, 0.04), "Red")  # tail lights
    # deck and the empty seat (nobody drives it now)
    b.box((0, 0.08, 0.36), (0.56, 0.6, 0.04), "Metal")
    b.box((0, 0.14, 0.45), (0.3, 0.26, 0.1), "Rubber")
    b.box((0, 0.26, 0.6), (0.3, 0.06, 0.26), "Rubber", taper=0.9)
    # dashboard with the hacked control box: one red eye where the driver used to look
    b.box((0, -0.22, 0.5), (0.4, 0.14, 0.22), "Body", taper=0.85)
    b.box((0, -0.296, 0.52), (0.26, 0.02, 0.07), "Eye")
    b.box((0.12, -0.24, 0.62), (0.1, 0.08, 0.04), "Metal")
    b.lathe([(0.012, 0.56), (0.012, 0.7)], 5, "Rubber", centre=(-0.08, -0.2, 0))   # steering column, wheel gone
    b.box((-0.08, -0.2, 0.71), (0.12, 0.03, 0.02), "Metal")
    # loose wiring taped across the deck
    b.box((0.15, 0.0, 0.385), (0.02, 0.4, 0.012), "Red")
    b.box((0.19, 0.02, 0.385), (0.02, 0.36, 0.012), "Signal")
    b.box((-0.2, 0.0, 0.39), (0.14, 0.1, 0.04), "Yellow")
    # overhead guard: four posts and a slatted roof
    for sx in (-1, 1):
        b.box((sx*0.26, -0.24, 0.8), (0.04, 0.04, 0.84), "Body")
        b.box((sx*0.26, 0.32, 0.8), (0.04, 0.04, 0.84), "Body")
    b.box((0, 0.04, 1.24), (0.58, 0.64, 0.04), "Body")
    for i in range(5): b.box((0, -0.2+i*0.12, 1.265), (0.5, 0.03, 0.012), "Yellow")
    # the mast: two rails, a crosshead and the fork carriage
    for s in (-1, 1):
        b.box((s*0.2, -0.44, 0.66), (0.06, 0.08, 1.1), "Metal")
        b.box((s*0.2, -0.47, 0.66), (0.04, 0.02, 1.04), "Body")
        b.lathe([(0.03, -0.42), (0.03, -0.36)], 6, "Body", axis='Y', centre=(s*0.2, 0, 0.95))  # tilt rams
    b.box((0, -0.44, 1.22), (0.48, 0.08, 0.06), "Body")
    b.lathe([(0.03, 0.55), (0.03, 1.08)], 6, "Metal", centre=(0, -0.43, 0))               # lift ram
    b.lathe([(0.045, 0.3), (0.045, 0.55)], 6, "Body", centre=(0, -0.43, 0))
    b.box((0, -0.52, 0.42), (0.5, 0.05, 0.3), "Body")
    for i in range(4): b.box((-0.18+i*0.12, -0.55, 0.42), (0.03, 0.012, 0.28), "Metal")
    for s in (-1, 1):
        b.box((s*0.15, -0.56, 0.32), (0.08, 0.04, 0.24), "Metal")
        b.box((s*0.15, -0.84, 0.215), (0.08, 0.6, 0.03), "Metal", taper=1.0)
        b.box((s*0.15, -1.13, 0.215), (0.08, 0.04, 0.02), "Metal")

def F0_wheels(b):
    # one axle per part, each spinning on its own hub (the rear pair is "_WheelsRear")
    for s in (-1, 1): _wheel(b, s*0.3, 0.0, FL_R, 0.1)

def F0_tank(b):
    # a scrap bin strapped over the counterweight
    b.box((0, 0, 0.12), (0.46, 0.22, 0.24), "Tank")
    b.box((0, 0, 0.25), (0.48, 0.24, 0.03), "Metal")
    for s in (-1, 1): b.box((s*0.13, 0, 0.12), (0.03, 0.235, 0.25), "Body")
    b.box((0, 0.115, 0.1), (0.2, 0.02, 0.06), "Yellow")

def F0_antenna(b):
    # the amber beacon every forklift has, now with a stolen lab antenna through it
    b.box((0, 0, 0.02), (0.1, 0.1, 0.04), "Body")
    b.lathe([(0.045, 0.04), (0.045, 0.1), (0.03, 0.13)], 8, "Yellow")
    b.lathe([(0.01, 0.13), (0.008, 0.5)], 5, "Metal")
    b.lathe([(0.0, 0.48), (0.03, 0.51), (0.0, 0.56)], 6, "Signal")

def F0_tool(b):
    # the zapper bolted across the forks
    b.box((0, 0, 0.03), (0.34, 0.2, 0.06), "Body")
    b.box((0, -0.06, 0.11), (0.16, 0.3, 0.12), "Red")
    b.box((0, -0.06, 0.18), (0.1, 0.22, 0.03), "Yellow")
    b.lathe([(0.04, -0.21), (0.04, -0.33), (0.055, -0.33), (0.055, -0.37)], 8, ["Body", "Metal", "Metal"], axis='Y', centre=(0, 0, 0.11), rot=D(22.5))
    b.lathe([(0.03, -0.37), (0.015, -0.385)], 8, "Signal", axis='Y', centre=(0, 0, 0.11))
    for s in (-1, 1): b.box((s*0.13, 0.02, 0.07), (0.03, 0.14, 0.08), "Metal")

def build_F0():
    N = "Factory_F0"; P = N+"_"
    kids = [(P+"Wheels", (0, -0.29, FL_R), F0_wheels),
            (P+"WheelsRear", (0, 0.33, FL_R), F0_wheels),
            (P+"Tank", (0, 0.44, 0.62), F0_tank),
            (P+"Antenna", (0.2, 0.32, 1.27), F0_antenna),
            (P+"Tool", (0, -0.86, 0.23), F0_tool)]
    return model(N, lambda b: F0_root(b), kids, 2600, "Robots/Factory/Factory_F0", empties=[(P+"Muzzle", P+"Tool", (0, -0.39, 0.11))])

# ---------------- F1 Loader: the forklift with two hydraulic arms ----------------
LD_R = 0.18

def _ram(b, p0, p1, r0, r1, mat0="Body", mat1="Metal"):
    """A hydraulic ram from p0 to p1: a fat cylinder half way, then the polished rod."""
    v = Vector(p1) - Vector(p0); L = v.length
    M = T(p0) @ v.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    b.lathe([(r0, 0.0), (r0, L*0.55)], 8, mat0, M=M)
    b.lathe([(r1, L*0.55), (r1, L)], 6, mat1, M=M)

def _claw(b, M, size=1.0, mat="Metal"):
    s = size
    b.box((0, 0, 0), (0.16*s, 0.12*s, 0.16*s), "Body", M=M)
    for k in (-1, 1):
        K = M @ T((k*0.05*s, -0.06*s, 0)) @ Rz(D(k*20))
        b.box((0, -0.09*s, 0), (0.035*s, 0.18*s, 0.07*s), mat, M=K)
        K2 = K @ T((0, -0.18*s, 0)) @ Rz(D(-k*55))
        b.box((0, -0.06*s, 0), (0.03*s, 0.12*s, 0.06*s), mat, M=K2, taper=0.7)

def F1_root(b):
    b.box((0, 0.02, 0.3), (0.76, 1.12, 0.24), "Yellow")
    b.box((0, 0.02, 0.16), (0.68, 1.04, 0.08), "Body")
    for s in (-1, 1):
        b.box((s*0.385, 0.02, 0.36), (0.02, 0.6, 0.07), "Rubber")
        for y in (-0.36, 0.38): b.box((s*0.36, y, 0.45), (0.1, 0.34, 0.05), "Body")
    b.box((0, 0.54, 0.48), (0.74, 0.24, 0.5), "Body", taper=0.92)
    _haz(b, -0.3, 0.665, 0.42, 9, w=0.075, h=0.07, d=0.02)
    for s in (-1, 1): b.box((s*0.27, 0.665, 0.6), (0.08, 0.02, 0.05), "Red")
    b.box((0, 0.1, 0.44), (0.7, 0.76, 0.04), "Metal")
    # armoured cab where the seat was: plate windows, one red eye
    b.box((0, 0.02, 0.72), (0.56, 0.6, 0.52), "Body", taper=0.86)
    b.box((0, -0.29, 0.76), (0.44, 0.03, 0.2), "Screen")
    b.box((0, -0.305, 0.76), (0.3, 0.02, 0.06), "Eye")
    for s in (-1, 1):
        b.box((s*0.285, 0.02, 0.78), (0.03, 0.4, 0.16), "Screen")
        b.box((s*0.25, -0.2, 0.98), (0.06, 0.06, 0.04), "Yellow")
    b.box((0, 0.02, 1.0), (0.5, 0.5, 0.04), "Yellow")
    _haz(b, -0.2, -0.3, 0.52, 6, w=0.07, h=0.05, d=0.02)
    # short mast and forks kept from the forklift
    for s in (-1, 1):
        b.box((s*0.22, -0.52, 0.56), (0.07, 0.09, 0.8), "Metal")
        b.box((s*0.17, -0.86, 0.22), (0.09, 0.62, 0.035), "Metal")
    b.box((0, -0.52, 0.97), (0.52, 0.09, 0.06), "Body")
    b.box((0, -0.58, 0.4), (0.54, 0.05, 0.3), "Body")
    for i in range(4): b.box((-0.2+i*0.133, -0.61, 0.4), (0.03, 0.012, 0.28), "Metal")
    # the two hydraulic arms: a shoulder tower each side, a boom, a ram and a claw
    for s in (-1, 1):
        x = s*0.47
        b.box((x, 0.06, 0.62), (0.18, 0.3, 0.5), "Yellow", taper=0.85)
        b.box((s*0.56, 0.06, 0.62), (0.02, 0.22, 0.34), "Body")
        b.lathe([(0.09, -0.11), (0.09, 0.11)], 8, "Body", axis='X', centre=(x, 0.06, 0.88))
        B = T((x, 0.06, 0.88)) @ Rx(D(18))
        b.box((0, -0.36, 0), (0.12, 0.72, 0.12), "Yellow", M=B)
        b.box((0, -0.36, 0.065), (0.06, 0.6, 0.02), "Metal", M=B)
        _haz(b, -0.22, 0.062, 0, 5, w=0.09, h=0.05, d=0.124, axis='Y') if False else None
        _ram(b, (x, 0.2, 0.5), (x, -0.42, 0.72), 0.035, 0.02)
        E = B @ T((0, -0.72, 0)) @ Rx(D(-40))
        b.lathe([(0.07, -0.08), (0.07, 0.08)], 8, "Body", axis='X', M=E)
        b.box((0, -0.18, 0), (0.1, 0.36, 0.1), "Body", M=E)
        _claw(b, E @ T((0, -0.4, 0)), 1.0)

def F1_wheels(b):
    for s in (-1, 1): _wheel(b, s*0.36, 0.0, LD_R, 0.13)

def F1_tank(b):
    b.box((0, 0, 0.14), (0.6, 0.24, 0.28), "Tank")
    b.box((0, 0, 0.29), (0.62, 0.26, 0.03), "Metal")
    for s in (-1, 0, 1): b.box((s*0.2, 0, 0.14), (0.03, 0.255, 0.29), "Body")
    b.box((0, 0.125, 0.1), (0.24, 0.02, 0.07), "Yellow")

def F1_antenna(b):
    b.box((0, 0, 0.02), (0.12, 0.12, 0.04), "Body")
    b.lathe([(0.05, 0.04), (0.05, 0.11), (0.035, 0.14)], 8, "Yellow")
    b.lathe([(0.012, 0.14), (0.009, 0.58)], 5, "Metal")
    b.lathe([(0.06, -0.04), (0.012, 0.0)], 8, "Shell", axis='Y', centre=(0, 0, 0.36))
    b.lathe([(0.0, 0.56), (0.035, 0.59), (0.0, 0.65)], 6, "Signal")

def F1_tool(b):
    # a twin zapper on top of the mast, between the arms
    b.box((0, 0, 0.04), (0.3, 0.22, 0.08), "Body")
    b.box((0, -0.08, 0.15), (0.24, 0.36, 0.14), "Red")
    b.box((0, -0.08, 0.23), (0.16, 0.26, 0.03), "Yellow")
    for dx in (-0.06, 0.06):
        b.lathe([(0.035, -0.26), (0.035, -0.4), (0.05, -0.4), (0.05, -0.44)], 8, ["Body", "Metal", "Metal"], axis='Y', centre=(dx, 0, 0.15), rot=D(22.5))
        b.lathe([(0.028, -0.44), (0.012, -0.455)], 8, "Signal", axis='Y', centre=(dx, 0, 0.15))

def build_F1():
    N = "Factory_F1"; P = N+"_"
    kids = [(P+"Wheels", (0, -0.35, LD_R), F1_wheels),
            (P+"WheelsRear", (0, 0.39, LD_R), F1_wheels),
            (P+"Tank", (0, 0.54, 0.73), F1_tank),
            (P+"Antenna", (0.18, 0.18, 1.02), F1_antenna),
            (P+"Tool", (0, -0.52, 1.0), F1_tool)]
    return model(N, F1_root, kids, 3400, "Robots/Factory/Factory_F1", empties=[(P+"Muzzle", P+"Tool", (0, -0.46, 0.15))])

# ---------------- F2 Crane Crawler: tracks and a crane arm ----------------
CC_R = 0.2   # track height / 2: the tracks part pivots on the middle of the track

def CC_track(b, x):
    L = 1.2; r = CC_R
    xs = sorted([x-0.11, x+0.11])
    # the belt: a long box with rounded ends
    b.box((x, 0, 0), (0.22, L-2*r+0.02, 2*r), "Rubber")
    for y in (-(L/2-r), L/2-r):
        b.lathe([(r, xs[0]), (r, xs[1])], 10, "Rubber", axis='X', centre=(0, y, 0))
    for i in range(9):
        b.box((x, -L/2+r+i*(L-2*r)/8, r+0.012), (0.23, 0.04, 0.025), "Body")
        b.box((x, -L/2+r+i*(L-2*r)/8, -r-0.012), (0.23, 0.04, 0.025), "Body")
    xo = xs[1]+0.004 if x > 0 else xs[0]-0.004
    for y in (-0.38, -0.13, 0.13, 0.38):
        hs = sorted([xo, xo + (0.02 if x > 0 else -0.02)])
        b.lathe([(0.1, hs[0]), (0.1, hs[1])], 8, "Metal", axis='X', centre=(0, y*0.85, -0.04))
    b.box((x + (0.12 if x > 0 else -0.12), 0, 0.12), (0.02, L-0.3, 0.1), "Yellow")

def F2_root(b):
    # lower frame between the tracks
    b.box((0, 0, 0.3), (0.5, 0.9, 0.2), "Body")
    b.lathe([(0.3, 0.4), (0.32, 0.44), (0.32, 0.48)], 12, "Metal")          # slewing ring
    # the turret
    b.box((0, 0.08, 0.66), (0.8, 0.9, 0.36), "Yellow", taper=0.94)
    b.box((0, 0.08, 0.5), (0.82, 0.92, 0.04), "Body")
    b.box((0, 0.52, 0.66), (0.78, 0.06, 0.32), "Body")
    _haz(b, -0.33, 0.555, 0.58, 9, w=0.075, h=0.08, d=0.02)
    for s in (-1, 1): b.box((s*0.3, 0.555, 0.76), (0.08, 0.02, 0.05), "Red")
    for i in range(4): b.box((0.2, 0.25+i*0.06, 0.85), (0.28, 0.025, 0.012), "Rubber")   # engine grille
    # the operator cab on the left, empty, one red eye
    b.box((0.22, -0.18, 1.0), (0.32, 0.36, 0.36), "Body", taper=0.9)
    b.box((0.22, -0.365, 1.02), (0.26, 0.02, 0.18), "Screen")
    b.box((0.22, -0.375, 1.02), (0.16, 0.02, 0.05), "Eye")
    b.box((0.385, -0.18, 1.02), (0.02, 0.26, 0.16), "Screen")
    b.box((0.22, -0.18, 1.19), (0.34, 0.38, 0.03), "Yellow")
    # the crane: a lattice boom from the back of the turret, up and out over the nose, a ram under it, a hook block
    BX, BY, BZ, BL = -0.2, 0.3, 0.92, 1.55
    b.box((BX, BY, 0.86), (0.28, 0.3, 0.1), "Body")
    for s in (-1, 1): b.box((BX+s*0.11, BY, 0.94), (0.04, 0.22, 0.2), "Yellow")
    B = T((BX, BY, BZ)) @ Rx(D(-42))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx*0.07, -BL/2, sz*0.06), (0.028, BL, 0.028), "Yellow", M=B)
    for i in range(9):
        y = -0.1 - i*0.17
        b.box((0, y, 0.06), (0.16, 0.022, 0.022), "Yellow", M=B)
        b.box((0, y, -0.06), (0.16, 0.022, 0.022), "Yellow", M=B)
        for sx in (-1, 1): b.box((sx*0.07, y-0.085, 0), (0.02, 0.022, 0.13), "Body", M=B)
    b.box((0, -BL-0.03, 0), (0.18, 0.1, 0.17), "Body", M=B)
    b.lathe([(0.05, -0.1), (0.05, 0.1)], 8, "Metal", axis='X', M=B @ T((0, -BL-0.03, 0)))
    _ram(b, (BX, 0.15, 0.62), tuple(B @ Vector((0, -0.75, -0.07))), 0.05, 0.028)
    tip = B @ Vector((0, -BL-0.05, -0.05))
    b.lathe([(0.008, tip.z-0.5), (0.008, tip.z)], 4, "Rubber", centre=(tip.x, tip.y, 0))
    b.box((tip.x, tip.y, tip.z-0.55), (0.12, 0.07, 0.12), "Yellow")
    _haz(b, tip.x-0.045, tip.y-0.036, tip.z-0.55, 3, w=0.03, h=0.1, d=0.005)
    b.arc(0.035, 0.06, -0.018, 0.018, D(0), D(270), 6, "Metal", M=T((tip.x, tip.y, tip.z-0.68)) @ Rx(D(90)))
    # a counterweight slab hanging off the back
    b.box((0, 0.6, 0.6), (0.6, 0.14, 0.26), "Body")

def F2_wheels(b):
    for s in (-1, 1): CC_track(b, s*0.4)

def F2_tank(b):
    b.box((0, 0, 0.15), (0.34, 0.3, 0.3), "Tank")
    b.box((0, 0, 0.31), (0.36, 0.32, 0.03), "Metal")
    b.box((0, 0.155, 0.12), (0.2, 0.02, 0.08), "Yellow")
    b.box((0.175, 0, 0.15), (0.02, 0.2, 0.2), "Body")

def F2_antenna(b):
    b.box((0, 0, 0.02), (0.12, 0.12, 0.04), "Body")
    b.lathe([(0.05, 0.04), (0.05, 0.11), (0.035, 0.14)], 8, "Yellow")
    b.lathe([(0.012, 0.14), (0.009, 0.62)], 5, "Metal")
    b.box((0, 0, 0.45), (0.22, 0.02, 0.02), "Metal")
    b.lathe([(0.0, 0.6), (0.035, 0.63), (0.0, 0.69)], 6, "Signal")

def F2_tool(b):
    # an arc gun on the turret's nose, under the boom
    b.box((0, 0, 0.05), (0.26, 0.26, 0.1), "Body")
    b.box((0, -0.12, 0.17), (0.22, 0.42, 0.16), "Red")
    b.box((0, -0.12, 0.26), (0.14, 0.3, 0.03), "Yellow")
    b.lathe([(0.05, -0.33), (0.05, -0.5), (0.07, -0.5), (0.07, -0.55)], 8, ["Body", "Metal", "Metal"], axis='Y', centre=(0, 0, 0.17), rot=D(22.5))
    for y in (-0.38, -0.44): b.lathe([(0.065, y-0.01), (0.065, y+0.01)], 8, "Signal", axis='Y', centre=(0, 0, 0.17), rot=D(22.5))
    b.lathe([(0.04, -0.55), (0.02, -0.57)], 8, "Signal", axis='Y', centre=(0, 0, 0.17))

def build_F2():
    N = "Factory_F2"; P = N+"_"
    kids = [(P+"Wheels", (0, 0, CC_R), F2_wheels),
            (P+"Tank", (-0.2, 0.32, 0.84), F2_tank),
            (P+"Antenna", (0.32, -0.06, 1.2), F2_antenna),
            (P+"Tool", (-0.2, -0.42, 0.66), F2_tool)]
    return model(N, F2_root, kids, 4200, "Robots/Factory/Factory_F2", empties=[(P+"Muzzle", P+"Tool", (0, -0.58, 0.17))])

# ---------------- F3 Press Titan: a humanoid industrial frame with a press fist ----------------
# Same joints as the lab Humanoid (rai_r5 build_humanoid2), so the game's walk and the hand
# slots work unchanged; the game draws it a little bigger.
def PT_root(b):
    # pelvis block with hip axle
    b.box((0, 0, 0.97), (0.42, 0.28, 0.18), "Body")
    b.lathe([(0.1, -0.29), (0.1, 0.29)], 8, "Metal", axis='X', centre=(0, 0, 0.95))
    _haz(b, -0.16, -0.145, 0.97, 5, w=0.08, h=0.08, d=0.02)
    # waist: a big screw jack
    b.lathe([(0.1, 1.05), (0.1, 1.2)], 8, "Metal")
    for i in range(4): b.lathe([(0.115, 1.07+i*0.035), (0.115, 1.085+i*0.035)], 8, "Body")
    # chest: a press frame, two columns either side of a yellow boiler plate
    b.box((0, 0, 1.24), (0.34, 0.26, 0.06), "Body")
    b.box((0, 0, 1.46), (0.5, 0.36, 0.4), "Yellow", taper=1.25, taper_y=1.08)
    for s in (-1, 1):
        b.lathe([(0.05, 1.24), (0.05, 1.7)], 8, "Body", centre=(s*0.2, -0.17, 0))
        b.lathe([(0.03, 1.26), (0.03, 1.68)], 6, "Metal", centre=(s*0.2, -0.2, 0))
    b.box((0, -0.19, 1.47), (0.26, 0.03, 0.26), "Body")
    b.lathe([(0.08, -0.205), (0.08, -0.225)], 8, "Metal", axis='Y', centre=(0, 0, 1.47))
    b.lathe([(0.05, -0.225), (0.03, -0.24)], 8, "Eye", axis='Y', centre=(0, 0, 1.47))     # furnace eye in the chest
    for i in range(3): b.box((0, -0.2, 1.36+i*0.12 if i != 1 else 1.58), (0.2, 0.012, 0.02), "Rubber") if False else None
    _haz(b, -0.2, -0.2, 1.68, 6, w=0.08, h=0.06, d=0.02)
    b.box((0, 0.19, 1.46), (0.42, 0.03, 0.32), "Body")
    b.box((0, 0, 1.68), (0.4, 0.3, 0.05), "Body")
    b.lathe([(0.075, 1.66), (0.075, 1.72)], 8, "Metal")
    b.lathe([(0.08, -0.42), (0.08, 0.42)], 8, "Body", axis='X', centre=(0, 0, 1.56))
    for s in (-1, 1):
        b.box((s*0.29, 0, 1.6), (0.1, 0.3, 0.16), "Body")
        b.lathe([(0.03, 1.55), (0.03, 1.78)], 6, "Metal", centre=(s*0.13, 0.18, 0))
def PT_head(b):
    # a welding-mask head inside a roll cage
    b.box((0, 0.0, 0.1), (0.26, 0.26, 0.17), "Body", taper=0.9)
    b.box((0, -0.135, 0.1), (0.24, 0.03, 0.08), "Screen")
    b.box((0, -0.15, 0.1), (0.2, 0.02, 0.035), "Eye")
    for s in (-1, 1):
        b.box((s*0.16, 0, 0.12), (0.03, 0.03, 0.24), "Yellow")
        b.box((s*0.16, 0.0, 0.25), (0.03, 0.3, 0.03), "Yellow")
    b.box((0, 0.0, 0.25), (0.35, 0.03, 0.03), "Yellow")
    b.box((0, 0.05, 0.2), (0.14, 0.14, 0.02), "Metal")
def PT_thigh(side):
    def fn(b):
        b.box((0, 0, -0.02), (0.18, 0.22, 0.16), "Body")
        b.box((0, 0, -0.24), (0.17, 0.2, 0.32), "Yellow")
        b.box((side*0.09, 0, -0.24), (0.02, 0.16, 0.22), "Body")
        _ram(b, (-side*0.05, 0.11, -0.04), (-side*0.05, 0.11, -0.42), 0.03, 0.018)
        b.box((0, -0.105, -0.22), (0.13, 0.02, 0.18), "Body")
    return fn
def PT_shin(side):
    def fn(b):
        b.lathe([(0.1, -0.11), (0.1, 0.11)], 8, "Metal", axis='X')
        b.box((0, -0.11, 0.0), (0.16, 0.05, 0.16), "Yellow")
        b.box((0, 0.01, -0.21), (0.23, 0.27, 0.3), "Yellow", taper=0.82)
        b.box((0, -0.13, -0.21), (0.17, 0.02, 0.22), "Body")
        _haz(b, -0.06, -0.142, -0.12, 3, w=0.04, h=0.04, d=0.01)
        _ram(b, (side*0.1, 0.12, -0.05), (side*0.1, 0.12, -0.36), 0.025, 0.016)
        b.lathe([(0.07, -0.11), (0.07, 0.11)], 8, "Metal", axis='X', centre=(0, 0.0, -0.38))
        # a big flat press-plate foot
        b.box((0, -0.06, -0.455), (0.28, 0.46, 0.09), "Body", taper=0.9)
        b.box((0, -0.27, -0.455), (0.26, 0.06, 0.085), "Yellow")
        b.box((0, 0.15, -0.43), (0.18, 0.08, 0.1), "Metal")
    return fn
def PT_arm(side):
    def fn(b):
        b.lathe([(0.13, -0.11), (0.13, 0.11)], 8, "Body", axis='X', centre=(side*0.02, 0, 0))
        b.box((side*0.03, 0, 0.07), (0.3, 0.36, 0.2), "Yellow", taper=0.82)
        b.box((side*0.03, 0, 0.18), (0.16, 0.2, 0.02), "Body")
        b.box((side*0.03, 0, -0.2), (0.17, 0.2, 0.28), "Body")
        _ram(b, (side*0.12, 0.0, 0.0), (side*0.12, 0.0, -0.36), 0.028, 0.017)
    return fn
def PT_fore_press(b):
    # the right fist is a hydraulic press: cylinder housing, a ram, a heavy square platen
    b.lathe([(0.11, -0.12), (0.11, 0.12)], 8, "Metal", axis='X')
    b.box((0, -0.18, 0), (0.24, 0.3, 0.24), "Yellow")
    b.lathe([(0.09, -0.33), (0.09, -0.42)], 8, "Body", axis='Y', rot=D(22.5))
    b.lathe([(0.05, -0.42), (0.05, -0.5)], 8, "Metal", axis='Y', rot=D(22.5))
    b.box((0, -0.55, 0), (0.3, 0.1, 0.3), "Body")
    _haz(b, -0.12, -0.6, 0, 4, w=0.08, h=0.28, d=0.012)
    for s in (-1, 1): b.box((s*0.125, -0.18, 0.0), (0.02, 0.22, 0.12), "Body")
def PT_fore_claw(b):
    b.lathe([(0.1, -0.11), (0.1, 0.11)], 8, "Body", axis='X')
    b.box((0, -0.2, 0), (0.22, 0.32, 0.22), "Yellow")
    b.box((0, -0.2, 0.115), (0.14, 0.2, 0.02), "Body")
    b.box((0, -0.4, 0), (0.15, 0.08, 0.15), "Body")
    for a in (90, 210, 330):
        Mc = T((0, -0.46, 0)) @ Ry(D(a)) @ T((0.06, 0, 0))
        b.box((0, -0.07, 0), (0.045, 0.16, 0.05), "Metal", M=Mc)
        b.box((-0.02, -0.17, 0), (0.04, 0.08, 0.045), "Metal", M=Mc, taper=0.7)
def PT_tank(b):
    # a riveted scrap hopper on the back
    b.box((0, 0.13, 0), (0.46, 0.26, 0.46), "Tank")
    b.box((0, 0.13, 0.245), (0.48, 0.28, 0.03), "Metal")
    for s in (-1, 1): b.box((s*0.12, 0.265, 0), (0.03, 0.02, 0.44), "Body")
    b.box((0, 0.265, -0.1), (0.4, 0.02, 0.06), "Yellow")
def PT_antenna(b):
    b.box((0, 0, 0.03), (0.12, 0.12, 0.06), "Body")
    b.lathe([(0.05, 0.06), (0.05, 0.13), (0.035, 0.16)], 8, "Yellow")
    b.lathe([(0.016, 0.16), (0.01, 0.62)], 5, "Metal")
    b.box((0, 0, 0.64), (0.04, 0.04, 0.04), "Signal")
def PT_thrusters(b):
    # two exhaust vents on the hips
    b.box((0, 0.03, 0.02), (0.42, 0.07, 0.14), "Body")
    for s in (-1, 1):
        b.lathe([(0.06, 0.12), (0.08, 0.0), (0.1, -0.16)], 8, ["Metal", "Body"], centre=(s*0.14, 0.13, 0), cap_mats=("Metal", "Signal"))
def PT_tool(b):
    # a rivet gun on the shoulder
    b.box((0, -0.03, -0.08), (0.08, 0.06, 0.34), "Body")
    b.box((0, -0.12, 0.2), (0.2, 0.42, 0.2), "Yellow")
    b.box((0, -0.1, 0.31), (0.08, 0.26, 0.04), "Body")
    for i in range(4): b.lathe([(0.025, -0.02), (0.025, 0.02)], 6, "Metal", axis='X', centre=(0.11, -0.25+i*0.08, 0.2))
    b.lathe([(0.06, -0.33), (0.06, -0.46), (0.075, -0.46), (0.075, -0.52)], 8, ["Body", "Metal", "Metal"], axis='Y', centre=(0, 0, 0.2), rot=D(22.5))
    b.lathe([(0.05, -0.52), (0.025, -0.535)], 8, "Signal", axis='Y', centre=(0, 0, 0.2), rot=D(22.5))
def build_F3():
    N = "Factory_F3"; P = N+"_"
    HL=(0.17,0,0.95); HR=(-0.17,0,0.95); KL=(0.17,-0.01,0.5); KR=(-0.17,-0.01,0.5)
    AL=(0.38,0,1.56); AR=(-0.38,0,1.56); EL=(0.41,0,1.18); ER=(-0.41,0,1.18)
    kids = [(P+"Head",(0,0,1.71),PT_head),
            (P+"Leg_L",HL,PT_thigh(1)),(P+"Leg_R",HR,PT_thigh(-1)),
            (P+"Shin_L",KL,PT_shin(1),P+"Leg_L"),(P+"Shin_R",KR,PT_shin(-1),P+"Leg_R"),
            (P+"Arm_L",AL,PT_arm(1)),(P+"Arm_R",AR,PT_arm(-1)),
            (P+"Forearm_L",EL,PT_fore_claw,P+"Arm_L"),(P+"Forearm_R",ER,PT_fore_press,P+"Arm_R"),
            (P+"Tank",(0,0.2,1.45),PT_tank),(P+"Antenna",(-0.3,0.2,1.7),PT_antenna),(P+"Wheels",(0,0.15,1.0),PT_thrusters),(P+"Tool",(0.33,0.22,1.68),PT_tool)]
    return model(N, PT_root, kids, 6000, "Robots/Factory/Factory_F3", empties=[(P+"Slot_L",P+"Forearm_L",(0,-0.54,0)),(P+"Slot_R",P+"Forearm_R",(0,-0.62,0)),(P+"Muzzle",P+"Tool",(0,-0.54,0.2))])

# ---------------- F4 Megafoundry: the factory's war machine, smokestacks on its back ----------------
# Same joints as the lab War Machine (rai_r5 build_warmachine).
def MF_root(b):
    b.box((0, 0, 1.45), (0.66, 0.58, 0.36), "Body")
    b.lathe([(0.16, -0.68), (0.16, 0.68)], 8, "Metal", axis='X', centre=(0, 0, 1.45))
    b.box((0, -0.31, 1.38), (0.34, 0.06, 0.4), "Yellow", taper=1.4)
    _haz(b, -0.18, -0.345, 1.52, 5, w=0.09, h=0.07)
    b.lathe([(0.26, 1.6), (0.22, 1.72), (0.26, 1.86)], 8, "Metal")
    for i in range(3): b.lathe([(0.27, 1.64+i*0.07), (0.27, 1.67+i*0.07)], 8, "Body")
    # the furnace chest: iron box, a glowing grate, riveted yellow plates
    b.box((0, 0, 2.25), (1.08, 0.9, 0.8), "Body", taper=1.22)
    b.box((0, -0.455, 2.22), (0.62, 0.05, 0.44), "Eye")
    for i in range(5): b.box((0, -0.49, 2.04+i*0.09), (0.66, 0.04, 0.035), "Metal")
    for s in (-1, 1):
        b.box((s*0.43, -0.45, 2.22), (0.2, 0.06, 0.5), "Yellow")
        for dz in (-0.18, 0.0, 0.18): b.box((s*0.43, -0.485, 2.22+dz), (0.03, 0.012, 0.03), "Metal")
    b.box((0, -0.45, 2.56), (0.98, 0.06, 0.12), "Yellow")
    _haz(b, -0.4, -0.485, 2.56, 9, w=0.1, h=0.1)
    for s in (-1, 1):
        # shoulder blocks with crucible lips
        cx = s*0.8
        b.box((cx, 0, 2.7), (0.6, 0.88, 0.6), "Yellow")
        b.box((cx, 0, 3.02), (0.64, 0.92, 0.06), "Body")
        b.box((s*1.1, 0, 2.7), (0.04, 0.6, 0.4), "Body")
        b.box((cx, -0.45, 2.7), (0.46, 0.04, 0.42), "Body")
        for k in range(3): b.box((cx, -0.475, 2.58+k*0.12), (0.38, 0.02, 0.05), "Eye")
        _haz(b, cx-0.25, -0.445, 2.45, 6, w=0.1, h=0.08)
    # three smokestacks on the back, the middle one tallest, soot rings at the top
    for x, h in ((-0.3, 3.6), (0.0, 3.9), (0.3, 3.6)):
        b.lathe([(0.13, 2.95), (0.13, h-0.15), (0.16, h-0.15), (0.16, h)], 8, ["Metal", "Body", "Body"], centre=(x, 0.38, 0), cap_mats=("Metal", "Rubber"))
        b.lathe([(0.14, 3.2), (0.14, 3.26)], 8, "Yellow", centre=(x, 0.38, 0))
        b.lathe([(0.1, h), (0.1, h+0.01)], 8, "Eye", centre=(x, 0.38, 0))
    b.box((0, 0.5, 2.55), (0.9, 0.12, 0.5), "Body")
    b.box((0, 0.4, 2.85), (0.8, 0.34, 0.4), "Body", taper=0.85)
    b.lathe([(0.17, 2.6), (0.17, 2.66)], 8, "Metal", centre=(0, -0.1, 0))
def MF_head(b):
    b.box((0, 0, 0.13), (0.4, 0.44, 0.22), "Body", taper=0.85)
    b.box((0, -0.215, 0.14), (0.36, 0.06, 0.06), "Eye")
    b.box((0, -0.21, 0.07), (0.42, 0.1, 0.05), "Yellow")
    b.box((0, -0.21, 0.21), (0.42, 0.1, 0.04), "Yellow")
    b.box((0, 0.02, 0.255), (0.3, 0.34, 0.03), "Metal")
    for s in (-1, 1): b.box((s*0.21, 0.03, 0.13), (0.03, 0.22, 0.14), "Metal")
def MF_thigh(side):
    def fn(b):
        b.lathe([(0.24, -0.18), (0.24, 0.18)], 8, "Body", axis='X')
        b.box((side*0.2, 0, 0), (0.04, 0.3, 0.3), "Yellow")
        M = T((0, -0.175, -0.25)) @ Rx(D(-35))
        b.box((0, 0, 0), (0.32, 0.4, 0.62), "Yellow", M=M)
        b.box((0, -0.21, 0.02), (0.24, 0.04, 0.5), "Body", M=M)
        _haz(b, -0.1, -0.235, 0.18, 3, w=0.07, h=0.06, d=0.01) if False else None
        b.box((side*0.17, 0, 0), (0.04, 0.28, 0.44), "Body", M=M)
        b.box((-side*0.1, 0.22, 0), (0.07, 0.07, 0.56), "Metal", M=M)
    return fn
def MF_shin(side):
    def fn(b):
        b.lathe([(0.21, -0.21), (0.21, 0.21)], 8, "Metal", axis='X')
        b.box((0, -0.21, 0.02), (0.32, 0.1, 0.32), "Body")
        M = T((0, 0.25, -0.3)) @ Rx(D(39.8))
        b.box((0, 0, 0), (0.28, 0.32, 0.74), "Body", M=M)
        b.box((0, -0.17, 0.0), (0.36, 0.1, 0.6), "Yellow", taper=0.75, M=M)
        b.box((side*0.15, 0.02, 0), (0.04, 0.22, 0.5), "Yellow", M=M)
        b.box((0, 0.18, 0.05), (0.08, 0.08, 0.6), "Metal", M=M)
        for k in range(3): b.box((0, -0.225, -0.14+k*0.1), (0.18, 0.02, 0.04), "Eye", M=M)
        b.lathe([(0.16, -0.2), (0.16, 0.2)], 8, "Metal", axis='X', centre=(0, 0.5, -0.6))
        seg(b, (0, 0.5, -0.6), (0, 0.3, -0.8), 0.24, "Body")
        # a foundry block foot
        b.box((0, 0.2, -0.86), (0.58, 0.96, 0.2), "Body", taper=0.82)
        b.box((0, 0.22, -0.75), (0.38, 0.54, 0.04), "Yellow")
        for dx in (-0.18, 0.18):
            b.box((dx, -0.33, -0.88), (0.18, 0.24, 0.15), "Metal", taper=0.7)
        _haz(b, -0.2, -0.17, -0.86, 5, w=0.1, h=0.16, d=0.02)
    return fn
def MF_arm(side):
    def fn(b):
        b.lathe([(0.22, -0.21), (0.22, 0.21)], 8, "Metal", axis='X')
        b.box((0, 0, -0.36), (0.36, 0.42, 0.52), "Body")
        b.box((side*0.2, 0, -0.3), (0.05, 0.34, 0.44), "Yellow")
        _ram(b, (-side*0.13, 0.23, -0.05), (-side*0.13, 0.23, -0.66), 0.05, 0.03)
    return fn
def MF_fore(side):
    def fn(b):
        # each fist is a drop hammer: a hydraulic block and a heavy square head
        b.lathe([(0.23, -0.22), (0.23, 0.22)], 8, "Metal", axis='X')
        b.box((0, -0.34, 0), (0.48, 0.6, 0.48), "Yellow")
        b.box((0, -0.34, 0.255), (0.36, 0.48, 0.05), "Body")
        b.box((side*0.255, -0.34, 0), (0.05, 0.48, 0.34), "Body")
        b.lathe([(0.15, -0.64), (0.15, -0.74)], 8, "Body", axis='Y', rot=D(22.5))
        b.lathe([(0.09, -0.74), (0.09, -0.82)], 8, "Metal", axis='Y', rot=D(22.5))
        b.box((0, -0.92, 0), (0.56, 0.2, 0.56), "Body")
        _haz(b, -0.21, -1.025, 0, 5, w=0.105, h=0.5, d=0.02)
        for dx in (-0.2, 0.2):
            for dz in (-0.2, 0.2): b.box((dx, -0.83, dz), (0.05, 0.03, 0.05), "Metal")
    return fn
def MF_tank(b):
    # a crucible of molten scrap on the back
    b.box((0, 0.07, 0), (0.9, 0.14, 0.52), "Body")
    for s in (-1, 1):
        b.lathe([(0.12, -0.42), (0.22, -0.34), (0.22, 0.34), (0.12, 0.42)], 8, ["Metal", "Tank", "Metal"], centre=(s*0.25, 0.27, 0))
        b.lathe([(0.235, -0.05), (0.235, 0.05)], 8, "Yellow", centre=(s*0.25, 0.27, 0))
        b.lathe([(0.12, 0.42), (0.12, 0.43)], 8, "Eye", centre=(s*0.25, 0.27, 0))
def MF_antenna(b):
    b.box((0, 0, 0.05), (0.2, 0.2, 0.1), "Body")
    b.lathe([(0.07, 0.1), (0.07, 0.2), (0.05, 0.24)], 8, "Yellow")
    b.lathe([(0.03, 0.24), (0.018, 0.95)], 5, "Metal")
    b.box((0, 0, 0.98), (0.07, 0.07, 0.07), "Signal")
    b.box((0.0, 0, 0.7), (0.32, 0.03, 0.03), "Metal")
def MF_thrusters(b):
    b.box((0, 0.06, 0.02), (0.82, 0.14, 0.24), "Body")
    for s in (-1, 1):
        b.lathe([(0.1, 0.2), (0.15, 0.02), (0.22, -0.34)], 8, ["Metal", "Body"], centre=(s*0.27, 0.25, 0), cap_mats=("Metal", "Eye"))
        b.lathe([(0.165, -0.04), (0.165, 0.02)], 8, "Yellow", centre=(s*0.27, 0.25, 0))
def MF_tool(b):
    # a slag cannon: a ladle-fed barrel on the shoulder
    b.box((0, 0, 0.06), (0.3, 0.4, 0.12), "Metal")
    b.box((0, 0.05, 0.3), (0.44, 0.8, 0.4), "Yellow")
    b.box((0, 0.05, 0.515), (0.34, 0.6, 0.04), "Body")
    b.lathe([(0.14, 0.2), (0.18, 0.35)], 8, "Body", centre=(0, 0.3, 0.32))
    b.lathe([(0.12, 0.35), (0.12, 0.36)], 8, "Eye", centre=(0, 0.3, 0.32))
    b.lathe([(0.19, -0.35), (0.19, -0.6), (0.14, -0.6), (0.14, -1.35), (0.19, -1.35), (0.19, -1.62)], 8, ["Body", "Metal", "Metal", "Metal", "Body"], axis='Y', centre=(0, 0, 0.3), rot=D(22.5))
    b.lathe([(0.13, -1.6), (0.07, -1.63)], 8, "Eye", axis='Y', centre=(0, 0, 0.3), rot=D(22.5))
    for y in (-0.8, -1.0, -1.2): b.lathe([(0.16, y-0.03), (0.16, y+0.03)], 8, "Yellow", axis='Y', centre=(0, 0, 0.3), rot=D(22.5))
def build_F4(budget=12000):
    N = "Factory_F4"; P = N+"_"; kids = [(P+"Head", (0, -0.1, 2.64), MF_head)]
    for tag, s in (("L", 1), ("R", -1)):
        kids += [(P+"Leg_"+tag, (s*0.45, 0, 1.45), MF_thigh(s)), (P+"Shin_"+tag, (s*0.45, -0.35, 0.95), MF_shin(s), P+"Leg_"+tag),
                 (P+"Arm_"+tag, (s*0.84, 0, 2.36), MF_arm(s)), (P+"Forearm_"+tag, (s*0.84, 0, 1.66), MF_fore(s), P+"Arm_"+tag)]
    kids += [(P+"Tank", (0, 0.43, 2.2), MF_tank), (P+"Antenna", (-0.8, 0.25, 3.06), MF_antenna), (P+"Wheels", (0, 0.275, 1.5), MF_thrusters), (P+"Tool", (0.8, 0.1, 3.06), MF_tool)]
    return model(N, MF_root, kids, budget, "Robots/Factory/Factory_F4", empties=[(P+"Slot_L", P+"Forearm_L", (0, -1.04, 0)), (P+"Slot_R", P+"Forearm_R", (0, -1.04, 0)), (P+"Muzzle", P+"Tool", (0, -1.65, 0.3))])
