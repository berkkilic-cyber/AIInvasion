# Build 12: the collector drone that flies beside the robot (bought with memory cores).
# Origin on its underside, forward -Y, up Z. Children: four rotors (_Spin_1..4) and the
# scrap in its open hopper (_Fill, pivot on the hopper floor: the game scales its height).
def SD_root(b):
    # the hopper: an open-top bin the scrap drops into
    b.box((0,0,0.045),(0.34,0.34,0.03),"Body")
    for s in (-1,1):
        b.box((0,s*0.16,0.15),(0.34,0.024,0.18),"Tank")
        b.box((s*0.16,0,0.15),(0.024,0.296,0.18),"Tank")
        b.box((0,s*0.16,0.247),(0.36,0.04,0.016),"Yellow")
        b.box((s*0.16,0,0.247),(0.04,0.28,0.016),"Yellow")
    for sx in (-1,1):
        for sy in (-1,1):
            b.box((sx*0.165,sy*0.165,0.14),(0.05,0.05,0.22),"Body")
    # skids
    for s in (-1,1):
        b.box((s*0.11,0,0.015),(0.03,0.30,0.03),"Metal")
    # arms out to the four rotors, each in its guard ring
    for k in range(4):
        M = Rz(D(45+90*k))
        b.box((0.33,0,0.165),(0.22,0.04,0.035),"Metal",M=M)
        b.box((0.26,0,0.165),(0.05,0.05,0.045),"Body",M=M)
        b.lathe([(0.04,0.13),(0.04,0.195)],6,"Body",centre=(0.42,0,0),M=M)
        b.arc(0.15,0.172,0.15,0.18,0,2*math.pi,10,"Shell",M=M@T((0.42,0,0)))
    # the head: a small camera pod looking forward
    b.box((0,-0.225,0.15),(0.18,0.10,0.13),"Shell",taper=0.85)
    b.box((0,-0.278,0.15),(0.12,0.012,0.045),"Screen")
    b.box((-0.03,-0.286,0.15),(0.03,0.008,0.03),"Signal")
    b.box((0.03,-0.286,0.15),(0.03,0.008,0.03),"Signal")
    # tail: aerial and a status light
    b.box((0,0.215,0.14),(0.12,0.07,0.09),"Body",taper=0.85)
    b.lathe([(0.01,0.185),(0.007,0.34)],4,"Metal",centre=(0.035,0.22,0))
    b.box((0.035,0.22,0.345),(0.028,0.028,0.028),"Green")
    b.box((-0.03,0.253,0.14),(0.04,0.008,0.03),"Signal")

def SD_spin(b):
    for k in range(2): b.box((0,0,0),(0.27,0.04,0.01),"Metal",M=Rz(D(90*k)))
    b.lathe([(0.03,-0.012),(0.03,0.018)],6,"Signal")

def SD_fill(b):
    # a heap of scrap, in the tint material so the game paints it the rank's colour
    b.box((0,0,0.075),(0.29,0.29,0.15),"Tint")
    b.box((-0.06,0.05,0.165),(0.12,0.11,0.035),"Tint",M=None)
    b.box((0.07,-0.06,0.162),(0.10,0.09,0.03),"Metal")
    b.box((0.06,0.08,0.158),(0.07,0.06,0.022),"Tint")
    b.box((-0.07,-0.07,0.158),(0.06,0.08,0.022),"Yellow")

def build_scrap_drone():
    rot = [("ScrapDrone_Spin_%d" % (k+1), (0.42*math.cos(D(45+90*k)), 0.42*math.sin(D(45+90*k)), 0.2), SD_spin) for k in range(4)]
    return model("ScrapDrone", SD_root, rot + [("ScrapDrone_Fill",(0,0,0.06),SD_fill)], 900, "ScrapDrone", cull=False)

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
