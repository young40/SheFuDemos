extends Node3D

# Drives the faithful rebuild of Unity's PlayerExplosion.
#
# One GPUParticles3D per real Unity EmissionModule burst (part_x__bN), each
# one_shot + emitting=false, with `metadata/trigger_time` = the burst's timeN.
# A per-node SceneTreeTimer flips emitting=true at the right moment so the
# staggered waves survive the port.
#
# Why one-shot + emitting=true (NOT emit_particle):
#   GPUParticles3D.simulate() only advances while emitting==true. With
#   emitting=false + emit_particle(), particles render but NEVER move (frozen).
#   Setting emitting=true on a one_shot node fires the burst once and the sim
#   clock runs, so particles actually animate.

const CYCLE_LEN := 3.2   # seconds before the whole explosion repeats


func _ready() -> void:
	_collect_and_schedule()


func _collect_and_schedule() -> void:
	var count = 0
	for n in get_children():
		if n is GPUParticles3D and n.has_meta("trigger_time"):
			n.emitting = false
			var t = float(n.get_meta("trigger_time"))
			var timer = get_tree().create_timer(t)
			timer.timeout.connect(_fire.bind(n))
			count += 1
	print("CTRL _ready: scheduled %d burst nodes" % count)
	# Re-run the whole cycle after CYCLE_LEN.
	get_tree().create_timer(CYCLE_LEN).timeout.connect(_collect_and_schedule)


func _fire(node: GPUParticles3D) -> void:
	node.emitting = true
	print("FIRED %s" % node.name)
