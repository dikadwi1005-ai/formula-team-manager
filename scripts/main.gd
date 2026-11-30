extends Control

const BG=Color("#0c1419")
const PANEL=Color("#121f25")
const LINE=Color("#2b3c43")
const ACCENT=Color("#d6ff43")
const MUTED=Color("#8da1a8")
const WHITE=Color("#eef4f4")
const SIM_STEP=0.05
var sim:=RaceSim.new()
var world: RaceWorld
var stage: SubViewport
var ui: Control
var race_panel: Control
var home_panel: Control
var result_panel: Control
var driver: int=6
var state: String="home"
var speed_scale: int=1
var paused:=true
var accumulator:=0.0
var ui_timer:=0.0
var start_tyres: Array=[1,1]
var next_tyre:=1
var lap_count:=6
var track_id:=0
var budget:=5000000
var aero:=0
var championship:=0
var race_number:=1
var rank_rows: Array[Dictionary]=[]
var driver_tabs: Array[Button]=[]
var pace_buttons: Array[Button]=[]
var ers_buttons: Array[Button]=[]
var tyre_buttons: Array[Button]=[]
var timescale_buttons: Array[Button]=[]
var labels: Dictionary={}
var gauges: Dictionary={}
var map: TrackMap
var engine: AudioStreamPlayer
var audio_on:=true
var screen_font: Font
var bold_font: Font
var result_saved:=false
var save_path: String="user://career.json"
var engine_sound=preload("res://assets/engine.ogg")

func _ready() -> void:
	screen_font=ThemeDB.fallback_font
	bold_font=SystemFont.new()
	bold_font.font_names=PackedStringArray(["Roboto","Open Sans","Noto Sans","Arial"])
	bold_font.font_weight=700
	_load_game()
	var bg:=ColorRect.new()
	bg.color=BG
	bg.set_anchors_and_offsets_preset(PRESET_FULL_RECT)
	add_child(bg)
	var viewport_container:=SubViewportContainer.new()
	viewport_container.stretch=true
	viewport_container.stretch_shrink=1
	viewport_container.mouse_filter=Control.MOUSE_FILTER_IGNORE
	viewport_container.position=Vector2(210,68)
	viewport_container.size=Vector2(770,594)
	add_child(viewport_container)
	stage=SubViewport.new()
	stage.size=Vector2i(770,594)
	stage.render_target_update_mode=SubViewport.UPDATE_ALWAYS
	viewport_container.add_child(stage)
	world=RaceWorld.new()
	world.track_id=track_id
	stage.add_child(world)
	sim.reset(world.track_length,lap_count,start_tyres,aero)
	sim.bind_track(world)
	world.render_race(sim,0.2)
	ui=Control.new()
	ui.set_anchors_and_offsets_preset(PRESET_FULL_RECT)
	ui.mouse_filter=Control.MOUSE_FILTER_IGNORE
	add_child(ui)
	_make_race_ui()
	_make_home_ui()
	engine=AudioStreamPlayer.new()
	engine.stream=engine_sound
	engine.volume_db=-32
	add_child(engine)
	engine.finished.connect(func(): if audio_on and state=="race" and not paused: engine.play())
	_show_home()
	if "--smoke-test" in OS.get_cmdline_user_args():
		_start_race()
		paused=false
		speed_scale=8
		get_tree().create_timer(2.0).timeout.connect(func(): print("SMOKE: world=%s cars=%d length=%.0f clock=%.1f" % [world.world_ready,world.cars.size(),world.track_length,sim.clock]); get_tree().quit())

func _style(bg: Color,border: Color=Color.TRANSPARENT,radius: int=0) -> StyleBoxFlat:
	var s:=StyleBoxFlat.new()
	s.bg_color=bg
	s.border_color=border
	s.border_width_left=1 if border.a>0 else 0
	s.border_width_right=s.border_width_left
	s.border_width_top=s.border_width_left
	s.border_width_bottom=s.border_width_left
	s.set_corner_radius_all(radius)
	s.content_margin_left=5
	s.content_margin_right=5
	return s

func _rect(parent: Control,box: Rect2,col: Color=PANEL) -> ColorRect:
	var c:=ColorRect.new()
	c.color=col
	c.position=box.position
	c.size=box.size
	c.mouse_filter=Control.MOUSE_FILTER_IGNORE
	parent.add_child(c)
	return c

func _label(parent: Control,box: Rect2,txt: String,fs: int=16,col: Color=WHITE,bold: bool=false,align: int=HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var l:=Label.new()
	l.position=box.position
	l.size=box.size
	l.text=txt
	l.horizontal_alignment=align
	l.vertical_alignment=VERTICAL_ALIGNMENT_CENTER
	l.add_theme_font_override("font",bold_font if bold else screen_font)
	l.add_theme_font_size_override("font_size",fs)
	l.add_theme_color_override("font_color",col)
	l.mouse_filter=Control.MOUSE_FILTER_IGNORE
	parent.add_child(l)
	return l

func _button(parent: Control,box: Rect2,txt: String,fn: Callable,active: bool=false,fs: int=15) -> Button:
	var b:=Button.new()
	b.text=txt
	b.position=box.position
	b.size=box.size
	b.focus_mode=Control.FOCUS_NONE
	b.add_theme_font_override("font",bold_font)
	b.add_theme_font_size_override("font_size",fs)
	_set_active(b,active)
	b.pressed.connect(fn)
	parent.add_child(b)
	return b

func _set_active(b: Button,active: bool) -> void:
	var color:=ACCENT if active else Color("#23363d")
	var text_color:=BG if active else WHITE
	b.add_theme_stylebox_override("normal",_style(color,LINE,3))
	b.add_theme_stylebox_override("hover",_style(color.lightened(0.1),LINE,3))
	b.add_theme_stylebox_override("pressed",_style(color.darkened(0.1),LINE,3))
	b.add_theme_stylebox_override("disabled",_style(Color("#283034"),LINE,3))
	for k in ["font_color","font_hover_color","font_pressed_color","font_focus_color"]: b.add_theme_color_override(k,text_color)
	b.add_theme_color_override("font_disabled_color",MUTED)

func _panel() -> Control:
	var p:=Control.new()
	p.set_anchors_and_offsets_preset(PRESET_FULL_RECT)
	p.mouse_filter=Control.MOUSE_FILTER_IGNORE
	ui.add_child(p)
	return p

func _bar(parent: Control,x: float,y: float,w: float,title: String,key: String,col: Color) -> void:
	_label(parent,Rect2(x,y,w-68,22),title,13,MUTED,true)
	labels[key]=_label(parent,Rect2(x+w-70,y,70,22),"100%",15,WHITE,true,HORIZONTAL_ALIGNMENT_RIGHT)
	_rect(parent,Rect2(x,y+26,w,7),Color("#28383d"))
	gauges[key]={"rect":_rect(parent,Rect2(x,y+26,w,7),col),"w":w,"col":col}

func _make_race_ui() -> void:
	race_panel=_panel()
	_rect(race_panel,Rect2(0,0,1280,68),BG)
	_rect(race_panel,Rect2(0,0,8,68),ACCENT)
	_label(race_panel,Rect2(20,8,235,24),"GRIDFORGE / LIVE",17,ACCENT,true)
	labels["race_track"]=_label(race_panel,Rect2(20,33,299,24),"SEPANG / MALAYSIA",15,WHITE,true)
	labels["lap"]=_label(race_panel,Rect2(330,10,180,43),"LAP 1 / 6",26,WHITE,true)
	labels["flag"]=_label(race_panel,Rect2(530,15,170,38),"●  GRID READY",16,ACCENT,true)
	labels["clock"]=_label(race_panel,Rect2(700,15,140,38),"00:00",21,WHITE,true)
	labels["pause"]=_button(race_panel,Rect2(850,12,94,44),"START",func(): _toggle_pause(),true)
	for i in range(4):
		var value: int=[1,2,4,8][i]
		timescale_buttons.append(_button(race_panel,Rect2(952+i*60,12,56,44),str(value)+"×",func(): _set_speed(value),value==1))
	_button(race_panel,Rect2(1196,12,72,44),"QUIT",func(): _confirm_exit(),false,13)
	# Timing column.
	_rect(race_panel,Rect2(0,68,210,594),PANEL)
	_label(race_panel,Rect2(11,73,188,30),"CLASSIFICATION",16,WHITE,true)
	_label(race_panel,Rect2(12,104,184,20),"POS  DRIVER     TYRE      GAP",10,MUTED,true)
	for i in range(20):
		var top:=128+i*25
		var bg:=_rect(race_panel,Rect2(5,top,200,24),Color("#19282e") if i%2==0 else PANEL)
		var stripe:=_rect(race_panel,Rect2(5,top,4,24),WHITE)
		var pos:=_label(race_panel,Rect2(12,top,23,24),"%02d"%(i+1),13,WHITE,true)
		var name:=_label(race_panel,Rect2(39,top,83,24),"DRIVER",13,WHITE,true)
		var tyre:=_label(race_panel,Rect2(125,top,18,24),"M",13,WHITE,true)
		var gap:=_label(race_panel,Rect2(146,top,54,24),"+0.00",12,MUTED,false,HORIZONTAL_ALIGNMENT_RIGHT)
		rank_rows.append({"bg":bg,"stripe":stripe,"pos":pos,"name":name,"tyre":tyre,"gap":gap})
	_label(race_panel,Rect2(10,630,190,28),"GFD = YOUR TEAM",11,ACCENT,true)
	# Camera overlays, intentionally separate from projected racing scene.
	var camera_bar:=_rect(race_panel,Rect2(222,80,408,36),Color("#091417dd"))
	_label(camera_bar,Rect2(9,0,75,36),"CAMERA",11,MUTED,true)
	for i in range(4):
		var camera_id:=i
		_button(camera_bar,Rect2(83+i*80,3,76,30),["CHASE","TV","AERIAL","FRONT"][i],func(): world.camera_mode=camera_id,false,11)
	var info:=_rect(race_panel,Rect2(222,553,200,95),Color("#101c22e8"))
	labels["track_speed"]=_label(info,Rect2(12,4,180,44),"0 km/h",30,WHITE,true)
	labels["cam_driver"]=_label(info,Rect2(12,49,178,20),"#07  A. ARMAN",14,ACCENT,true)
	labels["session_info"]=_label(info,Rect2(12,70,178,19),"DRY  |  TRACK 31°C",11,MUTED,true)
	var map_bg:=_rect(race_panel,Rect2(801,500,167,148),Color("#101c22e8"))
	_label(map_bg,Rect2(9,3,150,20),"TRACK MAP  /  © OSM",10,MUTED,true)
	map=TrackMap.new()
	map.position=Vector2(3,24)
	map.size=Vector2(161,120)
	map.course=world.map_points
	map.sim=sim
	map.world=world
	map_bg.add_child(map)
	# Right pitwall.
	_rect(race_panel,Rect2(980,68,300,594),PANEL)
	_label(race_panel,Rect2(992,73,275,28),"PITWALL  /  GRIDFORGE",17,WHITE,true)
	for i in range(2):
		var id:=i+6
		driver_tabs.append(_button(race_panel,Rect2(992+i*139,105,135,46),["#07 ARMAN","#08 AYALA"][i],func(): _select_driver(id),i==0,14))
	labels["driver_name"]=_label(race_panel,Rect2(992,158,275,35),"P07 • D. Arman",23,WHITE,true)
	labels["driver_status"]=_label(race_panel,Rect2(992,192,275,22),"MEDIUM • RACING",14,ACCENT,true)
	_bar(race_panel,992,221,276,"TYRE CONDITION","wear",Color("#f5ce49"))
	_bar(race_panel,992,267,276,"FUEL REMAINING","fuel",Color("#69c9d8"))
	_bar(race_panel,992,313,276,"BATTERY / ERS","ers",ACCENT)
	_label(race_panel,Rect2(992,362,275,20),"RACE PACE",12,MUTED,true)
	for i in range(3):
		var m:=i
		pace_buttons.append(_button(race_panel,Rect2(992+i*93,385,89,42),["SAVE","NORMAL","PUSH"][i],func(): sim.cars[driver].mode=m; _update_controls(),i==1,12))
	_label(race_panel,Rect2(992,435,275,20),"ENERGY DEPLOYMENT",12,MUTED,true)
	for i in range(3):
		var m:=i
		ers_buttons.append(_button(race_panel,Rect2(992+i*93,458,89,42),["HARVEST","AUTO","DEPLOY"][i],func(): sim.cars[driver].ers_mode=m; _update_controls(),i==1,12))
	_label(race_panel,Rect2(992,510,276,22),"PIT STOP  /  NEXT TYRE",12,MUTED,true)
	for i in range(3):
		var m:=i
		tyre_buttons.append(_button(race_panel,Rect2(992+i*93,533,89,39),RaceSim.TYRES[i].to_upper(),func(): next_tyre=m; _update_controls(),i==1,12))
	labels["pit"]=_button(race_panel,Rect2(992,580,276,49),"BOX THIS LAP",func(): sim.queue_pit(driver,next_tyre); _update_controls(),true,16)
	labels["pit_count"]=_label(race_panel,Rect2(992,631,275,26),"0 pit stops",12,MUTED)
	# Radio footer.
	_rect(race_panel,Rect2(0,662,1280,58),BG)
	_rect(race_panel,Rect2(0,662,1280,1),LINE)
	_label(race_panel,Rect2(15,667,100,45),"TEAM RADIO",13,ACCENT,true)
	labels["radio"]=_label(race_panel,Rect2(118,667,995,45),"The grid is ready.",15,WHITE)
	labels["audio"]=_button(race_panel,Rect2(1160,670,108,42),"SOUND ON",_toggle_audio,false,12)

func _make_home_ui() -> void:
	home_panel=_panel()
	_rect(home_panel,Rect2(0,0,1280,68),BG)
	_rect(home_panel,Rect2(0,0,8,68),ACCENT)
	_label(home_panel,Rect2(26,9,340,50),"GRIDFORGE / PITWALL",25,WHITE,true)
	_label(home_panel,Rect2(941,10,310,48),"CAREER • SEASON 01",18,ACCENT,true,HORIZONTAL_ALIGNMENT_RIGHT)
	_rect(home_panel,Rect2(0,68,340,652),PANEL)
	_label(home_panel,Rect2(22,89,304,28),"YOUR TEAM",13,MUTED,true)
	_label(home_panel,Rect2(22,116,301,50),"GRIDFORGE",34,ACCENT,true)
	_label(home_panel,Rect2(22,168,301,30),"FORMULA RACING",19,WHITE,true)
	_rect(home_panel,Rect2(22,211,296,1),LINE)
	labels["budget"]=_label(home_panel,Rect2(22,223,296,36),"€5.00M",28,WHITE,true)
	_label(home_panel,Rect2(22,256,296,25),"AVAILABLE BUDGET",12,MUTED,true)
	labels["points"]=_label(home_panel,Rect2(22,294,296,36),"0 PTS",26,WHITE,true)
	_label(home_panel,Rect2(22,330,296,25),"CONSTRUCTORS' POINTS",12,MUTED,true)
	_rect(home_panel,Rect2(22,373,296,1),LINE)
	_label(home_panel,Rect2(22,385,296,28),"CAR DEVELOPMENT",13,MUTED,true)
	labels["upgrade"]=_label(home_panel,Rect2(22,419,296,34),"AERODYNAMICS • LV 0",18,WHITE,true)
	_label(home_panel,Rect2(22,453,296,38),"+0.8% pace per upgrade",14,MUTED)
	_button(home_panel,Rect2(22,499,296,50),"DEVELOP CAR • €750K",func(): _upgrade_car(),false)
	labels["home_msg"]=_label(home_panel,Rect2(22,555,296,48),"",14,ACCENT)
	_button(home_panel,Rect2(22,617,296,37),"ASSET CREDITS / LICENSES",_show_credits,false,12)
	_label(home_panel,Rect2(22,666,296,32),"OFFLINE  /  ALPHA 0.2.1",12,MUTED,true)
	_rect(home_panel,Rect2(340,68,580,64),Color("#0b1419dd"))
	labels["round"]=_label(home_panel,Rect2(355,80,550,41),"ROUND 01   /   SAGARA GP",24,WHITE,true)
	_rect(home_panel,Rect2(340,639,580,81),Color("#0b1419ee"))
	labels["circuit_name"]=_label(home_panel,Rect2(357,650,546,29),"SEPANG INTERNATIONAL CIRCUIT",18,WHITE,true)
	labels["track_home"]=_label(home_panel,Rect2(357,681,546,27),"3D CIRCUIT • DRY • 20 CARS",13,MUTED)
	_rect(home_panel,Rect2(920,68,360,652),PANEL)
	_label(home_panel,Rect2(940,89,320,25),"RACE PREPARATION",15,MUTED,true)
	var circuit_buttons: Array[Button]=[]
	for i in range(2):
		var id:=i
		circuit_buttons.append(_button(home_panel,Rect2(940+i*160,118,155,35),["SEPANG","MONZA"][i],func(): _choose_track(id),i==track_id,13))
	labels["circuit_buttons"]=circuit_buttons
	for i in range(2):
		var d:=i
		var y:=162+i*132
		_rect(home_panel,Rect2(939,y,320,125),Color("#1a2b32"))
		_label(home_panel,Rect2(951,y+8,296,28),["07   D. ARMAN","08   K. AYALA"][i],20,WHITE,true)
		_label(home_panel,Rect2(951,y+40,296,20),"STARTING COMPOUND",12,MUTED,true)
		var btns: Array[Button]=[]
		for j in range(3):
			var compound:=j
			var b:=_button(home_panel,Rect2(951+j*99,y+67,96,40),RaceSim.TYRES[j].to_upper(),func(): start_tyres[d]=compound; _home_tyres(d),j==1,12)
			btns.append(b)
		labels["home_tyres"+str(i)]=btns
	_label(home_panel,Rect2(940,446,320,25),"RACE DISTANCE",13,MUTED,true)
	var distances: Array[Button]=[]
	for i in range(3):
		var laps_val: int=[3,6,12][i]
		distances.append(_button(home_panel,Rect2(940+i*107,476,103,43),str(laps_val)+" LAPS",func(): lap_count=laps_val; _update_home(),laps_val==6,13))
	labels["distances"]=distances
	_button(home_panel,Rect2(940,581,320,70),"ENTER RACE  →",func(): _start_race(),true,23)
	_label(home_panel,Rect2(940,661,320,34),"You control strategy. AI drives the cars.",12,MUTED)

func _show_credits() -> void:
	var p:=_panel()
	p.mouse_filter=Control.MOUSE_FILTER_STOP
	_rect(p,Rect2(0,0,1280,720),Color("#071014e7"))
	_rect(p,Rect2(224,100,832,520),PANEL)
	_label(p,Rect2(250,122,780,50),"ASSET CREDITS",28,WHITE,true)
	_label(p,Rect2(250,184,780,36),"Formula car: tevy.dev • CC0 1.0",19,WHITE,true)
	_label(p,Rect2(250,225,780,36),"Track geometry: TUMFTM/racetrack-database • LGPL-3.0",18,WHITE,true)
	_label(p,Rect2(250,269,780,36),"© OpenStreetMap contributors • openstreetmap.org/copyright",17,MUTED)
	_label(p,Rect2(250,310,780,36),"Tents / audio: Kenney • CC0     Sky / surfaces: Poly Haven • CC0",17,WHITE)
	_label(p,Rect2(250,359,780,36),"Venue scenery and gameplay are independent; no official teams or game assets.",16,MUTED)
	_label(p,Rect2(250,406,780,36),"Unmodified source geometry and license included with the project.",16,MUTED)
	_button(p,Rect2(250,505,780,64),"CLOSE",func(): p.queue_free(),true,19)

func _home_tyres(id: int) -> void:
	for j in range(3): _set_active(labels["home_tyres"+str(id)][j],j==start_tyres[id])

func _update_home() -> void:
	labels["budget"].text="€%.2fM" % (float(budget)/1000000)
	labels["points"].text="%d PTS"%championship
	labels["upgrade"].text="AERODYNAMICS • LV %d"%aero
	labels["round"].text="ROUND %02d   /   %s" % [race_number,RaceWorld.TRACKS[track_id].to_upper()]
	labels["circuit_name"].text=world.track_name
	labels["race_track"].text=["SEPANG / MALAYSIA","MONZA / ITALY"][track_id]
	for i in range(2): _set_active(labels["circuit_buttons"][i],i==track_id)
	labels["track_home"].text="%.2f KM  •  DRY  •  20 CARS" % (world.track_length/1000)
	for j in range(3): _set_active(labels["distances"][j],lap_count==[3,6,12][j])

func _choose_track(id: int) -> void:
	if state!="home" or id==track_id: return
	track_id=id
	world.select_track(id)
	map.course=world.map_points
	_show_home()
	_save_game()

func _upgrade_car() -> void:
	if budget<750000 or aero>=10:
		labels["home_msg"].text="Not enough funds or maximum level."
		return
	budget-=750000
	aero+=1
	labels["home_msg"].text="Upgrade installed."
	_save_game()
	_update_home()

func _show_home() -> void:
	if result_panel and is_instance_valid(result_panel): result_panel.queue_free()
	state="home"
	paused=true
	if engine: engine.stop()
	race_panel.hide()
	home_panel.show()
	world.target_car=6
	world.camera_mode=3
	_update_home()
	sim.reset(world.track_length,lap_count,start_tyres,aero,race_number)
	sim.bind_track(world)
	world.render_race(sim,0.25)

func _start_race() -> void:
	sim.reset(world.track_length,lap_count,start_tyres,aero,race_number*348)
	sim.bind_track(world)
	state="race"
	result_saved=false
	paused=true
	speed_scale=1
	accumulator=0
	driver=6
	next_tyre=1
	home_panel.hide()
	race_panel.show()
	world.camera_mode=0
	world.target_car=6
	_set_speed(1)
	_update_controls()
	_update_race()
	world.render_race(sim,0.3)

func _toggle_audio() -> void:
	audio_on=not audio_on
	if audio_on and state=="race" and not paused: engine.play()
	else: engine.stop()
	labels["audio"].text="SOUND ON" if audio_on else "SOUND OFF"

func _toggle_pause() -> void:
	if sim.complete: return
	paused=not paused
	labels["pause"].text=("START" if sim.clock<0.1 else "RESUME") if paused else "PAUSE"
	if paused: engine.stop()
	elif audio_on: engine.play()

func _set_speed(value: int) -> void:
	speed_scale=value
	for j in range(timescale_buttons.size()): _set_active(timescale_buttons[j],[1,2,4,8][j]==value)

func _select_driver(i: int) -> void:
	driver=i
	world.target_car=i
	next_tyre=int(sim.cars[i].next_tyre)
	_update_controls()
	_update_race()

func _update_controls() -> void:
	if state!="race": return
	var c:Dictionary=sim.cars[driver]
	for i in range(2): _set_active(driver_tabs[i],i+6==driver)
	for i in range(3):
		_set_active(pace_buttons[i],c.mode==i)
		_set_active(ers_buttons[i],c.ers_mode==i)
		_set_active(tyre_buttons[i],next_tyre==i)
	labels["pit"].text=("CANCEL PIT CALL" if c.next_tyre==next_tyre else "UPDATE PIT CALL") if c.pit==1 else ("IN PIT LANE" if c.pit>=2 else "BOX THIS LAP")
	labels["pit"].disabled=c.pit>=2 or c.finish>0
	labels["pause"].text=("START" if sim.clock<0.1 else "RESUME") if paused else "PAUSE"

func _set_gauge(key: String,value: float,txt: String) -> void:
	labels[key].text=txt
	gauges[key].rect.size.x=float(gauges[key].w)*clampf(value,0,1)

func _update_race() -> void:
	var c:Dictionary=sim.cars[driver]
	var lead:Dictionary=sim.cars[sim.order[0]]
	labels["lap"].text="LAP %d / %d"%[mini(lap_count,lead.lap+1),lap_count]
	labels["clock"].text="%02d:%02d"%[int(sim.clock)/60,int(sim.clock)%60]
	labels["flag"].text="●  GRID READY" if sim.clock<0.1 else ("■  FINISHED" if sim.complete else ("Ⅱ  PAUSED" if paused else "●  GREEN FLAG"))
	labels["driver_name"].text="P%02d • %s"%[sim.rank(driver),RaceSim.NAMES[driver]]
	labels["driver_status"].text="%s • %s • %d°C"%[RaceSim.TYRES[c.tyre].to_upper(),c.status,roundi(c.temp)]
	labels["driver_status"].modulate=Color(RaceSim.TYRE_COLOR[c.tyre])
	_set_gauge("wear",c.wear/100.0,"%d%%"%roundi(c.wear))
	gauges["wear"].rect.color=Color(RaceSim.TYRE_COLOR[c.tyre])
	_set_gauge("fuel",c.fuel/sim.fuel_start,"%.1f kg"%c.fuel)
	_set_gauge("ers",c.ers/100.0,"%d%%"%roundi(c.ers))
	labels["track_speed"].text="%d km/h"%roundi(c.speed*3.6)
	labels["cam_driver"].text="#%02d  %s"%[driver+1,RaceSim.NAMES[driver]]
	labels["pit_count"].text="%d stops  •  %s"%[c.stops,("BOX CONFIRMED" if c.pit==1 else ("DRS ACTIVE" if c.drs else ("IN TRAFFIC" if c.battle else "CLEAR AIR")))]
	labels["session_info"].text="TRACK 31°C  |  "+("DRS OPEN" if c.drs else ("SLIPSTREAM" if c.slip>0.1 else "DRY"))
	labels["radio"].text=sim.event
	for i in range(20):
		var id:int=sim.order[i]
		var d:Dictionary=sim.cars[id]
		var row:Dictionary=rank_rows[i]
		row.bg.color=Color("#293c25") if sim.is_player(id) else (Color("#19282e") if i%2==0 else PANEL)
		row.stripe.color=Color(RaceSim.COLORS[id])
		row.name.text=RaceSim.NAMES[id]
		row.tyre.text=RaceSim.TYRES[d.tyre].substr(0,1)
		row.tyre.add_theme_color_override("font_color",Color(RaceSim.TYRE_COLOR[d.tyre]))
		row.gap.text="FIN" if d.finish>0 else ("LEAD" if i==0 else ("PIT" if d.pit>=2 else ("+%dL"%floori((lead.d-d.d)/sim.length) if lead.d-d.d>=sim.length else "+%.1f"%maxf(0,(lead.d-d.d)/maxf(lead.speed,35)))))
	_update_controls()
	map.queue_redraw()

func _process(delta: float) -> void:
	if state=="race":
		if not paused and not sim.complete:
			accumulator+=minf(delta,0.15)*speed_scale
			while accumulator>=SIM_STEP:
				sim.tick(SIM_STEP)
				accumulator-=SIM_STEP
			if sim.complete: _show_results()
		world.render_race(sim,delta,0.0 if paused else float(speed_scale))
		if engine.playing:
			engine.pitch_scale=clampf(0.7+sim.cars[driver].speed/85.0,0.7,1.7)
		ui_timer+=delta
		if ui_timer>=0.14:
			ui_timer=0
			_update_race()
	elif state=="home":
		world.render_race(sim,delta)

func _show_results() -> void:
	if result_saved: return
	result_saved=true
	var earned:int=sim.points_for(6)+sim.points_for(7)
	var revenue:=450000+earned*80000
	budget+=revenue
	championship+=earned
	race_number+=1
	_save_game()
	state="result"
	race_panel.hide()
	paused=true
	engine.stop()
	result_panel=_panel()
	_rect(result_panel,Rect2(0,0,1280,720),Color("#071014f2"))
	_label(result_panel,Rect2(40,25,1180,52),"RACE CLASSIFICATION",38,WHITE,true)
	_label(result_panel,Rect2(42,85,1150,38),"%s   /   CHEQUERED FLAG" % RaceWorld.TRACKS[track_id].to_upper(),18,ACCENT,true)
	for i in range(20):
		var x:=42+floori(i/10.0)*602
		var y:=140+(i%10)*44
		var id:int=sim.order[i]
		_rect(result_panel,Rect2(x,y,575,40),Color("#263b23") if sim.is_player(id) else PANEL)
		_rect(result_panel,Rect2(x,y,5,40),Color(RaceSim.COLORS[id]))
		_label(result_panel,Rect2(x+13,y,48,40),"P%02d"%(i+1),15,WHITE,true)
		_label(result_panel,Rect2(x+66,y,200,40),RaceSim.NAMES[id],18,WHITE,true)
		_label(result_panel,Rect2(x+270,y,90,40),RaceSim.TEAMS[id],14,MUTED,true)
		_label(result_panel,Rect2(x+380,y,80,40),"%d pts"%sim.points_for(id),15,WHITE,true)
		_label(result_panel,Rect2(x+464,y,100,40),"%d stops"%sim.cars[id].stops,13,MUTED)
	_label(result_panel,Rect2(42,599,800,64),"+%d points   /   +€%.2fM"%[earned,revenue/1000000.0],26,ACCENT,true)
	_button(result_panel,Rect2(900,606,337,65),"RETURN TO TEAM",func(): _show_home(),true,19)

func _confirm_exit() -> void:
	var prev:=paused
	paused=true
	var p:=_panel()
	p.mouse_filter=Control.MOUSE_FILTER_STOP
	_rect(p,Rect2(0,0,1280,720),Color("#071014cc"))
	_rect(p,Rect2(370,224,540,272),PANEL)
	_label(p,Rect2(398,246,482,50),"Retire from this race?",28,WHITE,true)
	_label(p,Rect2(398,302,482,54),"Current race progress will be lost.",16,MUTED)
	_button(p,Rect2(398,383,230,60),"KEEP RACING",func(): paused=prev; p.queue_free(),true)
	_button(p,Rect2(640,383,240,60),"RETURN TO TEAM",func(): p.queue_free(); _show_home())

func _load_game() -> void:
	var file:=FileAccess.open(save_path,FileAccess.READ)
	if file==null: return
	var data=JSON.parse_string(file.get_as_text())
	if data is Dictionary:
		budget=maxi(0,int(data.get("budget",5000000)))
		aero=clampi(int(data.get("aero",0)),0,10)
		championship=maxi(0,int(data.get("points",0)))
		race_number=maxi(1,int(data.get("round",1)))
		track_id=clampi(int(data.get("track_id",0)),0,1)

func _save_game() -> void:
	var file:=FileAccess.open(save_path,FileAccess.WRITE)
	if file: file.store_string(JSON.stringify({"budget":budget,"aero":aero,"points":championship,"round":race_number,"track_id":track_id}))
