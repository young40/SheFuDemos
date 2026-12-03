# One-off: load Level3.tscn, check CameraInput authored offset + camera pose.
extends SceneTree

var done := false


func _process(_delta: float) -> bool:
	if done:
		return true
	done = true
	var ps: PackedScene = load("res://GameMain/Scenes/Level3.tscn")
	if ps == null:
		print("LOAD_FAIL")
		return true
	var inst := ps.instantiate()
	root.add_child(inst)
	await process_frame
	var cam_input: Node = inst.get_node_or_null("GameCamera")
	if cam_input == null:
		print("NO GameCamera")
		return true
	print("class=", cam_input.get_script() != null)
	print("authored_snake=", cam_input.get("authored_camera_offset"))
	print("authored_pascal=", cam_input.get("AuthoredCameraOffset"))
	print("autoPan=", cam_input.get("AutoPan"))
	var cam := cam_input.get_node_or_null("Camera3D") as Camera3D
	if cam != null:
		print("camPos=", cam.global_position)
		print("camRotDeg=", cam.rotation_degrees)
	quit(0)
	return true
