# Robovore 1.3: the factory's wall kit. One wall block per 1 m cell (as the lab's kit), 1.3 m high:
# a dark plinth, red-brown brick courses with dark mortar, a steel coping; a steel column for every
# few cells; door posts in hazard stripes with a rank-coloured lamp. Origin on the floor, centre of the cell.

def _factory_mats():
    for short, col in (("Brick", (0.26, 0.075, 0.045, 1)), ("Concrete", (0.3, 0.29, 0.26, 1))):
        name = "RAI_" + short
        if name not in bpy.data.materials:
            m = bpy.data.materials["RAI_Wood"].copy(); m.name = name
            for n in m.node_tree.nodes:
                if n.type == "BSDF_PRINCIPLED": n.inputs["Base Color"].default_value = col
                if n.type == "RGB": n.outputs[0].default_value = col
        MAT[short] = bpy.data.materials[name]

def FactoryWall(b):
    b.box((0, 0, 0.06), (1.0, 1.0, 0.12), "Body")                          # plinth
    b.box((0, 0, 0.63), (0.9, 0.9, 1.02), "Body")                          # core (shows as mortar)
    z = 0.12
    for i in range(4):
        h = 0.235
        b.box((0, 0, z + h * 0.5 + 0.01), (1.0, 0.94, h - 0.02), "Brick")   # a brick course, full length along X
        z += h
    b.box((0, 0, 1.22), (1.0, 1.0, 0.1), "Metal")                          # coping
    b.box((0, 0, 1.28), (1.0, 0.7, 0.03), "Concrete")                      # the top seen from above

def FactoryWallPillar(b):
    FactoryWall(b)
    for s in (-1, 1):
        b.box((0, s * 0.5, 0.68), (0.34, 0.08, 1.36), "Metal")             # I-beam flange on each face
        b.box((0, s * 0.47, 0.68), (0.1, 0.06, 1.36), "Body")
        b.box((0, s * 0.53, 1.18), (0.3, 0.04, 0.08), "Yellow")
    b.box((0, 0, 1.33), (0.42, 1.12, 0.06), "Metal")                       # beam cap

def FactoryDoorPost(b):
    b.box((0, 0, 0.05), (1.16, 1.16, 0.1), "Body")
    b.box((0, 0, 0.85), (0.9, 0.9, 1.5), "Body")
    for i in range(6):                                                    # hazard wrap
        b.box((0, 0, 0.22 + i * 0.22), (0.94, 0.94, 0.11), "Yellow")
    b.box((0, 0, 1.65), (1.04, 1.04, 0.12), "Metal")
    b.box((0, 0, 1.78), (0.6, 0.6, 0.14), "TintGlow")                      # the rank lamp
    b.box((0, 0, 1.87), (0.66, 0.66, 0.04), "Metal")

FACTORY_WALLS = [("FactoryWall", 40), ("FactoryWallPillar", 120), ("FactoryDoorPost", 200)]

def build_factory_walls():
    _factory_mats()
    out = {}
    for n, bud in FACTORY_WALLS:
        out[n] = make(n, globals()[n], bud, "Building/Factory/" + n)
    return out
