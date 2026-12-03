extends SceneTree

var frames := 0

func _process(delta: float) -> bool:
    frames += 1
    if frames < 5:
        return false
    var scene = load("res://GameMain/Scenes/Menu.tscn")
    if scene == null:
        print("LOAD FAIL: Menu.tscn null")
        quit(1)
        return true
    var inst = scene.instantiate()
    root.add_child(inst)
    var pfx = inst.get_node_or_null("TowerLeft/EnergyPylonPfx")
    if pfx == null:
        print("PARTICLE MISSING: TowerLeft/EnergyPylonPfx not found")
        quit(1)
        return true
    print("PARTICLE OK: " + pfx.name)
    for child in pfx.get_children():
        print("  child: " + child.name + " type=" + child.get_class())
    quit(0)
    return true
