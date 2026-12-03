# One-off: diagnose K11 - are PlacementArea grids sunk below terrain?
# For each PlacementArea: raycast straight down from high above (World layer
# only) to get the terrain surface height at the area center, compare with the
# area origin. Negative delta = grid visual (y+0.03..0.06) buried under terrain.
# Usage: godot --headless --path . -s res://tools/check_grid_depth.gd -- level=5
extends SceneTree

var frame := 0
var level := "5"
var inst: Node
var areas: Array = []


func _initialize() -> void:
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("level="):
			level = arg.substr(6)
	var ps: PackedScene = load("res://GameMain/Scenes/Level%s.tscn" % level)
	if ps == null:
		print("LOAD_FAIL")
		quit(1)
		return
	inst = ps.instantiate()
	root.add_child(inst)


func _process(_delta: float) -> bool:
	frame += 1
	if frame < 4:
		return false  # let physics & _Ready settle

	var space := root.get_world_3d().direct_space_state
	_collect(inst)
	print("Level%s: %d PlacementArea(s)" % [level, areas.size()])
	print("name        area_y   surface_y   delta(area-surface)")
	for a in areas:
		var pos: Vector3 = (a as Node3D).global_position
		var query := PhysicsRayQueryParameters3D.create(
			Vector3(pos.x, pos.y + 80.0, pos.z), Vector3(pos.x, pos.y - 80.0, pos.z), 1)
		var hit := space.intersect_ray(query)
		if hit.is_empty():
			print("%-10s  %6.2f   (no surface hit)" % [a.name, pos.y])
		else:
			var surf: float = (hit["position"] as Vector3).y
			var delta := pos.y - surf
			print("%-10s  %6.2f  %9.2f  %+7.2f%s" % [
				a.name, pos.y, surf, delta,
				"  <-- BURIED" if delta < 0.05 else ""])
	quit(0)
	return true


func _collect(node: Node, out: Array = areas) -> void:
	for child in node.get_children():
		if child is StaticBody3D and String(child.name).begins_with("Area") \
				and String(child.get_parent().name) == "PlacementGrid":
			out.append(child)
		_collect(child, out)
