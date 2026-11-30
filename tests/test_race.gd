extends SceneTree
var checks:=0
var errors:=0
func _initialize() -> void:
	call_deferred("run")
func check(v: bool, description: String) -> void:
	checks+=1
	if not v:
		errors+=1
		push_error("FAIL: "+description)
	else:
		print("PASS: "+description)
func run() -> void:
	var sim:=RaceSim.new()
	sim.reset(2378.0,6,[0,1],0,10)
	check(sim.cars.size()==20,"twenty drivers")
	check(sim.cars[6].tyre==0 and sim.cars[7].tyre==1,"starting compounds")
	check(sim.rank(6)==7 and sim.rank(7)==8,"grid order")
	check(sim.queue_pit(6,2),"queue hard tyres")
	check(sim.queue_pit(6,2) and sim.cars[6].pit==0,"cancel queued pit")
	check(not sim.queue_pit(0,2),"can't issue commands to rival")
	sim.queue_pit(6,2)
	sim.cars[6].mode=2
	sim.cars[6].ers_mode=2
	for i in range(600):
		sim.tick(0.05)
	check(sim.clock>29 and sim.cars[6].wear<100,"simulation advances and tyres wear")
	check(sim.cars[6].ers<70,"ERS deploy drains battery")
	check(sim.cars[6].fuel<72,"fuel consumed")
	for i in range(14000):
		sim.tick(0.05)
		if sim.complete: break
	check(sim.complete and sim.finished==20,"complete all twenty finishers")
	check(sim.cars[6].stops>=1 and sim.cars[6].tyre==2,"pit call services tyres")
	check(sim.order.size()==20 and sim.cars[sim.order[0]].finish==1,"finish classification")
	var points:=0
	for i in range(20):
		points+=sim.points_for(i)
	check(points==101,"constructor points allocated correctly")
	check(sim.order.duplicate().size()==20,"rank list complete")
	check(not sim.queue_pit(6,0),"can't pit after finish")
	var base:=RaceSim.new()
	var upgraded:=RaceSim.new()
	base.reset(2378.0,3,[1,1],0,12)
	upgraded.reset(2378.0,3,[1,1],6,12)
	for i in range(500):
		base.tick(0.05)
		upgraded.tick(0.05)
	check(upgraded.cars[6].d>base.cars[6].d,"development affects pace")
	var scene=load("res://main.tscn").instantiate()
	scene.save_path="user://test-career-%d.json" % Time.get_ticks_usec()
	root.add_child(scene)
	await process_frame
	check(scene.world.world_ready and scene.world.cars.size()==20,"real 3D world loads")
	check(scene.home_panel.visible and not scene.race_panel.visible,"career home opens")
	scene._start_race()
	check(scene.state=="race" and scene.paused and scene.race_panel.visible,"race opens at grid")
	scene._select_driver(7)
	check(scene.world.target_car==7 and scene.driver==7,"second driver selected")
	scene._set_speed(8)
	check(scene.speed_scale==8,"speed setting")
	scene._toggle_pause()
	check(not scene.paused,"green flag")
	for i in range(10000):
		scene.sim.tick(0.05)
		if scene.sim.complete: break
	check(scene.sim.complete,"track geometry full race completion")
	var before:int=scene.budget
	scene._show_results()
	check(scene.state=="result" and scene.budget>before,"results award revenue")
	var reward:int=scene.budget
	scene._show_results()
	check(scene.budget==reward,"result awards only once")
	scene._show_home()
	check(scene.home_panel.visible and scene.state=="home","returns to career")
	var prev_aero:int=scene.aero
	scene._upgrade_car()
	check(scene.aero==prev_aero+1,"career spend upgrades car")
	print("TEST RESULT: %d passed, %d failed" % [checks-errors,errors])
	await process_frame
	DirAccess.remove_absolute(ProjectSettings.globalize_path(scene.save_path))
	scene.queue_free()
	await process_frame
	quit(1 if errors else 0)
