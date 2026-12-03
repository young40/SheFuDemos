# One-off tool: dump node tree of Enviro_Level_N instance.
# Usage: godot --headless --path . -s res://tools/dump_env_tree.gd -- level=3 ext=glb
extends SceneTree

var done := false


func _walk(node: Node, depth: int) -> void:
	var indent := "  ".repeat(depth)
	var extra := ""
	if node is MeshInstance3D:
		var m := node as MeshInstance3D
		var sc := 0
		if m.mesh != null:
			sc = m.mesh.get_surface_count()
		extra = " [MeshInstance3D surfaces=%d]" % sc
	print(indent + node.name + " (" + node.get_class() + ")" + extra)
	for child in node.get_children():
		_walk(child, depth + 1)


func _process(_delta: float) -> bool:
	if done:
		return true
	done = true

	var level := "1"
	var ext := "glb"
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("level="):
			level = arg.substr(6)
		elif arg.begins_with("ext="):
			ext = arg.substr(4)

	var path := "res://GameMain/Meshes/Enviro_Level_%s.%s" % [level, ext]
	var ps: PackedScene = load(path)
	if ps == null:
		print("LOAD_FAIL ", path)
		return true
	var inst := ps.instantiate()
	root.add_child(inst)
	_walk(inst, 0)
	quit(0)
	return true
