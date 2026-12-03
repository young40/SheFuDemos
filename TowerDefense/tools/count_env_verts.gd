# One-off tool: dump vertex counts of Enviro_Level_N meshes.
# Usage: godot --headless --path . -s res://tools/count_env_verts.gd -- level=3 ext=glb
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
	var total := 0
	for mi in meshes:
		var m := mi as MeshInstance3D
		var verts := 0
		var tris := 0
		if m.mesh != null:
			for i in m.mesh.get_surface_count():
				var arr := m.mesh.surface_get_arrays(i)
				if arr[Mesh.ARRAY_VERTEX] != null:
					verts += (arr[Mesh.ARRAY_VERTEX] as PackedVector3Array).size()
				var idx: PackedInt32Array = arr[Mesh.ARRAY_INDEX]
				if idx.size() > 0:
					tris += idx.size() / 3
		total += verts
		print("MESH %s v=%d tris=%d" % [m.name, verts, tris])
	print("TOTAL v=", total)
	quit(0)
	return true
