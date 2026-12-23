# Robovore 1.3: factory props, built with the project's Builder (rai_lib / rai_mats).
# Blender axes: front of a prop is -Y, up is +Z, origin on the floor at the middle of its footprint.
# Exported to Assets/RogueAI/Models/Props/<name>.fbx; prefabs live in Resources/Models/Props.

def DeliveryTruck(b):
    # A box truck backed up to the dock: cab at -Y (front), cargo box behind, roller door at +Y.
    for sx in (-1, 1):
        for y in (-1.95, 0.9, 1.75):
            b.lathe([(0.42, -0.14), (0.42, 0.14)], 12, "Rubber", axis='X', centre=(sx * 1.0, y, 0.42))
            b.lathe([(0.22, -0.15), (0.22, 0.15)], 8, "Metal", axis='X', centre=(sx * 1.0, y, 0.42))
    b.box((0, 0, 0.72), (1.9, 5.6, 0.22), "Body")                           # chassis
    b.box((0, -2.05, 1.45), (2.2, 1.5, 1.5), "Yellow", taper=0.92)          # cab
    b.box((0, -2.81, 1.62), (1.9, 0.04, 0.72), "Screen")                     # windscreen
    b.box((0, -2.83, 0.98), (2.1, 0.08, 0.36), "Body")                       # grille / bumper
    for sx in (-1, 1):
        b.box((sx * 0.78, -2.86, 1.08), (0.3, 0.03, 0.14), "Eye")            # headlights
        b.box((sx * 1.12, -2.0, 1.75), (0.04, 0.9, 0.5), "Screen")           # side windows
        b.box((sx * 1.22, -2.55, 1.9), (0.12, 0.08, 0.3), "Metal")           # mirrors
    b.box((0, -2.05, 2.24), (1.6, 0.9, 0.08), "Body")                        # cab roof
    b.box((0, 0.95, 2.0), (2.36, 4.0, 2.3), "Shell")                         # cargo box
    for i in range(7): b.box((0, -0.95 + i * 0.63, 2.0), (2.4, 0.06, 2.32), "Metal")  # ribs
    b.box((0, 2.96, 1.95), (2.1, 0.04, 2.0), "Metal")                        # roller door
    for i in range(9): b.box((0, 2.985, 1.0 + i * 0.22), (2.0, 0.02, 0.04), "Body")
    for sx in (-1, 1): b.box((sx * 1.0, 2.99, 1.95), (0.08, 0.06, 2.1), "Yellow")
    for i in range(8): b.box((-0.95 + i * 0.27, 2.97, 0.86), (0.135, 0.06, 0.12), "Yellow" if i % 2 == 0 else "Rubber")
    b.box((0, -0.2, 3.17), (1.4, 0.6, 0.04), "Body")                         # company plate
    for sx in (-1, 1): b.box((sx * 1.19, 1.0, 2.25), (0.02, 2.6, 0.5), "Red")  # side stripe

def ConveyorBelt(b):
    # Two metres of belt, running along X (it tiles end to end). Legs, rails, rollers.
    b.box((0, 0, 0.78), (2.0, 0.9, 0.06), "Rubber")                          # the belt
    for i in range(8): b.box((-0.875 + i * 0.25, 0, 0.812), (0.04, 0.86, 0.006), "Body")  # belt joints
    for sy in (-1, 1):
        b.box((0, sy * 0.5, 0.78), (2.0, 0.1, 0.2), "Yellow")                # side rails
        b.box((0, sy * 0.55, 0.9), (2.0, 0.03, 0.05), "Metal")
        for sx in (-1, 1):
            b.box((sx * 0.8, sy * 0.4, 0.34), (0.08, 0.08, 0.68), "Metal")    # legs
            b.box((sx * 0.8, sy * 0.4, 0.03), (0.2, 0.2, 0.06), "Body")
    for sx in (-1, 1): b.box((sx * 0.8, 0, 0.18), (0.06, 0.82, 0.06), "Metal")
    b.box((0, -0.56, 0.6), (0.28, 0.06, 0.16), "Body")                        # motor box
    b.box((0, -0.595, 0.62), (0.12, 0.012, 0.05), "Signal")

def SprayBooth(b):
    # A paint booth open to the front (-Y): back and side walls, roof with filters, a nozzle arm.
    b.box((0, 0, 0.03), (3.0, 3.0, 0.06), "Body")                            # grated floor
    for i in range(6): b.box((-1.25 + i * 0.5, 0, 0.065), (0.06, 2.8, 0.01), "Metal")
    b.box((0, 1.45, 1.3), (3.0, 0.1, 2.6), "Shell")                          # back wall
    for sx in (-1, 1):
        b.box((sx * 1.45, 0.05, 1.3), (0.1, 2.9, 2.6), "Shell")              # side walls
        b.box((sx * 1.45, -1.45, 1.3), (0.2, 0.12, 2.64), "Yellow")          # front posts
        for i in range(5): b.box((sx * 1.56, -1.455, 0.2 + i * 0.5), (0.02, 0.122, 0.24), "Rubber")
    b.box((0, 0, 2.66), (3.1, 3.1, 0.12), "Body")                            # roof
    for sx in (-1, 1):
        for sy in (-1, 1): b.box((sx * 0.7, sy * 0.7, 2.73), (1.0, 1.0, 0.04), "Metal")  # filters
    b.box((0, -1.46, 2.45), (2.8, 0.06, 0.28), "Body")                        # header
    b.box((0, -1.495, 2.45), (1.6, 0.012, 0.14), "Signal")
    b.box((0.9, 1.38, 1.4), (0.5, 0.06, 0.7), "Body")                         # control panel
    b.box((0.9, 1.345, 1.5), (0.36, 0.012, 0.3), "Screen")
    b.box((-0.4, 0.6, 2.35), (0.08, 1.6, 0.08), "Metal")                       # nozzle rail
    b.box((-0.4, 0.0, 2.0), (0.06, 0.06, 0.7), "Metal")                        # nozzle drop
    b.box((-0.4, -0.06, 1.62), (0.14, 0.2, 0.12), "Red")                       # spray head
    for i in range(3): b.box((-1.38, 0.9 - i * 0.5, 0.35), (0.04, 0.3, 0.2), ["Red", "Green", "Yellow"][i])  # paint lines

def HydraulicPress(b):
    # A press frame: base with the bed, four columns, a crown with the cylinder. The ram is its own prop.
    b.box((0, 0, 0.25), (2.6, 2.0, 0.5), "Body")                              # base
    b.box((0, 0, 0.55), (1.8, 1.5, 0.1), "Metal")                             # bed
    for i in range(6): b.box((-0.75 + i * 0.3, -0.76, 0.56), (0.15, 0.02, 0.08), "Yellow" if i % 2 == 0 else "Rubber")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * 1.05, sy * 0.75, 1.75), (0.26, 0.26, 2.5), "Yellow")  # columns
            b.box((sx * 1.05, sy * 0.75, 0.6), (0.34, 0.34, 0.2), "Body")
    b.box((0, 0, 3.15), (2.6, 2.0, 0.5), "Yellow")                             # crown
    b.box((0, -1.01, 3.15), (1.6, 0.02, 0.24), "Body")
    b.lathe([(0.38, 3.4), (0.38, 3.9), (0.3, 4.0)], 12, ["Metal", "Body"])     # cylinder
    b.lathe([(0.08, 3.9), (0.08, 4.2)], 6, "Metal", centre=(0.5, 0.3, 0))      # hose stub
    b.box((1.45, -0.6, 1.0), (0.3, 0.5, 0.9), "Body")                          # control post
    b.box((1.45, -0.86, 1.25), (0.22, 0.02, 0.3), "Screen")
    b.box((1.45, -0.87, 0.95), (0.1, 0.02, 0.1), "Red")
    b.box((1.45, -0.87, 0.8), (0.1, 0.02, 0.1), "Green")

def PressRam(b):
    # The moving head of the press: a slab under a guide block. The game lifts and drops it.
    b.box((0, 0, 0.18), (1.7, 1.4, 0.36), "Metal")
    b.box((0, 0, 0.5), (1.2, 1.0, 0.3), "Body")
    b.lathe([(0.2, 0.65), (0.2, 1.4)], 10, "Metal")
    for sx in (-1, 1): b.box((sx * 0.78, -0.71, 0.18), (0.14, 0.02, 0.36), "Yellow")

def SheetStack(b):
    # Sheet metal stacked on a pallet, banded.
    b.box((0, 0, 0.07), (1.6, 1.2, 0.14), "Wood")
    for sx in (-0.6, 0, 0.6): b.box((sx, 0, 0.03), (0.14, 1.2, 0.06), "Wood")
    for i in range(10): b.box((0.01 * (i % 3), 0.008 * (i % 2), 0.17 + i * 0.05), (1.5, 1.1, 0.045), "Metal" if i % 2 == 0 else "Shell")
    for sx in (-0.45, 0.45): b.box((sx, 0, 0.42), (0.05, 1.13, 0.56), "Rubber")
    b.box((0, -0.56, 0.4), (0.3, 0.02, 0.16), "Yellow")

def RobotRack(b):
    # An assembly rack holding a half-built robot: frame, a torso shell, an arm, cables.
    for sx in (-1, 1):
        b.box((sx * 0.95, 0, 0.04), (0.3, 1.1, 0.08), "Body")
        b.box((sx * 0.95, 0.35, 1.2), (0.14, 0.14, 2.3), "Yellow")
    b.box((0, 0.35, 2.3), (2.05, 0.18, 0.16), "Yellow")                        # top beam
    b.box((0, 0.35, 2.15), (0.12, 0.12, 0.2), "Metal")                         # hook
    b.box((0, 0.1, 1.45), (0.7, 0.5, 0.65), "Tint", taper=1.1)                 # torso shell
    b.box((0, -0.16, 1.5), (0.4, 0.02, 0.28), "Body")
    b.box((0, -0.17, 1.55), (0.24, 0.012, 0.06), "Eye")
    b.lathe([(0.1, 0.9), (0.1, 1.12)], 8, "Metal", centre=(0, 0.1, 0))          # waist
    b.box((0, 0.1, 0.84), (0.5, 0.36, 0.14), "Body")                            # hips
    b.box((-0.46, 0.1, 1.55), (0.18, 0.2, 0.18), "Body")                         # shoulder
    b.box((-0.48, 0.1, 1.2), (0.12, 0.14, 0.5), "Tint")                          # arm, no hand yet
    b.box((0.42, 0.12, 1.66), (0.06, 0.06, 0.28), "Red")                         # loose cables
    b.box((0.36, 0.12, 1.4), (0.05, 0.05, 0.3), "Green")
    b.box((0, 0.3, 0.45), (1.6, 0.06, 0.06), "Metal")
    b.box((0.55, -0.1, 0.25), (0.4, 0.35, 0.5), "Body")                          # parts crate
    b.box((0.55, -0.28, 0.28), (0.3, 0.012, 0.12), "Yellow")

FACTORY_SPEC = [
    ("DeliveryTruck", 2.5, 6.0, 3.2, 1600),
    ("ConveyorBelt", 2.0, 1.2, 0.95, 400),
    ("SprayBooth", 3.2, 3.2, 2.8, 900),
    ("HydraulicPress", 3.0, 2.2, 4.2, 900),
    ("PressRam", 1.7, 1.4, 1.4, 250),
    ("SheetStack", 1.6, 1.2, 0.7, 300),
    ("RobotRack", 2.2, 1.1, 2.4, 700),
]

def build_factory_props(only=None):
    out = {}
    for n, sx, sy, h, bud in FACTORY_SPEC:
        if only and n not in only: continue
        out[n] = make(n, globals()[n], bud, "Props/" + n)
    return out
