# One-off tool: dump surface materials of Enviro_Level_N.
# Usage: godot --headless --path . -s res://tools/dump_env_materials.gd -- level=3 ext=glb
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
		if m.mesh == null:
			continue
		for s in m.mesh.get_surface_count():
			var mat := m.mesh.surface_get_material(s)
			if mat is StandardMaterial3D:
				var sm := mat as StandardMaterial3D
				print("MAT %s surf=%d albedo=%s cull=%s" % [
					m.name, s, sm.albedo_color, sm.cull_mode])
			else:
				var t := "null"
				if mat != null:
					t = mat.get_class()
				print("MAT %s surf=%d type=%s" % [m.name, s, t])
	quit(0)
	return true
