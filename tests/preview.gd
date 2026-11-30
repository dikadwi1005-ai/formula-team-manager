extends SceneTree
# Optional graphical smoke test on a real OpenGL display (not part of APK).
func _initialize() -> void:
	call_deferred("run")

func capture(name: String) -> void:
	await process_frame
	await RenderingServer.frame_post_draw
	var img:=root.get_texture().get_image()
	if img==null or img.is_empty():
		push_error("Unable to capture "+name)
		return
	var path:=ProjectSettings.globalize_path("res://build/"+name+".png")
	print("Preview: "+path+" result="+str(img.save_png(path)))

func run() -> void:
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path("res://build"))
	root.size=Vector2i(1280,720)
	var scene=load("res://main.tscn").instantiate()
	scene.save_path="user://preview-career.json"
	scene.audio_on=false
	root.add_child(scene)
	await process_frame
	scene._choose_track(5)
	await capture("preview-team-hq")
	scene._show_calendar()
	await capture("preview-calendar")
	for c in scene.ui.get_children():
		if c!=scene.home_panel and c!=scene.race_panel: c.queue_free()
	await process_frame
	scene._start_race()
	scene.world.camera_mode=0
	for i in range(900):
		scene.sim.tick(0.05)
		if scene.sim.clock>10.0 and scene.world.corner_speed(scene.sim.cars[6].d+28.0)<0.70: break
	scene.paused=true
	scene.world.render_race(scene.sim,0.5)
	scene._update_race()
	await capture("preview-bahrain")
	scene._show_home()
	scene._choose_track(9)
	scene._start_race()
	scene.world.camera_mode=0
	for i in range(900):
		scene.sim.tick(0.05)
		if scene.sim.clock>10.0 and scene.world.corner_speed(scene.sim.cars[6].d+28.0)<0.72: break
	scene.paused=true
	scene.world.render_race(scene.sim,0.5)
	scene._update_race()
	await capture("preview-monaco")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(scene.save_path))
	quit()
