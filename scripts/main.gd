extends Control

const BG=Color("#10131c")
const PANEL=Color("#1a1f2b")
const LINE=Color("#363d50")
const ACCENT=Color("#61e4d6")
const MUTED=Color("#98a2b4")
const WHITE=Color("#f2f4f5")
const SIM_STEP=0.05
var sim:=RaceSim.new()
var world: RaceWorld
var stage: SubViewport
var viewport_container: SubViewportContainer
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
var track_id:=5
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
	screen_font=preload("res://assets/fonts/regular.ttf")
	bold_font=preload("res://assets/fonts/condensed.ttf")
	_load_game()
	var bg:=ColorRect.new()
	bg.color=BG
	bg.set_anchors_and_offsets_preset(PRESET_FULL_RECT)
	add_child(bg)
	viewport_container=SubViewportContainer.new()
	viewport_container.stretch=true
	viewport_container.stretch_shrink=1
	viewport_container.mouse_filter=Control.MOUSE_FILTER_IGNORE
	viewport_container.position=Vector2(205,57)
	viewport_container.size=Vector2(1075,428)
	add_child(viewport_container)
	stage=SubViewport.new()
	stage.size=Vector2i(1075,428)
	stage.msaa_3d=Viewport.MSAA_2X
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
	var color:=ACCENT if active else Color("#2b3342")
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
	_rect(parent,Rect2(x,y+26,w,7),Color("#373e4c"))
	gauges[key]={"rect":_rect(parent,Rect2(x,y+26,w,7),col),"w":w,"col":col}

func _make_race_ui() -> void:
	race_panel=_panel()
	_rect(race_panel,Rect2(0,0,1280,57),BG)
	_rect(race_panel,Rect2(0,0,7,57),ACCENT)
	_label(race_panel,Rect2(18,2,202,25),"GRIDFORGE   /  RACE CONTROL",15,WHITE,true)
	labels["race_track"]=_label(race_panel,Rect2(18,27,210,27),"BAHRAIN / SAKHIR",17,MUTED,true)
	labels["lap"]=_label(race_panel,Rect2(235,5,142,47),"LAP 01 / 57",29,WHITE,true)
	labels["flag"]=_label(race_panel,Rect2(391,6,155,44),"GRID READY",17,ACCENT,true)
	labels["clock"]=_label(race_panel,Rect2(555,7,85,43),"00:00",23,WHITE,true)
	labels["pause"]=_button(race_panel,Rect2(650,6,112,45),"START",_toggle_pause,true,20)
	for i in range(4):
		var value: int=[1,2,4,8][i]
		timescale_buttons.append(_button(race_panel,Rect2(774+i*65,6,60,45),str(value)+"×",func(): _set_speed(value),value==1,19))
	labels["audio"]=_button(race_panel,Rect2(1040,6,120,45),"SOUND ON",_toggle_audio,false,16)
	_button(race_panel,Rect2(1168,6,104,45),"EXIT",_confirm_exit,false,18)
	# Timing tower, contrasting position block and team colours. Always visible.
	_rect(race_panel,Rect2(0,57,205,663),PANEL)
	_label(race_panel,Rect2(10,60,189,28),"LIVE CLASSIFICATION",19,WHITE,true)
	_label(race_panel,Rect2(11,91,185,20),"POS     DRIVER           TYRE    GAP",12,MUTED,true)
	for i in range(20):
		var top:=115+i*28
		var bg:=_rect(race_panel,Rect2(4,top,197,27),Color("#202631") if i%2==0 else PANEL)
		var stripe:=_rect(race_panel,Rect2(33,top+5,4,17),WHITE)
		var pos:=_label(race_panel,Rect2(7,top,25,27),"%02d"%(i+1),18,WHITE,true)
		var name:=_label(race_panel,Rect2(43,top,83,27),"DRIVER",15,WHITE,true)
		var tyre:=_label(race_panel,Rect2(126,top,20,27),"M",16,WHITE,true,HORIZONTAL_ALIGNMENT_CENTER)
		var gap:=_label(race_panel,Rect2(149,top,48,27),"+0.00",15,MUTED,true,HORIZONTAL_ALIGNMENT_RIGHT)
		rank_rows.append({"bg":bg,"stripe":stripe,"pos":pos,"name":name,"tyre":tyre,"gap":gap})
	_rect(race_panel,Rect2(10,686,185,2),LINE)
	_label(race_panel,Rect2(11,690,186,24),"GFD  /  MANAGED DRIVERS",14,ACCENT,true)
	# Broadcast camera occupies the full remaining width.
	var camera_bar:=_rect(race_panel,Rect2(215,66,445,49),Color("#12151ee8"))
	_label(camera_bar,Rect2(11,0,69,49),"CAM",17,MUTED,true)
	for i in range(4):
		var camera_id:=i
		_button(camera_bar,Rect2(76+i*91,4,86,41),["CHASE","TV","TOP","NOSE"][i],func(): world.camera_mode=camera_id,false,16)
	var map_bg:=_rect(race_panel,Rect2(1082,66,189,143),Color("#111722e8"))
	_label(map_bg,Rect2(10,1,170,25),"CIRCUIT  /  LIVE GPS",15,WHITE,true)
	map=TrackMap.new()
	map.position=Vector2(4,26)
	map.size=Vector2(181,113)
	map.course=world.map_points
	map.sim=sim
	map.world=world
	map_bg.add_child(map)
	# On-camera status, deliberately compact.
	var info:=_rect(race_panel,Rect2(217,393,224,83),Color("#111722e8"))
	labels["track_speed"]=_label(info,Rect2(12,0,205,47),"000 km/h",38,WHITE,true)
	labels["cam_driver"]=_label(info,Rect2(12,44,205,22),"#07  D. ARMAN",17,ACCENT,true)
	labels["session_info"]=_label(info,Rect2(12,65,205,17),"DRY / TRACK 31°C",12,MUTED,true)
	# Bottom strategy centre: four independent touch zones instead of a narrow sidebar.
	_rect(race_panel,Rect2(205,485,1075,235),BG)
	_rect(race_panel,Rect2(205,485,1075,3),ACCENT)
	_rect(race_panel,Rect2(216,497,221,171),PANEL)
	_rect(race_panel,Rect2(449,497,216,171),PANEL)
	_rect(race_panel,Rect2(677,497,290,171),PANEL)
	_rect(race_panel,Rect2(979,497,290,171),PANEL)
	_label(race_panel,Rect2(225,500,197,22),"YOUR DRIVERS",13,MUTED,true)
	for i in range(2):
		var id:=i+6
		driver_tabs.append(_button(race_panel,Rect2(224+i*106,525,102,44),["07 ARMAN","08 AYALA"][i],func(): _select_driver(id),i==0,17))
	labels["driver_name"]=_label(race_panel,Rect2(225,578,204,35),"P07 • D. Arman",26,WHITE,true)
	labels["driver_status"]=_label(race_panel,Rect2(225,613,204,23),"MEDIUM • RACING",16,ACCENT,true)
	labels["pit_count"]=_label(race_panel,Rect2(225,637,204,23),"0 stops • CLEAR AIR",14,MUTED,true)
	_bar(race_panel,460,505,194,"TYRE HEALTH","wear",Color("#f5ce49"))
	_bar(race_panel,460,554,194,"FUEL","fuel",Color("#78c8e7"))
	_bar(race_panel,460,603,194,"BATTERY","ers",ACCENT)
	_label(race_panel,Rect2(688,500,270,23),"TYRE / RACE PACE",15,MUTED,true)
	for i in range(3):
		var m:=i
		pace_buttons.append(_button(race_panel,Rect2(688+i*90,525,85,46),["SAVE","BALANCE","PUSH"][i],func(): sim.cars[driver].mode=m; _update_controls(),i==1,17))
	_label(race_panel,Rect2(688,578,270,21),"ENERGY DEPLOYMENT",15,MUTED,true)
	for i in range(3):
		var m:=i
		ers_buttons.append(_button(race_panel,Rect2(688+i*90,602,85,46),["CHARGE","AUTO","BOOST"][i],func(): sim.cars[driver].ers_mode=m; _update_controls(),i==1,17))
	_label(race_panel,Rect2(990,500,270,23),"PIT STRATEGY  /  NEXT SET",15,MUTED,true)
	for i in range(3):
		var m:=i
		tyre_buttons.append(_button(race_panel,Rect2(990+i*90,525,85,46),RaceSim.TYRES[i].to_upper(),func(): next_tyre=m; _update_controls(),i==1,17))
	labels["pit_window"]=_label(race_panel,Rect2(990,571,265,20),"PIT LOSS ~ 20s",13,MUTED,true)
	labels["pit"]=_button(race_panel,Rect2(990,594,268,54),"BOX THIS LAP",func(): sim.queue_pit(driver,next_tyre); _update_controls(),true,23)
	_rect(race_panel,Rect2(215,678,1054,32),PANEL)
	_label(race_panel,Rect2(225,678,98,32),"TEAM RADIO",15,ACCENT,true)
	labels["radio"]=_label(race_panel,Rect2(338,678,925,32),"The grid is ready.",17,WHITE)

func _make_home_ui() -> void:
	home_panel=_panel()
	_rect(home_panel,Rect2(0,0,1280,57),BG)
	_rect(home_panel,Rect2(0,0,7,57),ACCENT)
	_label(home_panel,Rect2(22,4,380,48),"GRIDFORGE    /    TEAM HQ",28,WHITE,true)
	_label(home_panel,Rect2(918,7,340,44),"2026 TECHNICAL GENERATION   /   CAREER",17,ACCENT,true,HORIZONTAL_ALIGNMENT_RIGHT)
	_rect(home_panel,Rect2(0,57,300,663),PANEL)
	_label(home_panel,Rect2(22,75,256,30),"TEAM OWNERSHIP",16,MUTED,true)
	_label(home_panel,Rect2(22,113,256,51),"GRIDFORGE",47,WHITE,true)
	_label(home_panel,Rect2(24,162,255,29),"MOTORSPORT  /  07 + 08",19,ACCENT,true)
	_rect(home_panel,Rect2(22,215,256,1),LINE)
	_label(home_panel,Rect2(22,228,256,24),"OPERATING BUDGET",15,MUTED,true)
	labels["budget"]=_label(home_panel,Rect2(22,253,252,55),"€5.00M",43,WHITE,true)
	_label(home_panel,Rect2(22,323,256,25),"CONSTRUCTORS' SCORE",15,MUTED,true)
	labels["points"]=_label(home_panel,Rect2(22,348,256,52),"0 PTS",39,WHITE,true)
	_rect(home_panel,Rect2(22,420,256,1),LINE)
	_label(home_panel,Rect2(22,433,256,24),"CAR DEVELOPMENT",15,MUTED,true)
	labels["upgrade"]=_label(home_panel,Rect2(22,460,256,35),"AERODYNAMICS • LV 0",23,WHITE,true)
	_label(home_panel,Rect2(22,497,256,30),"+0.8% pace per upgrade",17,MUTED)
	_button(home_panel,Rect2(22,538,256,53),"DEVELOP  /  €750K",_upgrade_car,false,19)
	labels["home_msg"]=_label(home_panel,Rect2(22,595,256,30),"",15,ACCENT)
	_button(home_panel,Rect2(22,642,256,45),"ASSET CREDITS & SOURCES",_show_credits,false,15)
	# Vehicle presentation is a live view of the actual 2026-derived rig.
	_rect(home_panel,Rect2(300,57,611,70),Color("#111722e8"))
	_label(home_panel,Rect2(316,61,579,24),"2026 CHASSIS   /   ACTIVE AERO CONCEPT",16,ACCENT,true)
	labels["round"]=_label(home_panel,Rect2(316,85,579,36),"ROUND 01 / SEPANG",31,WHITE,true)
	_rect(home_panel,Rect2(300,485,611,235),BG)
	_rect(home_panel,Rect2(300,485,611,3),ACCENT)
	_label(home_panel,Rect2(318,497,577,25),"GRAND PRIX CALENDAR   /   2024–25",15,MUTED,true)
	labels["circuit_name"]=_label(home_panel,Rect2(318,526,577,39),"CIRCUIT",26,WHITE,true)
	labels["track_home"]=_label(home_panel,Rect2(318,565,577,26),"5.54 KM • TRACK",17,ACCENT,true)
	_button(home_panel,Rect2(318,617,71,54),"‹",func(): _choose_track(posmod(track_id-1,RaceWorld.TRACKS.size())),false,30)
	_button(home_panel,Rect2(398,617,394,54),"BROWSE 25 CIRCUITS",_show_calendar,false,21)
	_button(home_panel,Rect2(801,617,94,54),"›",func(): _choose_track(posmod(track_id+1,RaceWorld.TRACKS.size())),false,30)
	_label(home_panel,Rect2(318,681,577,24),"24 championship venues + Sepang   •   offline",14,MUTED)
	# Race prep controls in their own card.
	_rect(home_panel,Rect2(911,57,369,663),PANEL)
	_label(home_panel,Rect2(931,76,329,34),"RACE PREPARATION",24,WHITE,true)
	_label(home_panel,Rect2(931,111,329,26),"Starting compound",16,MUTED)
	for i in range(2):
		var d:=i
		var y:=145+i*129
		_rect(home_panel,Rect2(929,y,332,119),Color("#252b38"))
		_rect(home_panel,Rect2(929,y,4,119),ACCENT)
		_label(home_panel,Rect2(943,y+4,308,32),["07   D. ARMAN","08   K. AYALA"][i],25,WHITE,true)
		var btns: Array[Button]=[]
		for j in range(3):
			var compound:=j
			var b:=_button(home_panel,Rect2(943+j*103,y+53,98,49),RaceSim.TYRES[j].to_upper(),func(): start_tyres[d]=compound; _home_tyres(d),j==1,18)
			btns.append(b)
		labels["home_tyres"+str(i)]=btns
	_label(home_panel,Rect2(931,415,329,27),"RACE DISTANCE",16,MUTED,true)
	var distances: Array[Button]=[]
	for i in range(3):
		var slot:=i
		distances.append(_button(home_panel,Rect2(931+i*110,450,105,52),["SPRINT","SHORT","FULL GP"][i],func(): lap_count=[3,6,int(world.catalog[track_id].laps)][slot]; _update_home(),i==1,18))
	labels["distances"]=distances
	labels["planned_laps"]=_label(home_panel,Rect2(931,511,329,30),"6 LAPS",22,WHITE,true)
	_button(home_panel,Rect2(931,579,329,75),"GO TO GRID  ›",_start_race,true,29)
	_label(home_panel,Rect2(931,663,329,34),"AI drives. You make the calls.",17,MUTED)

func _show_calendar() -> void:
	var p:=_panel()
	p.mouse_filter=Control.MOUSE_FILTER_STOP
	_rect(p,Rect2(0,0,1280,720),Color("#070a12f0"))
	_label(p,Rect2(40,18,1050,46),"SELECT A GRAND PRIX   /   2024–25 CALENDAR",32,WHITE,true)
	_label(p,Rect2(42,68,1100,30),"24 calendar tracks  +  Sepang heritage event",17,MUTED,true)
	_button(p,Rect2(1153,22,87,53),"CLOSE",func(): p.queue_free(),false,18)
	for i in range(world.catalog.size()):
		var vi:int=i
		var metadata:Dictionary=world.catalog[i]
		var x:=40+(i%5)*242
		var y:=114+floori(i/5.0)*112
		var tile:=_rect(p,Rect2(x,y,231,102),Color("#263640") if i==track_id else PANEL)
		_label(tile,Rect2(12,4,207,26),"%02d  /  %s"%[i,metadata.country.to_upper()],15,ACCENT,true)
		_button(tile,Rect2(10,32,211,60),str(RaceWorld.TRACKS[i]).to_upper()+"   ›",func(): p.queue_free(); _choose_track(vi),i==track_id,21)

func _show_credits() -> void:
	var p:=_panel()
	p.mouse_filter=Control.MOUSE_FILTER_STOP
	_rect(p,Rect2(0,0,1280,720),Color("#071014e7"))
	_rect(p,Rect2(224,100,832,520),PANEL)
	_label(p,Rect2(250,122,780,50),"ASSET CREDITS",28,WHITE,true)
	_label(p,Rect2(250,184,780,36),"2026 RB22: Tyler_Dave / Formula F226: CarlosCG31 • CC BY 4.0",19,WHITE,true)
	_label(p,Rect2(250,225,780,36),"GeoJSON: Tomislav Bacinger • MIT  /  OpenF1 telemetry & AgentiLoop data",18,WHITE,true)
	_label(p,Rect2(250,269,780,36),"© OpenStreetMap contributors • openstreetmap.org/copyright",17,MUTED)
	_label(p,Rect2(250,310,780,36),"Terrain: Mapzen / AWS  •  Audio: Kenney  •  Surfaces: Poly Haven",17,WHITE)
	_label(p,Rect2(250,359,780,36),"Venue scenery and gameplay are independent; no official teams or game assets.",16,MUTED)
	_label(p,Rect2(250,406,780,36),"Full attribution, derived data and license details: ASSETS.md in repository.",16,MUTED)
	_button(p,Rect2(250,505,780,64),"CLOSE",func(): p.queue_free(),true,19)

func _home_tyres(id: int) -> void:
	for j in range(3): _set_active(labels["home_tyres"+str(id)][j],j==start_tyres[id])

func _update_home() -> void:
	labels["budget"].text="€%.2fM" % (float(budget)/1000000)
	labels["points"].text="%d PTS"%championship
	labels["upgrade"].text="AERODYNAMICS • LV %d"%aero
	labels["round"].text="EVENT %02d   /   %s" % [race_number,RaceWorld.TRACKS[track_id].to_upper()]
	labels["circuit_name"].text=world.track_name
	labels["race_track"].text=str(world.catalog[track_id].location).to_upper()+" / "+str(world.catalog[track_id].country).to_upper()
	labels["track_home"].text="%.3f KM  •  %s  •  %d LAPS" % [world.track_length/1000,"TERRAIN + GPS" if world.catalog[track_id].survey else "GPS LAYOUT",world.catalog[track_id].laps]
	labels["planned_laps"].text="%d LAPS"%lap_count
	for j in range(3): _set_active(labels["distances"][j],lap_count==[3,6,int(world.catalog[track_id].laps)][j])

func _choose_track(id: int) -> void:
	if state!="home" or id==track_id: return
	var full:=lap_count>12
	track_id=id
	world.select_track(id)
	if full: lap_count=int(world.catalog[track_id].laps)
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
	viewport_container.position=Vector2(300,57)
	viewport_container.size=Vector2(611,428)
	paused=true
	if engine: engine.stop()
	race_panel.hide()
	home_panel.show()
	world.target_car=6
	world.camera_mode=4
	for i in range(world.cars.size()): world.cars[i].visible=i==6
	_update_home()
	sim.reset(world.track_length,lap_count,start_tyres,aero,race_number)
	sim.bind_track(world)
	world.render_race(sim,0.25)

func _start_race() -> void:
	sim.reset(world.track_length,lap_count,start_tyres,aero,race_number*348)
	sim.bind_track(world)
	state="race"
	viewport_container.position=Vector2(205,57)
	viewport_container.size=Vector2(1075,428)
	result_saved=false
	paused=true
	speed_scale=1
	accumulator=0
	driver=6
	next_tyre=1
	home_panel.hide()
	race_panel.show()
	world.camera_mode=0
	for car in world.cars: car.show()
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
	labels["pit_window"].text="EST. PIT LOSS  %d s   /   STINT %.1f L"%( [roundi(maxf(11.0,sim.pit_span/22.22-sim.pit_span/58.0+3.1)),maxf(0.0,(c.wear-30.0)/sim._wear_rate(c.tyre))] )
	labels["pit_count"].text="%d stops  •  %s"%[c.stops,("BOX CONFIRMED" if c.pit==1 else ("BOOST ACTIVE" if c.drs else ("IN TRAFFIC" if c.battle else "CLEAR AIR")))]
	labels["session_info"].text="TRACK 31°C  |  "+("BOOST ON" if c.drs else ("SLIPSTREAM" if c.slip>0.1 else "DRY"))
	labels["radio"].text=sim.event
	for i in range(20):
		var id:int=sim.order[i]
		var d:Dictionary=sim.cars[id]
		var row:Dictionary=rank_rows[i]
		row.bg.color=Color("#254047") if sim.is_player(id) else (Color("#202631") if i%2==0 else PANEL)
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
		_rect(result_panel,Rect2(x,y,575,40),Color("#254047") if sim.is_player(id) else PANEL)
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
		track_id=clampi(int(data.get("track_id",5)),0,RaceWorld.TRACKS.size()-1)

func _save_game() -> void:
	var file:=FileAccess.open(save_path,FileAccess.WRITE)
	if file: file.store_string(JSON.stringify({"budget":budget,"aero":aero,"points":championship,"round":race_number,"track_id":track_id}))
