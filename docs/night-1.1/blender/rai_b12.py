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
