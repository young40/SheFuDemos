# One-off tool: dump per-mesh AABB centers of the environment GLB.
# Usage: godot --headless --path . -s res://tools/measure_env.gd -- level=3
extends SceneTree

var done := false


func _collect_mesh_instances(node: Node, out: Array) -> void:
	if node is MeshInstance3D:
		out.append(node)
	for child in node.get_children():
		_collect_mesh_instances(child, out)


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
	var meshes: Array = []
	_collect_mesh_instances(inst, meshes)
	for mi in meshes:
		var m := mi as MeshInstance3D
		var aabb: AABB = m.global_transform * m.get_aabb()
		var size := aabb.size
		print("MESH %s center=(%.1f, %.1f, %.1f) size=(%.1f, %.1f, %.1f)" % [
			m.name, aabb.get_center().x, aabb.get_center().y, aabb.get_center().z,
			size.x, size.y, size.z])
	quit(0)
	return true
