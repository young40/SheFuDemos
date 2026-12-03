# One-off: check whether snake_case tscn props reach C# exports.
extends SceneTree

var done := false


func _process(_delta: float) -> bool:
	if done:
		return true
	done = true
	var ps: PackedScene = load("res://GameMain/Scenes/Level1.tscn")
	if ps == null:
		print("LOAD_FAIL")
		return true
	var inst := ps.instantiate()
	root.add_child(inst)
	await process_frame
	_dump(inst)
	quit(0)
	return true


func _dump(node: Node) -> void:
	if node.get_script() != null and node.get_class() == "StaticBody3D":
		print(node.name + " GW=" + str(node.get("GridWidth")) + " snake=" + str(node.get("grid_width")) + " CS=" + str(node.get("CellSize")))
	for child in node.get_children():
		_dump(child)
