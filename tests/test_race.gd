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
	for i in range(25000):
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
	check(not sim.queue_pit(6,99),"reject invalid tyre compound")
	check(sim.drs_uses>0,"DRS activated during a race")
	var battle:=RaceSim.new()
	battle.reset(5500.0,3,[0,1],0,48)
	for i in range(20):
		battle.cars[i].d=100.0+float(i)*185
		battle.cars[i].speed=70.0
	battle.cars[6].d=5600.0
	battle.cars[6].lap=1
	battle.cars[6].lane=0.0
	battle.cars[7].d=5621.0
	battle.cars[7].lap=1
	battle.cars[7].lane=0.0
	battle.cars[7].speed=60.0
	battle.cars[6].mode=2
	battle.cars[6].ers_mode=2
	battle.clock=120.0
	battle.tick(0.05)
	check(battle.cars[6].drs and battle.cars[6].battle,"within-one-second DRS and battle detection")
	check(battle.cars[6].cooldown>0 and absf(battle.cars[6].target_lane)>2.5,"overtake commits to an available adjacent lane")
	var managed:=RaceSim.new()
	managed.reset(5500.0,6,[1,1],0,18)
	managed.cars[6].mode=2
	managed.cars[7].mode=0
	for i in range(1000): managed.tick(0.05)
	check(managed.cars[6].temp>managed.cars[7].temp,"push pace raises tyre temperature")
	check(managed.cars[6].wear<managed.cars[7].wear,"push pace increases degradation")
	check(managed.cars[6].fuel<managed.cars[7].fuel,"push mode increases fuel use")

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
	check(absf(scene.world.track_length-5412.0)<30.0,"Bahrain telemetry circuit length")
	check(scene.world.catalog.size()==25 and scene.world.venue.survey,"24 calendar circuits plus Sepang")
	var surveyed:=0
	for meta in scene.world.catalog:
		var data:=FileAccess.get_file_as_bytes("res://assets/tracks/"+str(meta.key)+".venue.track")
		var v:Dictionary=JSON.parse_string(data.decompress_dynamic(8388608,FileAccess.COMPRESSION_GZIP).get_string_from_utf8())
		check(v.path.size()>1000 and v.terrain.nx>40 and v.terrain.ny>40,"Venue %s geometry packaged"%meta.key)
		if meta.survey: surveyed+=1
	check(surveyed==18,"18 elevation and OSM venues")
	check(scene.world.geographical_detail.size()==18 and scene.world.terrain_classes.size()==int(scene.world.terrain_data.nx)*int(scene.world.terrain_data.ny),"mapped landcover grid matches surveyed terrain")
	check(scene.world.cars[6].visible and not scene.world.cars[0].visible,"dedicated team HQ hero presentation")
	check(scene.world.speed_profile.size()>1000 and Array(scene.world.speed_profile).min()<40 and Array(scene.world.speed_profile).max()>90,"physics braking profile and straight speeds")
	check(scene.world.wheels[6].size()==4 and scene.world.tyre_rings[6].size()==4 and scene.world.wheels[0].size()==4,"2026 RB22 and F226 rigs and compound rings")
	check(scene.world.pit_offset(100.0)<-9.0 and scene.world.pit_offset(600.0)==0.0,"Bahrain mapped pit route rejoins race track")
	scene._start_race()
	check(scene.state=="race" and scene.paused and scene.race_panel.visible,"race opens at grid")
	check(scene.world.cars[0].visible and scene.world.cars[19].visible,"all entrants restored in race")
	scene._select_driver(7)
	check(scene.world.target_car==7 and scene.driver==7,"second driver selected")
	scene._set_speed(8)
	check(scene.speed_scale==8,"speed setting")
	scene._toggle_pause()
	check(not scene.paused,"green flag")
	for i in range(35000):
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
	scene._choose_track(1)
	check(scene.world.track_id==1 and absf(scene.world.track_length-5793.0)<30.0,"Monza telemetry circuit loads and replaces Bahrain")
	check(scene.map.course==scene.world.map_points,"minimap switches with the circuit")
	check(scene.world.pit_offset(100.0)<-7.5,"Monza mapped pit side")
	scene.lap_count=3
	scene._start_race()
	check(scene.sim.pit_exit==scene.world.pit_exit and scene.sim.length==scene.world.track_length,"selected track binds to simulation")
	scene.sim.queue_pit(6,2)
	for i in range(18000):
		scene.sim.tick(0.05)
		if scene.sim.complete: break
	check(scene.sim.complete and scene.sim.finished==20,"Monza full race completion")
	check(scene.sim.cars[6].stops==1 and scene.sim.cars[6].tyre==2 and scene.sim.cars[6].pit==0,"Monza serviced and exited pit lane")
	scene._show_home()

	scene._choose_track(9)
	check(scene.world.venue.buildings.size()>500 and scene.world.pit_entry<scene.world.pit_exit,"Monaco city geometry and non-wrapping pits")
	scene._start_race()
	scene.sim.queue_pit(6,2)
	for i in range(16000):
		scene.sim.tick(0.05)
		if scene.sim.complete: break
	check(scene.sim.complete and scene.sim.cars[6].stops==1,"Monaco non-wrapping pit stop and race finish")
	scene._show_home()
	var prev_aero:int=scene.aero
	scene._upgrade_car()
	check(scene.aero==prev_aero+1,"career spend upgrades car")
	print("TEST RESULT: %d passed, %d failed" % [checks-errors,errors])
	await process_frame
	DirAccess.remove_absolute(ProjectSettings.globalize_path(scene.save_path))
	scene.queue_free()
	await process_frame
	quit(1 if errors else 0)
