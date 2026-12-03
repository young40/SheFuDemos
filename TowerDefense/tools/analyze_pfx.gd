extends SceneTree

# Analyzes particle frames (absolute path) for purple EnergyGainLightning
# pixels over the left-tower upper region. Run WITHOUT --path so the game
# autoload (GameEntry) does not boot. Usage:
#   godot --headless -s analyze_pfx.gd  [arg0=frame_dir]

func _process(delta: float) -> bool:
    var dir = "/Users/young40/Library/Application Support/Godot/app_userdata/TowerDefense/shots/particle_frames"
    # allow override via command line
    var args = OS.get_cmdline_user_args()
    if not args.is_empty():
        dir = args[0]

    print("frame\tpurple\tbright\tbright_lt")
    var printed_any = false
    for i in range(30):
        var p = dir + "/frame_%02d.png" % i
        if not FileAccess.file_exists(p):
            continue
        var img = Image.load_from_file(p)
        if img == null:
            print(i, "\tload_fail")
            continue
        img.convert(Image.FORMAT_RGB8)
        var purple = 0
        var bright = 0
        var bright_lt = 0
        var w = img.get_width()
        var h = img.get_height()
        var x1 = int(w * 0.45)
        var y1 = int(h * 0.65)
        for y in range(0, y1):
            for x in range(0, x1):
                var c = img.get_pixel(x, y)
                var r = c.r * 255.0
                var g = c.g * 255.0
                var b = c.b * 255.0
                if b > 140 and r > 110 and g < 130 and (b - g) > 60:
                    purple += 1
                var sumv = r + g + b
                if sumv > 600:
                    bright += 1
                if sumv > 500 and sumv <= 600:
                    bright_lt += 1
        print(i, "\t", purple, "\t", bright, "\t", bright_lt)
        printed_any = true

    if not printed_any:
        print("no frames found in: " + dir)
    quit(0)
    return true
