# One-off tool: dump tower GLB instance node tree + per-mesh AABBs.
# Usage: godot --headless --path . -s res://tools/inspect_tower_glb.gd -- name=EnergyPylon_L03
extends SceneTree

var done := false


func _collect(node: Node, depth: int, out: Array) -> void:
	var line := "%s%s (%s)" % ["  ".repeat(depth), node.name, node.get_class()]
	if node is Node3D:
		var t := (node as Node3D).transform
		line += " origin=%s x=%s y=%s z=%s" % [
			t.origin, t.basis.x, t.basis.y, t.basis.z]
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		var aabb_local: AABB = mi.get_aabb()
		# AABB in the GLB instance ROOT's local space (parent chain applied)
		var to_root := Transform3D.IDENTITY
		var walker: Node = mi
		while walker != null and walker is Node3D:
			to_root = (walker as Node3D).transform * to_root
			walker = walker.get_parent()
		var aabb_root := to_root * aabb_local
		var size := aabb_root.size
		line += "\n%s  MESH aabb_root center=(%.3f, %.3f, %.3f) size=(%.3f, %.3f, %.3f)" % [
			"  ".repeat(depth), aabb_root.get_center().x, aabb_root.get_center().y,
			aabb_root.get_center().z, size.x, size.y, size.z]
	out.append(line)
	for child in node.get_children():
		_collect(child, depth + 1, out)


func _process(_delta: float) -> bool:
	if done:
		return true
	done = true

	var name := "EnergyPylon_L03"
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("name="):
			name = arg.substr(5)

	var path := "res://GameMain/Meshes/%s.glb" % name
	var ps: PackedScene = load(path)
	if ps == null:
		print("LOAD_FAIL ", path)
		return true
	var inst := ps.instantiate()
	root.add_child(inst)
	var lines: Array = []
	_collect(inst, 0, lines)
	for l in lines:
		print(l)
	quit(0)
	return true
