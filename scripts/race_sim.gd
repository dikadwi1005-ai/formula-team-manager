extends RefCounted
class_name RaceSim

const NAMES = ["A. Vale","R. Mercer","L. Sato","N. Costa","M. Rinaldi","J. Frost","D. Arman","K. Ayala","S. Weiss","T. Rhodes","E. Mori","F. Novak","I. Silva","H. Park","G. Laurent","C. Rossi","B. Singh","M. Reed","P. Voss","Y. Tan"]
const TEAMS = ["AUR","AUR","VEL","VEL","ORX","ORX","GFD","GFD","STR","STR","SBL","SBL","EON","EON","NVA","NVA","FLC","FLC","RGT","RGT"]
const COLORS = ["#f6a623","#f6a623","#d34740","#d34740","#386df3","#386df3","#38bccd","#38bccd","#1bb9a4","#1bb9a4","#a793ff","#a793ff","#dedfe2","#dedfe2","#ec7aab","#ec7aab","#398340","#398340","#b4a58e","#b4a58e"]
const TYRES = ["Soft","Medium","Hard"]
const TYRE_COLOR = ["#ff5554","#f5ce49","#f1f3ed"]
const POINTS = [25,18,15,12,10,8,6,4,2,1]
const MODE = ["Conserve","Balanced","Push"]
const ERS = ["Harvest","Neutral","Deploy"]
var cars: Array[Dictionary] = []
var order: Array[int] = []
var length: float = 2400.0
var laps: int = 6
var clock: float = 0.0
var complete: bool = false
var event: String = "The grid is ready. Start when you are."
var rng := RandomNumberGenerator.new()
var finished := 0
var curve: Callable
var lane_line: Callable
var lane_width: Callable
var pit_line: Callable
var drs_zone: Callable
var pit_entry := 0.0
var pit_exit := 0.0
var pit_span := 480.0
var fuel_start := 0.0
var fuel_per_lap := 0.0
var passes := 0
var drs_uses := 0
var upgrade := 0
var weather := "DRY"
var track_temp := 31

func reset(track_length: float, lap_count: int, start_tyres: Array, aero: int = 0, seed_value: int = 42) -> void:
	length = track_length
	laps = lap_count
	clock = 0
	finished = 0
	passes = 0
	drs_uses = 0
	complete = false
	event = "The grid is ready. Start when you are."
	rng.seed = seed_value
	upgrade = aero
	pit_entry=length-180.0
	pit_exit=300.0
	pit_span=480.0
	fuel_per_lap=length/1000.0*0.51
	fuel_start=laps*fuel_per_lap*1.12+2.4
	cars.clear()
	order.clear()
	for i in range(20):
		var tyre: int = int(start_tyres[i-6]) if i == 6 or i == 7 else (0 if i % 5 == 0 else (2 if i%7==0 else 1))
		cars.append({"id":i,"d":-float(floori(i/2.0))*9.0-4.0-float(i%2)*2.0,"lane":(-2.3 if i%2==0 else 2.3),"speed":0.0,"pace":float(1.018-i*0.00185+rng.randf_range(-0.004,0.004)),"skill":rng.randf_range(0.86,1.12),"attack":rng.randf_range(0.45,0.96),"tyre":tyre,"wear":100.0,"temp":79.0,"fuel":fuel_start,"ers":70.0,"mode":1,"ers_mode":1,"pit":0,"next_tyre":1,"pit_timer":0.0,"stops":0,"finish":0,"lap":0,"last_lap":0.0,"lap_start":0.0,"best":0.0,"status":"GRID","pit_hold":false,"drs":false,"battle":false,"cooldown":0.0,"pit_duration":0.0,"target_lane":0.0,"slip":0.0,"defend":false})
		order.append(i)

func bind_track(world: RaceWorld) -> void:
	curve=world.corner_speed
	lane_line=world.racing_lane
	lane_width=world.width_at
	pit_line=world.pit_offset
	drs_zone=world.drs_zone
	pit_entry=world.pit_entry
	pit_exit=world.pit_exit
	pit_span=world.pit_span

func is_player(i: int) -> bool:
	return i == 6 or i == 7

func queue_pit(i: int, compound: int) -> bool:
	if compound<0 or compound>=TYRES.size() or not is_player(i) or i<0 or i>=cars.size() or cars[i].finish>0 or cars[i].pit>=2:
		return false
	cars[i].pit = 0 if cars[i].pit==1 and cars[i].next_tyre==compound else 1
	cars[i].next_tyre=clampi(compound,0,2)
	event = "%s: %s" % [NAMES[i], "BOX THIS LAP • "+TYRES[compound] if cars[i].pit==1 else "Pit call cancelled"]
	return true

func rank(i: int) -> int:
	return order.find(i)+1

func points_for(i: int) -> int:
	var p := rank(i)-1
	return POINTS[p] if p>=0 and p<POINTS.size() else 0

func _wear_rate(compound: int) -> float:
	# Compress a full race's tyre strategy into short-format races.
	return [20.0,13.1,8.4][compound]*clampf(6.0/float(laps),0.10,1.65)

func _speed_fraction(d: float) -> float:
	return float(curve.call(d)) if curve.is_valid() else 1.0

func tick(dt: float) -> void:
	if complete: return
	clock += dt
	if clock<=dt+0.00001: event="Green flag • race under way"
	# Snapshot before calculating any car; no ID-based update advantage.
	var old_d := PackedFloat32Array()
	var old_lane := PackedFloat32Array()
	var old_speed := PackedFloat32Array()
	for c in cars:
		old_d.append(c.d)
		old_lane.append(c.lane)
		old_speed.append(c.speed)
	var previous := order.duplicate()
	for idx in range(cars.size()):
		var c: Dictionary=cars[idx]
		if c.finish>0: continue
		var pos:=fposmod(float(c.d),length)
		var speed_fraction:=_speed_fraction(c.d)
		var lead_idx:=-1
		var gap:=length
		var rear_idx:=-1
		var rear_gap:=length
		if c.pit<2:
			for other in range(cars.size()):
				if other==idx or cars[other].pit>=2 or cars[other].finish>0: continue
				var front:=fposmod(old_d[other]-old_d[idx],length)
				if front>0.01 and front<gap:
					gap=front
					lead_idx=other
				var back:=fposmod(old_d[idx]-old_d[other],length)
				if back>0.01 and back<rear_gap:
					rear_gap=back
					rear_idx=other
		c.battle=gap<22.0
		c.defend=rear_gap<17.0
		c.cooldown=maxf(0.0,c.cooldown-dt)
		if not is_player(idx):
			var remaining:int=laps-c.lap-1
			var anticipated:float=c.wear-_wear_rate(c.tyre)*(1.0-pos/length)
			if remaining>0 and c.pit==0 and c.lap>0:
				# Independent opponent strategy: compare expected remaining time for a stop
				# against keeping the current tyres, including pit loss and traffic.
				var wear_rate:=_wear_rate(c.tyre)
				var projected:=anticipated-wear_rate*remaining
				var worn_penalty:=maxf(0.0,48.0-(anticipated+projected)*0.5)*0.33*remaining
				var pit_loss:=maxf(11.0,pit_span/22.22-pit_span/58.0+3.1)
				var chosen_tyre:=2
				var best_cost:=INF
				for compound in range(3):
					var ending:=100.0-_wear_rate(compound)*remaining
					var fresh_penalty:=maxf(0.0,48.0-(100.0+ending)*0.5)*0.33*remaining
					var performance_cost:=float(compound)*1.2*remaining
					var cost:=fresh_penalty+performance_cost
					if cost<best_cost:
						best_cost=cost
						chosen_tyre=compound
				var undercut:bool=lead_idx>=0 and gap<65 and cars[lead_idx].wear>c.wear+8.0
				var in_window:=fposmod(pos-pit_entry,length)>length-280.0
				var stop_now:=anticipated<32.0 or (projected<18.0 and worn_penalty>pit_loss+best_cost*0.5)
				if undercut and anticipated<55.0 and remaining>1 and in_window: stop_now=true
				if stop_now:
					c.pit=1
					c.next_tyre=chosen_tyre
			var low_fuel:bool=c.fuel<fuel_per_lap*(laps-c.lap-pos/length)*1.01
			c.mode=0 if low_fuel or c.temp>106 or c.wear<23 else (2 if (c.battle or c.defend or remaining==0) and c.wear>28 and c.temp<101 else 1)
			c.ers_mode=2 if (gap<33 or rear_gap<20 or remaining==0) and speed_fraction>0.91 and c.ers>19 else (0 if c.ers<29 or speed_fraction<0.57 else 1)
		var pit_distance:=fposmod(pos-pit_entry,length)
		if c.pit==1 and pit_distance<12.0 and c.d>0 and c.lap<laps:
			c.pit=2
		var c_temp:float=c.temp
		var prior_wear:float=c.wear
		var prior_fuel:float=c.fuel
		var thermal_grip:=1.0-clampf(absf(c_temp-91.0)-8.0,0.0,40.0)*0.0032
		var tyre_speed:float=[1.021,1.0,0.98][int(c.tyre)]
		var wear_grip:=1.0-maxf(0.0,48.0-c.wear)*0.0052-maxf(0.0,15.0-c.wear)*0.009
		var strategy:float=[0.962,1.0,1.027][int(c.mode)]
		var energy:bool=c.ers_mode==2 and c.ers>1.0
		var power:=1.025 if energy else (0.983 if c.ers_mode==0 else 1.0)
		var performance:float=c.pace+(upgrade*0.008 if is_player(idx) else 0.0)
		var drs_available:bool=(drs_zone.call(c.d) if drs_zone.is_valid() else speed_fraction>0.95)
		var was_drs:bool=c.drs
		c.drs=c.lap>=1 and old_speed[idx]>35.0 and lead_idx>=0 and gap<maxf(20.0,old_speed[idx]*0.99) and gap>3.0 and drs_available and c.pit<2
		if c.drs and not was_drs: drs_uses+=1
		c.slip=clampf((48.0-gap)/48.0,0.0,1.0)*speed_fraction if c.pit<2 else 0.0
		var target:=94.0*speed_fraction*tyre_speed*wear_grip*thermal_grip*strategy*power*performance
		target*=1.0+float(c.slip)*0.027+(0.043 if c.drs else 0.0)
		target*=0.998+0.002*sin(clock*0.89+idx*1.86)
		if c.fuel<0.1: target*=0.58
		var ideal:float=lane_line.call(c.d) if lane_line.is_valid() else 0.5*sin(pos/length*22.0)
		var max_left:float=(lane_width.call(c.d,1.0)-1.25) if lane_width.is_valid() else 4.2
		var max_right:float=(lane_width.call(c.d,-1.0)-1.25) if lane_width.is_valid() else 4.2
		var chosen:=clampf(ideal,-max_right,max_left)
		# Commit to a passing lane for several seconds rather than weaving every frame.
		if c.cooldown>0:
			chosen=clampf(c.target_lane,-max_right,max_left)
		if lead_idx>=0 and c.pit<2:
			var lead_speed:float=old_speed[lead_idx]
			var closure:=target-lead_speed
			if gap<maxf(16.0,old_speed[idx]*0.55) and closure>0.45 and c.cooldown<=0 and clock>3.4:
				var opposing:float=-minf(3.15,max_right) if old_lane[lead_idx]>0 else minf(3.15,max_left)
				# A nearby rival must not already occupy the lane.
				var clear:=true
				for other in range(cars.size()):
					if other==idx or cars[other].pit>=2 or cars[other].finish>0: continue
					var signed_gap:=fposmod(old_d[other]-c.d+length*0.5,length)-length*0.5
					if absf(signed_gap)<8.0 and absf(old_lane[other]-opposing)<2.1:
						clear=false
						break
				if clear:
					chosen=opposing
					c.target_lane=chosen
					c.cooldown=2.5+float(c.attack)*1.5
		if rear_idx>=0 and rear_gap<12.0 and not is_player(idx) and c.cooldown<=0 and speed_fraction>0.85 and c.attack>0.7:
			chosen=clampf(old_lane[rear_idx],-max_right,max_left)
		if clock<3.0: chosen=c.lane
		if c.pit>=2:
			var pit_pos:float=pit_line.call(c.d) if pit_line.is_valid() else 10.5
			chosen=pit_pos
			target=minf(target,22.22)
			c.status="PIT"
			c.drs=false
			# Actual garage stop at each team's designated stand, after the line.
			var garage:=pit_span*(0.28+floori(idx/2.0)*0.045)
			if c.pit==2 and pit_distance>=garage and pit_distance<garage+24.0:
				c.pit=3
				c.pit_timer=2.25+rng.randf_range(0.0,0.8)
				c.pit_duration=c.pit_timer
			if c.pit==3:
				target=0.0
				c.pit_timer-=dt
				if c.pit_timer<=0:
					c.pit=4
					c.tyre=c.next_tyre
					c.wear=100.0
					c.temp=76.0
					c.stops+=1
					if is_player(idx): event="%s: New %s tyres installed • %.1fs stop" % [NAMES[idx],TYRES[c.tyre],c.pit_duration]
			if c.pit==4 and pit_distance>=pit_span and pit_distance<pit_span+40.0:
				c.pit=0
				c.cooldown=0
		else:
			c.status="BOX" if c.pit==1 else ("BOOST" if c.drs else ("ATTACK" if c.battle and c.mode==2 else ("PUSH" if c.mode==2 else "RACING")))
		var lateral:=move_toward(float(c.lane),chosen,dt*(2.7 if c.pit<2 else 6.0))
		# Never merge into a car which is physically alongside at this snapshot.
		for other in range(cars.size()):
			if other==idx or cars[other].finish>0: continue
			var along:=absf(fposmod(old_d[other]-old_d[idx]+length*0.5,length)-length*0.5)
			if along<6.5 and absf(lateral-old_lane[other])<2.12 and absf(lateral-old_lane[other])<absf(old_lane[idx]-old_lane[other]):
				lateral=old_lane[idx]
		c.lane=lateral
		# Collision-free following: throttle lift until an adjacent lane is clear.
		if c.pit<2:
			for other in range(cars.size()):
				if other==idx or cars[other].finish>0: continue
				var front:=fposmod(old_d[other]-old_d[idx],length)
				if front<maxf(10.0,old_speed[idx]*0.32) and absf(float(c.lane)-old_lane[other])<2.1:
					var safe:=maxf(0.0,front-6.2)
					target=minf(target,old_speed[other]+safe*1.7)
		# Lower acceleration at high speeds; braking envelope anticipates corners.
		var accel:=lerpf(16.0,3.5,clampf(old_speed[idx]/94.0,0.0,1.0))
		c.speed=move_toward(float(c.speed),target,dt*(accel if target>c.speed else 24.0))
		var movement:float=c.speed*dt
		# Final longitudinal bound avoids overlap when cars are side-by-side or braking.
		for other in range(cars.size()):
			if other==idx or cars[other].finish>0: continue
			var front:=fposmod(old_d[other]-old_d[idx],length)
			if front<12 and absf(c.lane-old_lane[other])<2.0 and front>0.001:
				movement=minf(movement,maxf(0.0,front-5.9+old_speed[other]*dt))
		c.speed=movement/dt
		var old_lap:=maxi(0,floori(c.d/length))
		c.d+=movement
		var new_lap:=maxi(0,floori(c.d/length))
		c.lap=new_lap
		if new_lap>old_lap:
			c.last_lap=clock-c.lap_start
			c.lap_start=clock
			if c.best==0 or c.last_lap<c.best: c.best=c.last_lap
		if c.pit!=3:
			var heat_target:float=82.5+float(c.mode)*8.0+(1.0-speed_fraction)*15.0+float(c.slip)*5.0
			if c.pit>=2: heat_target=74.0
			c.temp=lerpf(c.temp,heat_target,clampf(dt*0.045,0,1))
			var wear_multiplier:float=[0.71,1.0,1.38][c.mode]*(1.0+maxf(0.0,c.temp-100.0)*0.037)
			c.wear=maxf(0.0,c.wear-movement/length*_wear_rate(c.tyre)*wear_multiplier)
			c.fuel=maxf(0.0,c.fuel-movement/length*fuel_per_lap*[0.88,1.0,1.13][c.mode])
			var regen:=maxf(0.0,old_speed[idx]-c.speed)*0.15
			c.ers=clampf(c.ers+regen+dt*(-1.22 if energy else (0.85 if c.ers_mode==0 else 0.12)),0,100)
		if is_player(idx) and c.pit<2:
			if c_temp<=104.0 and c.temp>104.0: event="%s: Tyres overheating. Reduce pace." % NAMES[idx]
			if prior_wear>=38.0 and c.wear<38.0: event="%s: Tyre degradation is high. Consider a stop." % NAMES[idx]
			if prior_fuel>=fuel_per_lap and c.fuel<fuel_per_lap and c.lap<laps-1: event="%s: Fuel critical. Conserve." % NAMES[idx]
		if c.d>=length*laps:
			finished+=1
			c.d=length*laps
			c.finish=finished
			c.speed=0
			c.status="FIN"
			if is_player(idx): event="%s takes the flag!" % NAMES[idx]
	order.sort_custom(func(a,b): return _ahead(a,b))
	# Report genuine on-track position changes rather than scripted overtakes.
	for id in [6,7]:
		var before:int=previous.find(id)
		var after:int=order.find(id)
		if after<before and cars[id].pit<2 and cars[id].finish==0 and clock>5.0:
			event="%s moves to P%d • position gained" % [NAMES[id],after+1]
			passes+=before-after
	if finished==20:
		complete=true
		event="Race complete • Classification confirmed"

func _ahead(a: int,b: int) -> bool:
	var x: Dictionary=cars[a]
	var y: Dictionary=cars[b]
	if x.finish>0 and y.finish>0: return x.finish<y.finish
	if x.finish>0: return true
	if y.finish>0: return false
	return x.d>y.d
