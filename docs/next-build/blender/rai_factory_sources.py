# Robovore 1.3: the factory's scrap sources, in place of the lab's furniture.
# Same footprint and height as the lab pieces they stand in for, so colliders and health bars still fit.
# Front is -Y. Tint parts take the rank colour, as on the lab's machines.

def WeldingStation(b):
    # Stands in for the Workstation (0.9 x 0.68, 1.31 tall): a welding bench with a fume hood and gas bottles.
    b.box((0, 0.05, 0.74), (0.88, 0.56, 0.06), "Metal")                       # steel bench top
    for sx in (-1, 1):
        for sy in (-1, 1): b.box((sx * 0.38, 0.05 + sy * 0.22, 0.36), (0.06, 0.06, 0.72), "Body")
    b.box((0, 0.05, 0.16), (0.82, 0.5, 0.04), "Body")                          # shelf
    b.box((-0.18, 0.05, 0.25), (0.36, 0.34, 0.14), "Tint")                     # the welder unit
    b.box((-0.18, -0.13, 0.27), (0.2, 0.012, 0.06), "Screen")
    b.box((-0.06, -0.13, 0.27), (0.03, 0.012, 0.03), "Signal")
    b.lathe([(0.075, 0.2), (0.075, 0.62), (0.04, 0.68), (0.02, 0.72)], 10, "Green", centre=(0.27, 0.12, 0))   # gas bottles
    b.lathe([(0.065, 0.2), (0.065, 0.56), (0.035, 0.62), (0.02, 0.66)], 10, "Red", centre=(0.14, 0.18, 0))
    b.box((0, 0.3, 1.0), (0.88, 0.06, 0.5), "Body")                            # back screen
    for i in range(4): b.box((-0.33 + i * 0.22, 0.27, 1.0), (0.11, 0.02, 0.5), "Yellow" if i % 2 == 0 else "Rubber")
    b.box((0, 0.12, 1.27), (0.8, 0.42, 0.08), "Tint", taper=0.85)             # fume hood
    b.box((0, 0.12, 1.21), (0.6, 0.3, 0.04), "Metal")
    b.box((0.1, -0.02, 0.79), (0.32, 0.2, 0.04), "Body")                        # a part being welded
    b.box((0.06, -0.02, 0.85), (0.08, 0.16, 0.08), "Tint")
    b.box((0.22, -0.06, 0.82), (0.02, 0.02, 0.05), "Eye")                       # the arc
    b.box((-0.3, -0.06, 0.79), (0.1, 0.18, 0.04), "Rubber")                     # torch

def PartsDispenser(b):
    # Stands in for the Vending Machine (0.83 x 0.63, 1.35 tall): a tool crib with bins of parts behind a mesh door.
    b.box((0, 0, 0.66), (0.8, 0.6, 1.24), "Tint")                               # cabinet
    b.box((0, 0, 1.3), (0.83, 0.63, 0.06), "Body")
    b.box((0, 0, 0.04), (0.83, 0.63, 0.08), "Body")
    b.box((-0.08, -0.305, 0.78), (0.58, 0.02, 0.92), "Body")                    # the window
    for row in range(4):
        for col in range(3):
            b.box((-0.25 + col * 0.17, -0.33, 0.42 + row * 0.22), (0.14, 0.04, 0.08),
                  ("Yellow", "Red", "Metal", "Green")[(row + col) % 4])         # bins of bolts, nuts, cable
        b.box((-0.08, -0.33, 0.37 + row * 0.22), (0.56, 0.04, 0.015), "Metal")
    for i in range(5): b.box((-0.34 + i * 0.13, -0.355, 0.78), (0.012, 0.01, 0.9), "Metal")   # mesh bars
    b.box((0.31, -0.305, 0.95), (0.14, 0.012, 0.18), "Screen")                  # badge reader
    b.box((0.31, -0.31, 0.75), (0.1, 0.01, 0.1), "Signal")
    b.box((0.31, -0.305, 0.45), (0.14, 0.012, 0.12), "Body")                    # dispense tray
    b.box((0, -0.31, 1.2), (0.7, 0.01, 0.09), "Yellow")                          # header stripe
    for i in range(6): b.box((-0.3 + i * 0.12, -0.315, 1.2), (0.05, 0.006, 0.09), "Rubber")

def PaintMixer(b):
    # Stands in for the Server Rack (0.74 square, 1.48 tall): a paint mixer, a drum clamped under its paddle.
    b.box((0, 0, 0.05), (0.74, 0.74, 0.1), "Body")                              # base
    b.box((0, 0.3, 0.74), (0.5, 0.12, 1.3), "Tint")                             # column
    b.box((0, 0.3, 1.42), (0.6, 0.5, 0.12), "Tint")
    b.box((0, -0.0, 1.32), (0.4, 0.5, 0.2), "Body")                             # motor head
    b.lathe([(0.12, 1.2), (0.14, 1.32)], 10, "Metal", centre=(0, 0.0, 0))
    b.lathe([(0.02, 0.5), (0.02, 1.2)], 6, "Metal", centre=(0, -0.05, 0))      # paddle shaft
    b.lathe([(0.27, 0.1), (0.27, 0.82), (0.25, 0.84)], 14, "Yellow", centre=(0, -0.05, 0))   # the drum
    b.lathe([(0.275, 0.3), (0.275, 0.34)], 14, "Body", centre=(0, -0.05, 0))
    b.lathe([(0.275, 0.6), (0.275, 0.64)], 14, "Body", centre=(0, -0.05, 0))
    b.lathe([(0.0, 0.845), (0.24, 0.845)], 14, "Red", centre=(0, -0.05, 0))                           # paint inside
    for sx in (-1, 1): b.box((sx * 0.3, -0.05, 0.5), (0.04, 0.1, 0.3), "Metal")  # clamps
    b.box((0.2, -0.24, 1.33), (0.16, 0.012, 0.1), "Screen")
    b.box((-0.15, -0.24, 1.33), (0.05, 0.012, 0.05), "Signal")
    b.box((0.3, -0.31, 0.18), (0.14, 0.1, 0.16), "Red")                         # a paint tin
    b.box((-0.28, -0.3, 0.14), (0.16, 0.12, 0.08), "Green")

FACTORY_SOURCES = [("WeldingStation", 1400), ("PartsDispenser", 1200), ("PaintMixer", 1300)]

def build_factory_sources():
    out = {}
    for n, bud in FACTORY_SOURCES:
        out[n] = make(n, globals()[n], bud, "Factory/" + n)
    return out
