extends RefCounted
class_name RaceSim

const NAMES = ["A. Vale","R. Mercer","L. Sato","N. Costa","M. Rinaldi","J. Frost","D. Arman","K. Ayala","S. Weiss","T. Rhodes","E. Mori","F. Novak","I. Silva","H. Park","G. Laurent","C. Rossi","B. Singh","M. Reed","P. Voss","Y. Tan"]
const TEAMS = ["AUR","AUR","VEL","VEL","ORX","ORX","GFD","GFD","STR","STR","SBL","SBL","EON","EON","NVA","NVA","FLC","FLC","RGT","RGT"]
const COLORS = ["#f6a623","#f6a623","#d34740","#d34740","#386df3","#386df3","#d6ff43","#d6ff43","#1bb9a4","#1bb9a4","#a793ff","#a793ff","#dedfe2","#dedfe2","#ec7aab","#ec7aab","#398340","#398340","#b4a58e","#b4a58e"]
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
var upgrade := 0
var weather := "DRY"
var track_temp := 31

func reset(track_length: float, lap_count: int, start_tyres: Array, aero: int = 0, seed_value: int = 42) -> void:
	length = track_length
	laps = lap_count
	clock = 0
	finished = 0
	complete = false
	event = "The grid is ready. Start when you are."
	rng.seed = seed_value
	upgrade = aero
	cars.clear()
	order.clear()
	for i in range(20):
		var tyre: int = int(start_tyres[i-6]) if i == 6 or i == 7 else (0 if i % 5 == 0 else 1)
		cars.append({"id":i,"d":-float(floori(i/2.0))*9.0-4.0,"lane":(-2.3 if i%2==0 else 2.3),"speed":0.0,"pace":float(1.025-i*0.0028+rng.randf_range(-0.006,0.006)),"tyre":tyre,"wear":100.0,"fuel":float(laps*10.5+9),"ers":70.0,"mode":1,"ers_mode":1,"pit":0,"next_tyre":1,"pit_timer":0.0,"stops":0,"finish":0,"lap":0,"last_lap":0.0,"lap_start":0.0,"best":0.0,"status":"GRID","pit_hold":false})
		order.append(i)
	# Alternate rows and stagger cars.
	for i in range(20):
		cars[i].d -= float(i%2)*2.0

func is_player(i: int) -> bool:
	return i == 6 or i == 7

func queue_pit(i: int, compound: int) -> bool:
	if not is_player(i) or i<0 or i>=cars.size() or cars[i].finish>0 or cars[i].pit>=2:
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

func tick(dt: float) -> void:
	if complete:
		return
	clock += dt
	var previous := order.duplicate()
	for idx in range(cars.size()):
		var c: Dictionary = cars[idx]
		if c.finish>0: continue
		var pos: float = fposmod(c.d,length)/length
		if not is_player(idx):
			if c.wear<45 and c.stops==0 and c.lap<laps-1 and c.pit==0:
				c.pit=1
				c.next_tyre=2 if c.lap<=2 else 0
			c.mode=2 if c.lap>=laps-1 and c.wear>14 and c.fuel>5 else (0 if c.wear<23 else 1)
			c.ers_mode=2 if c.ers>45 and pos>0.09 and pos<0.32 else (0 if c.ers<25 else 1)
		if c.pit==1 and pos>0.86 and pos<0.93 and c.d>0:
			c.pit=2
		var curve_speed: float = float(curve.call(c.d)) if curve.is_valid() else 1.0
		var tyre_speed: float = [1.045,1.0,0.975][int(c.tyre)]
		var wear_grip: float = 1.0 - maxf(0.0,55.0-c.wear)*0.0042
		var strategy_speed: float = [0.94,1.0,1.035][int(c.mode)]
		var energy: bool = c.ers_mode==2 and c.ers>1
		var power := 1.034 if energy else (0.978 if c.ers_mode==0 else 1.0)
		var performance: float = c.pace + (upgrade*0.008 if is_player(idx) else 0.0)
		var target: float = 80.0*curve_speed*tyre_speed*wear_grip*strategy_speed*power*performance
		target *= 0.985 + 0.015*sin(clock*0.72+idx*1.86)
		if c.fuel<0.1: target*=0.62
		var lane_target: float = 0.6*sin(pos*20.0+idx*0.4)
		var ahead_idx: int = previous.find(idx)-1
		if ahead_idx>=0:
			var lead: Dictionary = cars[previous[ahead_idx]]
			var gap: float = lead.d-c.d
			if gap>0 and gap<24.0 and c.pit<2 and lead.pit<2:
				lane_target= -3.3 if lead.lane>0 else 3.3
				if gap<7 and absf(c.lane-lead.lane)<1.9:
					target=minf(target,lead.speed*0.96)
				elif gap<18 and c.ers>2:
					target*=1.015
		if clock<3.0:
			lane_target=c.lane
		if c.pit>=2:
			lane_target=10.8
			target=minf(target,22.0)
			c.status="PIT"
			if c.pit==2 and pos<0.08 and c.d>0:
				c.pit=3
				c.pit_timer=2.8+rng.randf_range(0.0,0.6)
			if c.pit==3:
				target=0
				c.pit_timer-=dt
				if c.pit_timer<=0:
					c.pit=4
					c.tyre=c.next_tyre
					c.wear=100.0
					c.stops+=1
					if is_player(idx): event="%s: New %s tyres installed" % [NAMES[idx],TYRES[c.tyre]]
			if c.pit==4 and pos>0.12 and pos<0.5:
				c.pit=0
		else:
			c.status="BOX" if c.pit==1 else ("PUSH" if c.mode==2 else "RACING")
		c.lane=move_toward(float(c.lane),lane_target,dt*5.7)
		c.speed=move_toward(float(c.speed),target,dt*(17.0 if target>c.speed else 38.0))
		var move: float = c.speed*dt
		var old_lap: int = maxi(0,int(floor(c.d/length)))
		c.d+=move
		var new_lap: int = maxi(0,int(floor(c.d/length)))
		c.lap=new_lap
		if new_lap>old_lap:
			c.last_lap=clock-c.lap_start
			c.lap_start=clock
			if c.best==0 or c.last_lap<c.best: c.best=c.last_lap
		if c.pit!=3:
			var wear_per_lap: float = [21.0,13.0,8.4][c.tyre]
			c.wear=maxf(0.0,c.wear-(move/length)*wear_per_lap*[0.66,1.0,1.44][c.mode])
			c.fuel=maxf(0.0,c.fuel-(move/length)*10.2*[0.85,1.0,1.16][c.mode])
		c.ers=clampf(c.ers+dt*(-1.5 if energy else (1.0 if c.ers_mode==0 else 0.26)),0,100)
		if c.d>=length*laps:
			finished+=1
			c.d=length*laps
			c.finish=finished
			c.speed=0
			c.status="FIN"
			if is_player(idx): event="%s takes the flag!" % NAMES[idx]
	order.sort_custom(func(a,b): return _ahead(a,b))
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
