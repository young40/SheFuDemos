# One-off: load Level5.tscn, dump camera state (sync, no await).
extends SceneTree

var done := false
var frames := 0


func _process(_delta: float) -> bool:
	if done:
		return true
	frames += 1
	if frames < 3:
		return false
	done = true
	var ps: PackedScene = load("res://GameMain/Scenes/Level5.tscn")
	if ps == null:
		print("LOAD_FAIL")
		return true
	var inst := ps.instantiate()
	root.add_child(inst)
	var cam_input: Node = inst.get_node_or_null("GameCamera")
	if cam_input == null:
		print("NO GameCamera")
		return true
	print("authored=", cam_input.get("AuthoredCameraOffset"))
	print("yaw=", cam_input.get("YawDeg"), " minPitch=", cam_input.get("MinPitchDeg"), " maxPitch=", cam_input.get("MaxPitchDeg"))
	var cam := cam_input.get_node_or_null("Camera3D") as Camera3D
	if cam != null:
		print("camLocal=", cam.position, " camGlobal=", cam.global_position)
		print("camRotDeg=", cam.rotation_degrees)
	quit(0)
	return true
