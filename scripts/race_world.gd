extends Node3D
class_name RaceWorld
const CAR_MODEL = preload("res://assets/formula.glb")
const TENTS = preload("res://assets/tents.glb")
var path := Curve3D.new()
var track_length := 0.0
var cars: Array[Node3D] = []
var wheels: Array[Array] = []
var camera: Camera3D
var target_car := 6
var camera_mode := 0
var map_points := PackedVector2Array()
var sky_environment: WorldEnvironment
var rng := RandomNumberGenerator.new()
var world_ready := false
var shadow_enabled := true

func _ready() -> void:
	rng.seed=348
	_make_path()
	_make_environment()
	_make_track()
	_make_venues()
	_make_cars()
	camera=Camera3D.new()
	camera.fov=67
	camera.near=0.3
	camera.far=1600
	add_child(camera)
	camera.current=true
	world_ready=true

func _make_path() -> void:
	var coords = [Vector3(-80,0,190),Vector3(115,0,190),Vector3(255,0,184),Vector3(295,0,130),Vector3(260,0,65),Vector3(150,0,15),Vector3(155,0,-58),Vector3(255,0,-142),Vector3(214,0,-214),Vector3(69,0,-230),Vector3(-40,0,-181),Vector3(-93,0,-74),Vector3(-208,0,-80),Vector3(-287,0,-143),Vector3(-321,0,-58),Vector3(-290,0,57),Vector3(-210,0,158)]
	path.bake_interval=2.0
	for i in range(coords.size()+1):
		var idx=i%coords.size()
		var pos: Vector3=coords[idx]*1.18
		var tangent: Vector3=(coords[(idx+1)%coords.size()]-coords[(idx-1+coords.size())%coords.size()])*0.205*1.18
		path.add_point(pos,-tangent,tangent)
	track_length=path.get_baked_length()
	for i in range(201):
		var p=point(float(i)/200.0*track_length)
		map_points.append(Vector2(p.x,p.z))

func point(d: float) -> Vector3:
	return path.sample_baked(fposmod(d,track_length),true)

func tangent(d: float) -> Vector3:
	return (point(d+2.5)-point(d-2.5)).normalized()

func sideways(d: float) -> Vector3:
	var t:=tangent(d)
	return Vector3(t.z,0,-t.x)

func corner_speed(d: float) -> float:
	var a:=tangent(d-11.0)
	var b:=tangent(d+15.0)
	return clampf(1.02-absf(a.signed_angle_to(b,Vector3.UP))*0.64,0.40,1.0)

func _material(color: Color, roughness=0.88) -> StandardMaterial3D:
	var m:=StandardMaterial3D.new()
	m.albedo_color=color
	m.roughness=roughness
	return m

func _make_environment() -> void:
	sky_environment=WorldEnvironment.new()
	var e := Environment.new()
	e.background_mode=Environment.BG_SKY
	var sky:=Sky.new()
	var s:=ProceduralSkyMaterial.new()
	s.sky_top_color=Color("#6f9fc6")
	s.sky_horizon_color=Color("#b7d0e2")
	s.ground_bottom_color=Color("#65735a")
	s.ground_horizon_color=Color("#a9b9a7")
	sky.sky_material=s
	e.sky=sky
	e.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color=Color("#d5e2ed")
	e.ambient_light_energy=0.68
	e.tonemap_mode=Environment.TONE_MAPPER_FILMIC
	sky_environment.environment=e
	add_child(sky_environment)
	var sun:=DirectionalLight3D.new()
	sun.rotation_degrees=Vector3(-46,-37,0)
	sun.light_color=Color("#fff2d6")
	sun.light_energy=1.34
	sun.shadow_enabled=true
	sun.directional_shadow_max_distance=115.0
	sun.name="Sun"
	add_child(sun)
	_box(Vector3(0,-0.29,0),Vector3(1300,0.5,1140),Color("#566e39"))

func _box(pos: Vector3, size: Vector3, col: Color, parent: Node3D = self) -> MeshInstance3D:
	var n:=MeshInstance3D.new()
	var m:=BoxMesh.new()
	m.size=size
	n.mesh=m
	n.material_override=_material(col)
	n.position=pos
	parent.add_child(n)
	return n

func _ribbon(start: float, finish: float, left: float, right: float, height: float, col: Color, stripe: bool=false) -> MeshInstance3D:
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var n:=ceili((finish-start)/3.0)
	for i in range(n):
		var d0: float=lerpf(start,finish,float(i)/n)
		var d1: float=lerpf(start,finish,float(i+1)/n)
		var a:=point(d0)
		var b:=point(d1)
		a.y=height
		b.y=height
		var x:=sideways(d0)
		var y:=sideways(d1)
		var shade:=col if not stripe else (Color("#e6e8e5") if i%2==0 else Color("#bd3730"))
		for v in [a+x*left,b+y*left,b+y*right,a+x*left,b+y*right,a+x*right]:
			st.set_normal(Vector3.UP)
			st.set_color(shade)
			st.add_vertex(v)
	var mat:=_material(Color.WHITE)
	mat.vertex_color_use_as_albedo=true
	mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	var obj:=MeshInstance3D.new()
	obj.mesh=st.commit()
	obj.material_override=mat
	add_child(obj)
	return obj

func _make_track() -> void:
	_ribbon(0,track_length,-13.5,13.5,0.02,Color("#788568"))
	_ribbon(0,track_length,-7.0,7.0,0.075,Color("#353a3e"))
	_ribbon(0,track_length,-7.65,-6.85,0.10,Color.WHITE,true)
	_ribbon(0,track_length,6.85,7.65,0.10,Color.WHITE,true)
	_ribbon(0,track_length,-6.65,-6.48,0.105,Color("#deded0"))
	_ribbon(0,track_length,6.48,6.65,0.105,Color("#deded0"))
	_ribbon(track_length*0.86,track_length*1.13,8.2,14.5,0.08,Color("#45484e"))
	_ribbon(track_length*0.88,track_length*1.12,14.2,14.42,0.11,Color("#f5f3ea"))
	# Start line and grid boxes, oriented along the circuit.
	for i in range(12):
		var line:=_box(point(0)+sideways(0)*(float(i)-5.5)*1.08+Vector3(0,0.11,0), Vector3(1.08,0.035,0.8), Color("#f3f2eb") if i%2==0 else Color("#22272e"))
		line.look_at(line.position+tangent(0),Vector3.UP,true)
	for i in range(20):
		var d:float=-float(floori(i/2.0))*9.0-4.0-float(i%2)*2
		var p:=point(d)+sideways(d)*(-2.3 if i%2==0 else 2.3)
		var box:=_box(p+Vector3(0,0.115,0),Vector3(2.6,0.034,0.14),Color("#e6e4dd"))
		box.look_at(box.position+tangent(d),Vector3.UP,true)
	# Guardrails in long batches (one mesh each), not individual objects.
	_ribbon(0,track_length,-14.5,-14.1,0.47,Color("#b3bab6"))
	_ribbon(track_length*0.14,track_length*0.85,13.8,14.2,0.47,Color("#b3bab6"))

func _make_venues() -> void:
	# Paddock: connected garage block, roofs, doors, pit wall.
	for i in range(10):
		var at:=float(i)*13.0+10.0
		var base:=point(at)+sideways(at)*21.7
		var unit:=Node3D.new()
		add_child(unit)
		unit.position=base
		unit.look_at(base+tangent(at),Vector3.UP,true)
		_box(Vector3(0,2.3,0),Vector3(12,4.6,12),Color("#c5c5bc"),unit)
		_box(Vector3(0,4.8,0),Vector3(13,0.5,13.0),Color("#303f4a"),unit)
		_box(Vector3(-6.05,1.7,0),Vector3(0.14,3.4,10),Color("#2b3236"),unit)
		_box(Vector3(-6.18,3.9,0),Vector3(0.2,0.7,11.0),Color(RaceSim.COLORS[i*2]),unit)
	# Main straight grandstand.
	var stand:=Node3D.new()
	add_child(stand)
	stand.position=point(70)-sideways(70)*29.0
	stand.look_at(stand.position+tangent(70),Vector3.UP,true)
	for i in range(7):
		_box(Vector3(-i*1.4,0.35+i*0.52,0),Vector3(1.4,0.7+i*0.9,94),Color("#a5aaa6"),stand)
		_box(Vector3(-i*1.4,0.85+i*0.99,0),Vector3(1.2,0.30,91),Color("#315976") if i%2==0 else Color("#d1d9d5"),stand)
	_box(Vector3(-6,8,0),Vector3(14,0.55,96),Color("#d0d4cc"),stand)
	for z in [-42.0,0.0,42.0]:
		_box(Vector3(-12,4,z),Vector3(0.45,8,0.45),Color("#737d80"),stand)
	# Start arch.
	var arch:=Node3D.new()
	add_child(arch)
	arch.position=point(17)
	arch.look_at(arch.position+tangent(17),Vector3.UP,true)
	for x in [-8,8]:
		_box(Vector3(x,3.8,0),Vector3(0.9,7.6,0.9),Color("#444e55"),arch)
	_box(Vector3(0,7.7,0),Vector3(17,1.4,1.1),Color("#18363b"),arch)
	var sign:=Label3D.new()
	sign.text="G R I D F O R G E"
	sign.font_size=120
	sign.pixel_size=0.022
	sign.outline_size=0
	sign.modulate=Color("#d6ff43")
	sign.position=Vector3(0,7.65,-0.59)
	sign.rotation_degrees.y=180
	arch.add_child(sign)
	# Downloaded Kenney CC0 trackside tents. 
	for d in [200.0,600.0,1050.0]:
		var n:=TENTS.instantiate() as Node3D
		add_child(n)
		n.position=point(d)-sideways(d)*28.0
		n.scale=Vector3.ONE*2.3
	# Low-cost scenery: tree instances and distant hills.
	var tree_mesh:=CylinderMesh.new()
	tree_mesh.top_radius=0.0
	tree_mesh.bottom_radius=2.9
	tree_mesh.height=9.0
	tree_mesh.radial_segments=6
	tree_mesh.rings=1
	var multi:=MultiMesh.new()
	multi.transform_format=MultiMesh.TRANSFORM_3D
	multi.mesh=tree_mesh
	multi.instance_count=220
	var mi:=MultiMeshInstance3D.new()
	mi.multimesh=multi
	mi.material_override=_material(Color("#345e37"))
	add_child(mi)
	for i in range(multi.instance_count):
		var d=rng.randf_range(0,track_length)
		var side:float=1 if i%2==0 else -1
		var pos=point(d)+sideways(d)*side*rng.randf_range(49,91)
		pos.y=4.5
		var sc=rng.randf_range(0.65,1.5)
		multi.set_instance_transform(i,Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*sc),pos))
	for i in range(12):
		var a:=TAU*float(i)/12.0
		var hill:=MeshInstance3D.new()
		var m:=SphereMesh.new()
		m.radius=1
		m.height=2
		m.radial_segments=12
		m.rings=6
		hill.mesh=m
		hill.material_override=_material(Color("#546b4b"))
		hill.scale=Vector3(rng.randf_range(85,150),rng.randf_range(35,80),rng.randf_range(65,120))
		hill.position=Vector3(cos(a)*570,-10,sin(a)*490)
		add_child(hill)

func _make_cars() -> void:
	for i in range(20):
		var car:=CAR_MODEL.instantiate() as Node3D
		add_child(car)
		_apply_livery(car,Color(RaceSim.COLORS[i]),i)
		cars.append(car)
		var w: Array=[]
		for name in ["wheel_FL","wheel_FR","wheel_RL","wheel_RR"]:
			var node=car.find_child(name,true,false)
			if node: w.append(node)
		wheels.append(w)

func _apply_livery(root: Node,color: Color,id: int) -> void:
	if root is MeshInstance3D:
		var mesh_node:=root as MeshInstance3D
		if mesh_node.mesh:
			for s in range(mesh_node.mesh.get_surface_count()):
				var mat:=mesh_node.mesh.surface_get_material(s)
				if mat is StandardMaterial3D:
					if "paint_primary" in mat.resource_name or "paint_accent" in mat.resource_name:
						var m: StandardMaterial3D=mat.duplicate()
						m.albedo_color=color if "primary" in mat.resource_name else color.lightened(0.26)
						mesh_node.set_surface_override_material(s,m)
					elif "helmet" in mat.resource_name:
						var m:StandardMaterial3D=mat.duplicate()
						m.albedo_color=Color("#f2f7f4") if id%2==0 else Color("#e47c25")
						mesh_node.set_surface_override_material(s,m)
	for ch in root.get_children(): _apply_livery(ch,color,id)

func render_race(sim: RaceSim,dt: float) -> void:
	if not world_ready: return
	for i in range(cars.size()):
		var c:Dictionary=sim.cars[i]
		var d:float=c.d
		var p:=point(d)+sideways(d)*float(c.lane)+Vector3(0,0.12,0)
		var heading:=tangent(d)
		# Keep finished cars moving slowly away from the finish marker visually.
		if c.finish>0:
			p=point(d+float(i)*6.1)+sideways(d)*3.2+Vector3(0,0.12,0)
		cars[i].position=p
		cars[i].look_at(p+heading,Vector3.UP,true)
		for wheel in wheels[i]: wheel.rotate_x(dt*float(c.speed)/0.36)
	var focus:=cars[target_car].position
	var forward:=tangent(sim.cars[target_car].d)
	var side:=sideways(sim.cars[target_car].d)
	var desired:=focus-forward*12.0+Vector3(0,6.8,0)+side*3.9
	var look:=focus+forward*8.0
	if camera_mode==1:
		desired=focus+side*17.0+Vector3(0,9,0)-forward*4
		look=focus+forward*4
	elif camera_mode==2:
		desired=focus-forward*21.0+Vector3(0,34,0)
		look=focus+forward*4
	elif camera_mode==3:
		desired=focus+forward*21+side*7+Vector3(0,4.2,0)
		look=focus
	camera.position=desired if camera.position.distance_to(desired)>60 else camera.position.lerp(desired,clampf(dt*6.0,0.03,1.0))
	camera.look_at(look,Vector3.UP)
