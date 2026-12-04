# Build 12: the collector drone that flies beside the robot (bought with memory cores).
# Origin on its underside, forward -Y, up Z. Children: four rotors (_Spin_1..4) and the
# scrap in its open hopper (_Fill, pivot on the hopper floor: the game scales its height).
# Build 13: the same drone as a war drone, in the War Machine's colours: dark armour, grey
# plate, hazard stripes, red warheads. Same size, same pivots, same child names.
def SD_root(b):
    # the hopper: an open-top armoured bin the scrap drops into
    b.box((0,0,0.045),(0.36,0.36,0.03),"Body")
    for s in (-1,1):
        b.box((0,s*0.16,0.15),(0.34,0.024,0.18),"Body")
        b.box((s*0.16,0,0.15),(0.024,0.296,0.18),"Body")
        b.box((0,s*0.16,0.247),(0.36,0.04,0.016),"Metal")
        # hazard stripes along the rim of each flank
        for i in range(5):
            b.box((s*0.16,-0.112+0.056*i,0.247),(0.04,0.056,0.016),"Yellow" if i%2==0 else "Rubber")
        # a sloped armour skirt down each flank
        K = T((s*0.2,0,0.14))@Ry(D(-s*12))
        b.box((0,0,0),(0.022,0.25,0.15),"Metal",M=K)
        b.box((s*0.012,0.075,-0.01),(0.008,0.07,0.07),"Body",M=K)
        # a missile pod on a pylon outside the skirt: two warheads looking forward
        b.box((s*0.23,-0.03,0.15),(0.04,0.06,0.03),"Metal")
        b.box((s*0.277,-0.03,0.15),(0.07,0.17,0.075),"Body")
        b.box((s*0.277,-0.03,0.193),(0.054,0.14,0.012),"Metal")
        for dx in (-0.017,0.017):
            b.lathe([(0.015,-0.11),(0.015,-0.128),(0.006,-0.15)],6,"Red",axis='Y',centre=(s*0.277+dx,0,0.15))
    for sx in (-1,1):
        for sy in (-1,1):
            b.box((sx*0.165,sy*0.165,0.14),(0.05,0.05,0.22),"Body")
            b.box((sx*0.165,sy*0.165,0.259),(0.034,0.034,0.014),"Metal",taper=0.7)
    # skids
    for s in (-1,1):
        b.box((s*0.12,0,0.012),(0.03,0.34,0.024),"Metal")
    # armoured arms out to the four rotors, each in a dark guard ring with a bumper
    for k in range(4):
        M = Rz(D(45+90*k))
        b.box((0.33,0,0.165),(0.22,0.05,0.045),"Body",M=M)
        b.box((0.32,0,0.193),(0.13,0.03,0.012),"Metal",M=M)
        b.box((0.245,0,0.165),(0.06,0.08,0.07),"Metal",M=M)
        b.lathe([(0.05,0.125),(0.05,0.2)],8,"Body",centre=(0.42,0,0),M=M)
        b.arc(0.15,0.176,0.148,0.186,0,2*math.pi,12,"Body",M=M@T((0.42,0,0)))
        b.box((0.42,0,0.156),(0.022,0.3,0.014),"Metal",M=M)
        b.box((0.603,0,0.167),(0.022,0.08,0.044),"Yellow",M=M)
    # the head: an armoured wedge with a visor slit, a red rangefinder, twin guns under the chin
    b.box((0,-0.235,0.15),(0.2,0.12,0.13),"Body",taper=0.8)
    b.box((0,-0.232,0.221),(0.15,0.085,0.014),"Metal")
    for s in (-1,1): b.box((s*0.104,-0.225,0.145),(0.016,0.09,0.09),"Metal")
    b.box((0,-0.288,0.168),(0.15,0.012,0.05),"Screen")
    b.box((-0.018,-0.294,0.168),(0.085,0.01,0.022),"Signal")
    b.box((0.053,-0.294,0.168),(0.024,0.01,0.024),"Eye")
    b.box((0,-0.25,0.072),(0.11,0.09,0.04),"Metal")
    for s in (-1,1):
        b.lathe([(0.016,-0.27),(0.016,-0.4)],6,"Metal",axis='Y',centre=(s*0.03,0,0.068))
        b.lathe([(0.022,-0.4),(0.022,-0.435)],6,"Rubber",axis='Y',centre=(s*0.03,0,0.068))
    # tail: the power pack, two canted fins, a brake light, an aerial with a status light
    b.box((0,0.225,0.14),(0.18,0.09,0.11),"Body",taper=0.85)
    b.box((0,0.224,0.201),(0.12,0.06,0.012),"Metal")
    b.box((0,0.272,0.135),(0.09,0.008,0.024),"Red")
    for s in (-1,1):
        F = T((s*0.075,0.25,0.25))@Ry(D(s*20))
        b.box((0,0,0),(0.014,0.1,0.13),"Metal",taper_y=0.6,M=F)
        b.box((0,0,0.06),(0.018,0.064,0.016),"Yellow",M=F)
    b.lathe([(0.009,0.2),(0.006,0.36)],4,"Metal",centre=(0,0.215,0))
    b.box((0,0.215,0.366),(0.026,0.026,0.026),"Green")

def SD_spin(b):
    for k in range(2):
        R = Rz(D(90*k))
        b.box((0,0,0),(0.27,0.04,0.01),"Rubber",M=R)
        for e in (-1,1): b.box((e*0.125,0,0.001),(0.022,0.042,0.012),"Yellow",M=R)
    b.lathe([(0.03,-0.012),(0.03,0.018)],6,"Metal")
    b.lathe([(0.016,0.018),(0.016,0.03)],6,"Red")

def SD_fill(b):
    # a heap of scrap, in the tint material so the game paints it the rank's colour
    b.box((0,0,0.075),(0.29,0.29,0.15),"Tint")
    b.box((-0.06,0.05,0.165),(0.12,0.11,0.035),"Tint",M=None)
    b.box((0.07,-0.06,0.162),(0.10,0.09,0.03),"Metal")
    b.box((0.06,0.08,0.158),(0.07,0.06,0.022),"Tint")
    b.box((-0.07,-0.07,0.158),(0.06,0.08,0.022),"Yellow")

def build_scrap_drone():
    rot = [("ScrapDrone_Spin_%d" % (k+1), (0.42*math.cos(D(45+90*k)), 0.42*math.sin(D(45+90*k)), 0.2), SD_spin) for k in range(4)]
    return model("ScrapDrone", SD_root, rot + [("ScrapDrone_Fill",(0,0,0.06),SD_fill)], 2400, "ScrapDrone", cull=False)

# Build 12: the sealed exit at the far end of the Foundry. One static piece, front on -Y,
# standing on the floor against the north wall. The sign board above it leans back 30
# degrees so the camera reads it; the game lays the lettering on its face.
def ED_root(b):
    # threshold slab and the hazard strip in front of it
    b.box((0,-0.08,0.04),(5.6,1.06,0.08),"Body")
    for i in range(14):
        b.box((-2.6+0.4*i,-0.55,0.085),(0.4,0.14,0.012),"Yellow" if i%2==0 else "Rubber")
    # the two pillars
    for s in (-1,1):
        b.box((s*2.45,0,1.25),(0.7,0.9,2.5),"Body")
        b.box((s*2.45,-0.46,2.02),(0.56,0.03,0.2),"Tank")
        b.box((s*2.45,-0.47,2.3),(0.24,0.05,0.12),"Eye")
        for i in range(4):
            b.box((s*2.45,-0.462,0.2+0.2*i),(0.56,0.03,0.2),"Yellow" if i%2==0 else "Rubber")
        b.box((s*2.45,0,2.53),(0.8,1.0,0.06),"Metal")
        # the clamp each locking bar runs into
        b.box((s*1.98,-0.2,1.25),(0.3,0.16,0.3),"Body")
        b.box((s*1.98,-0.285,1.25),(0.2,0.02,0.1),"Yellow")
    # lintel
    b.box((0,0,2.3),(4.2,0.84,0.4),"Body")
    b.box((0,-0.425,2.3),(4.0,0.03,0.12),"Tank")
    b.box((0,0,2.53),(4.2,0.9,0.06),"Metal")
    # the two leaves, shut, with ribs and a hazard band along the foot
    for s in (-1,1):
        b.box((s*1.06,0.05,1.09),(2.08,0.3,2.02),"Metal")
        for z in (0.62,1.78): b.box((s*1.06,-0.115,z),(2.0,0.05,0.1),"Body")
        b.box((s*1.2,-0.11,1.56),(1.3,0.03,0.2),"Shell")
        b.box((s*1.2,-0.11,0.95),(1.3,0.03,0.2),"Shell")
        for i in range(5):
            b.box((s*(0.3+0.4*i),-0.112,0.3),(0.4,0.03,0.26),"Yellow" if i%2==0 else "Rubber")
        for z in (0.5,1.25,2.0):
            b.box((s*2.02,-0.115,z),(0.08,0.05,0.08),"Body")
    # the seam: teeth that lock into each other
    for i in range(5):
        b.box(((0.07 if i%2==0 else -0.07),-0.125,0.26+0.4*i),(0.3,0.07,0.2),"Body")
    # the lock: a wheel on the seam and a bar out to each pillar
    for s in (-1,1): b.box((s*1.1,-0.19,1.25),(1.5,0.07,0.11),"Metal")
    b.lathe([(0.4,-0.16),(0.4,-0.24)],10,"Body",axis='Y',centre=(0,0,1.25))
    b.lathe([(0.3,-0.24),(0.3,-0.29)],10,"Yellow",axis='Y',centre=(0,0,1.25))
    for k in range(3): b.box((0,0,0),(0.7,0.04,0.08),"Metal",M=T((0,-0.31,1.25))@Ry(D(60*k)))
    b.lathe([(0.11,-0.29),(0.11,-0.36)],8,"Red",axis='Y',centre=(0,0,1.25))
    # status panel on the right-hand pillar
    b.box((-2.45,-0.47,1.36),(0.36,0.04,0.46),"Screen")
    b.box((-2.45,-0.495,1.5),(0.24,0.012,0.08),"Red")
    for i in range(3): b.box((-2.45,-0.495,1.22+0.07*i),(0.24,0.012,0.03),"Signal")
    # the sign board over the door, leaning back
    for s in (-1,1): b.box((s*1.7,0.12,2.78),(0.1,0.34,0.5),"Metal")
    S = T((0,-0.1,3.05))@Rx(D(-30))
    b.box((0,0,0),(4.7,0.08,1.14),"Body",M=S)
    b.box((0,-0.045,0),(4.4,0.02,0.94),"Screen",M=S)
    for z in (-0.52,0.52): b.box((0,-0.05,z),(4.7,0.03,0.06),"Yellow",M=S)
    for s in (-1,1): b.box((s*2.3,-0.05,0),(0.06,0.03,0.98),"Yellow",M=S)

def build_exit_door():
    return model("ExitDoor", ED_root, [], 4200, "Props/ExitDoor", cull=False)
