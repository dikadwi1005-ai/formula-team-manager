extends Node3D
class_name RaceWorld
const CAR_MODEL = preload("res://assets/formula_2026_f226.glb")
const CAR_HIGH = preload("res://assets/formula_2026_rb22.glb")
const TRACKS = ["Sepang","Monza","Melbourne","Shanghai","Suzuka","Bahrain","Jeddah","Miami","Imola","Monaco","Barcelona","Montreal","Spielberg","Silverstone","Spa","Hungaroring","Zandvoort","Baku","Singapore","Austin","Mexico City","Interlagos","Las Vegas","Lusail","Yas Marina"]
var catalog: Array=[]
var venue: Dictionary={}
var heights := PackedByteArray()
var banks := PackedFloat32Array()
var terrain_data: Dictionary={}
var geographical_detail: Dictionary={}
var terrain_classes:=PackedByteArray()
var pit_span := 480.0
var path := Curve3D.new()
var track_id := 0
var track_name := "SEPANG INTERNATIONAL CIRCUIT"
var pit_side := 1.0
var track_root: Node3D
var half_left := PackedFloat32Array()
var half_right := PackedFloat32Array()
var speed_profile := PackedFloat32Array()
var curvature_profile := PackedFloat32Array()
var pit_entry := 0.0
var pit_exit := 265.0
var bounds := Rect2()
var asphalt: StandardMaterial3D
var grass: StandardMaterial3D
var track_length := 0.0
var cars: Array[Node3D] = []
var wheels: Array[Array] = []
var tyre_rings: Array[Array] = []
var tyre_materials: Array[StandardMaterial3D]=[]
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
	_make_environment()
	select_track(track_id)
	_make_cars()
	camera=Camera3D.new()
	camera.fov=46
	camera.near=0.35
	camera.far=4500
	add_child(camera)
	camera.current=true
	world_ready=true

func select_track(id: int) -> void:
	if catalog.is_empty():
		catalog=JSON.parse_string(FileAccess.get_file_as_string("res://assets/tracks/calendar.track"))
		var packed:=FileAccess.get_file_as_bytes("res://assets/tracks/mapdetail.track")
		geographical_detail=JSON.parse_string(packed.decompress_dynamic(8388608,FileAccess.COMPRESSION_GZIP).get_string_from_utf8())
	track_id=clampi(id,0,catalog.size()-1)
	var info:Dictionary=catalog[track_id]
	track_name=str(info.name).to_upper()
	var encoded:=FileAccess.get_file_as_bytes("res://assets/tracks/"+str(info.key)+".venue.track")
	venue=JSON.parse_string(encoded.decompress_dynamic(8388608,FileAccess.COMPRESSION_GZIP).get_string_from_utf8())
	terrain_data=venue.terrain
	terrain_classes=Marshalls.base64_to_raw(str(geographical_detail.get(str(info.key),{}).get("class","")))
	heights=Marshalls.base64_to_raw(terrain_data.h)
	pit_side=float(venue.pit[0])
	if is_instance_valid(track_root):
		remove_child(track_root)
		track_root.queue_free()
	track_root=Node3D.new()
	track_root.name=TRACKS[track_id]
	add_child(track_root)
	rng.seed=348+track_id
	_make_path()
	_make_track()
	_make_venues()

func _make_path() -> void:
	path.clear_points()
	half_left.clear()
	half_right.clear()
	banks.clear()
	map_points.clear()
	var coords: Array[Vector3]=[]
	var raw: Array=venue.path
	for i in range(0,raw.size(),3):
		coords.append(Vector3(raw[i],raw[i+2],-raw[i+1]))
		half_right.append(float(venue.width)*0.5)
		half_left.append(float(venue.width)*0.5)
		banks.append(float(venue.banks[i/3]))
	bounds=Rect2(Vector2(coords[0].x,coords[0].z),Vector2.ZERO)
	for pt in coords: bounds=bounds.expand(Vector2(pt.x,pt.z))
	path.bake_interval=2.0
	for i in range(coords.size()+1):
		var idx:=i%coords.size()
		var tangent_vec: Vector3=(coords[(idx+1)%coords.size()]-coords[(idx-1+coords.size())%coords.size()])/6.0
		path.add_point(coords[idx],-tangent_vec,tangent_vec)
	track_length=path.get_baked_length()
	pit_entry=float(venue.pit[1])*track_length/float(venue.length)
	pit_exit=float(venue.pit[2])*track_length/float(venue.length)
	pit_span=fposmod(pit_exit-pit_entry,track_length)
	for i in range(401):
		var p:=point(float(i)/400.0*track_length)
		map_points.append(Vector2(p.x,p.z))
	# Curvature-derived maximum lateral acceleration and backward braking envelope.
	var n:=ceili(track_length/5.0)
	speed_profile.resize(n)
	curvature_profile.resize(n)
	for i in range(n):
		var d:=float(i)*track_length/n
		var k:=tangent(d-9).signed_angle_to(tangent(d+9),Vector3.UP)/18.0
		curvature_profile[i]=k
		speed_profile[i]=clampf(sqrt(31.5/maxf(absf(k),0.0001)),25.0,94.0)
	# Two backward passes propagate braking limits across start/finish.
	for loop in range(2):
		for i in range(n-1,-1,-1):
			var next_i:=(i+1)%n
			speed_profile[i]=minf(speed_profile[i],sqrt(speed_profile[next_i]*speed_profile[next_i]+2.0*17.5*track_length/n))

func point(d: float) -> Vector3:
	return path.sample_baked(fposmod(d,track_length),true)

func tangent(d: float) -> Vector3:
	return (point(d+3.5)-point(d-3.5)).normalized()

func sideways(d: float) -> Vector3:
	var t:=tangent(d)
	return Vector3(t.z,0,-t.x).normalized()

func _sample(values: PackedFloat32Array,d: float) -> float:
	var f:=fposmod(d,track_length)/track_length*values.size()
	var i:=floori(f)
	return lerpf(values[i],values[(i+1)%values.size()],f-i)

func width_at(d: float,side: float) -> float:
	return _sample(half_left if side>0 else half_right,d)

func corner_speed(d: float) -> float:
	return _sample(speed_profile,d)/94.0

func racing_lane(d: float) -> float:
	# Move toward the inside of a corner, with an approach set up on the outside.
	var k:=_sample(curvature_profile,d+18.0)
	var approach:=_sample(curvature_profile,d+65.0)
	var ideal:=clampf(k*125.0-approach*42.0,-2.6,2.6)
	return clampf(ideal,-width_at(d,-1)+2.0,width_at(d,1)-2.0)

func pit_progress(d: float) -> float:
	return fposmod(d-pit_entry,track_length)

func in_pit_area(d: float, margin: float=0.0) -> bool:
	return pit_progress(d+margin)<pit_span+2.0*margin

func pit_offset(d: float) -> float:
	var distance:=pit_progress(d)
	if distance>pit_span: return 0.0
	var edge:=minf(45.0,pit_span*0.24)
	var blend:=minf(smoothstep(0.0,edge,distance),smoothstep(0.0,edge,pit_span-distance))
	return pit_side*(width_at(d,pit_side)+4.7)*blend

func drs_zone(d: float) -> bool:
	return corner_speed(d)>0.96 and corner_speed(d+65)>0.91 and absf(_sample(curvature_profile,d))<0.0018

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
	var s:=PanoramaSkyMaterial.new()
	s.panorama=preload("res://assets/surfaces/sky.hdr")
	s.energy_multiplier=0.90
	sky.sky_material=s
	e.sky=sky
	e.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color=Color("#c0ccdb")
	e.ambient_light_energy=0.27
	e.ambient_light_sky_contribution=0.0
	e.tonemap_mode=Environment.TONE_MAPPER_FILMIC
	sky_environment.environment=e
	add_child(sky_environment)
	var sun:=DirectionalLight3D.new()
	sun.rotation_degrees=Vector3(-38,-49,0)
	sun.light_color=Color("#fff5e8")
	sun.light_energy=0.67
	sun.shadow_enabled=true
	sun.directional_shadow_max_distance=175.0
	sun.name="Sun"
	add_child(sun)
	grass=_photo_material(Color(0.58,0.82,0.53),preload("res://assets/surfaces/grass-color.jpg"),preload("res://assets/surfaces/grass-normal.jpg"),0.31,1.0,0.26)
	asphalt=_photo_material(Color(0.86,0.9,0.94),preload("res://assets/surfaces/asphalt-color.jpg"),preload("res://assets/surfaces/asphalt-normal.jpg"),0.48,0.96,0.36)
	asphalt.roughness_texture=preload("res://assets/surfaces/asphalt-rough.jpg")
	asphalt.roughness_texture_channel=BaseMaterial3D.TEXTURE_CHANNEL_RED

func _photo_material(tint: Color,diffuse: Texture2D,normal: Texture2D,uv_scale: float,rough: float,normal_strength: float) -> StandardMaterial3D:
	var m:=_material(tint,rough)
	m.albedo_texture=diffuse
	m.normal_enabled=true
	m.normal_texture=normal
	m.normal_scale=normal_strength
	m.uv1_triplanar=true
	m.uv1_world_triplanar=true
	m.uv1_scale=Vector3.ONE*uv_scale
	m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	return m

func _grain_material(low: Color,high: Color,scale_factor: float,rough: float) -> StandardMaterial3D:
	var random:=RandomNumberGenerator.new()
	random.seed=435
	var img:=Image.create_empty(128,128,false,Image.FORMAT_RGB8)
	for y in range(128):
		for x in range(128):
			var wave:=sin(x*0.091)*cos(y*0.11)*0.095
			img.set_pixel(x,y,low.lerp(high,clampf(random.randf()*0.58+0.20+wave,0,1)))
	img.generate_mipmaps()
	var m:=_material(Color.WHITE,rough)
	m.albedo_texture=ImageTexture.create_from_image(img)
	m.uv1_triplanar=true
	m.uv1_scale=Vector3.ONE*scale_factor
	m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	return m

func _box(pos: Vector3, size: Vector3, col: Color, parent: Node3D = null) -> MeshInstance3D:
	var n:=MeshInstance3D.new()
	var m:=BoxMesh.new()
	m.size=size
	n.mesh=m
	n.material_override=_material(col)
	n.position=pos
	(track_root if parent==null else parent).add_child(n)
	return n

# Road widths follow the public geometric survey. All meshes and scenery are generated independently.
func _strip(kind: String, material: StandardMaterial3D, start: float=0.0, finish: float=-1.0, side: float=1.0) -> MeshInstance3D:
	if finish<0: finish=track_length
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var n:=ceili((finish-start)/2.5)
	for i in range(n):
		var d0:=lerpf(start,finish,float(i)/n)
		var d1:=lerpf(start,finish,float(i+1)/n)
		if kind=="curb" and absf(_sample(curvature_profile,(d0+d1)*0.5))<0.0035: continue
		if kind=="rail" and side==pit_side and in_pit_area(d0,35): continue
		var r0:=_cross_section(kind,d0,side)
		var r1:=_cross_section(kind,d1,side)
		var col:=Color.WHITE
		if kind=="curb": col=Color("#c53c37") if i%2==0 else Color("#f0eadd")
		if kind=="rubber": col=Color(0.13,0.13,0.14,0.16)
		var a:=point(d0)
		var b:=point(d1)
		var x:=sideways(d0)
		var y:=sideways(d1)
		var bank0:=_sample(banks,d0)
		var bank1:=_sample(banks,d1)
		var verts: Array[Vector3]=[a+x*r0.x+Vector3.UP*(r0.z+bank0*r0.x),b+y*r1.x+Vector3.UP*(r1.z+bank1*r1.x),b+y*r1.y+Vector3.UP*(r1.z+bank1*r1.y),a+x*r0.x+Vector3.UP*(r0.z+bank0*r0.x),b+y*r1.y+Vector3.UP*(r1.z+bank1*r1.y),a+x*r0.y+Vector3.UP*(r0.z+bank0*r0.y)]
		for v in verts:
			st.set_normal(Vector3.UP)
			st.set_color(col)
			st.set_uv(Vector2(v.x,v.z)*0.25)
			st.add_vertex(v)
	var obj:=MeshInstance3D.new()
	obj.mesh=st.commit()
	obj.material_override=material
	track_root.add_child(obj)
	return obj

func _cross_section(kind: String,d: float,side: float) -> Vector3:
	var left:=width_at(d,1)
	var right:=width_at(d,-1)
	var edge:=width_at(d,side)*side
	match kind:
		"road": return Vector3(-right,left,0.075)
		"verge": return Vector3(-right-5.0,left+5.0,0.035)
		"runoff": return Vector3(edge,edge+side*9.0,0.045)
		"curb": return Vector3(edge-side*0.17,edge+side*0.83,0.106)
		"edge": return Vector3(edge-side*0.27,edge-side*0.10,0.103)
		"rubber":
			var lane:=racing_lane(d)
			return Vector3(lane-0.66,lane+0.66,0.088)
		"rail": return Vector3(edge+side*9.0,edge+side*9.26,0.62)
		"pit":
			var lane:=pit_offset(d)
			return Vector3(lane-3.2,lane+3.2,0.09)
		"pitmark":
			var lane:=pit_offset(d)+side*2.95
			return Vector3(lane-0.09,lane+0.09,0.12)
	return Vector3.ZERO

func _flat_material(color: Color) -> StandardMaterial3D:
	var m:=_material(color)
	m.cull_mode=BaseMaterial3D.CULL_DISABLED
	return m

func _make_track() -> void:
	_make_terrain()
	asphalt.cull_mode=BaseMaterial3D.CULL_DISABLED
	var curb:=_flat_material(Color.WHITE)
	curb.vertex_color_use_as_albedo=true
	var rubber:=_flat_material(Color.WHITE)
	rubber.vertex_color_use_as_albedo=true
	rubber.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	var runoff:=_grain_material(Color("#6f6e65"),Color("#979184"),0.25,1.0)
	runoff.cull_mode=BaseMaterial3D.CULL_DISABLED
	_strip("verge",_flat_material(Color("#656b58")))
	for side in [-1.0,1.0]:
		# Paved/gravel escape surfaces at demanding braking zones.
		for i in range(0,ceili(track_length/135.0)):
			var d:=i*135.0
			if corner_speed(d+30)<0.79 and not in_pit_area(d,50):
				_strip("runoff",runoff,d,minf(d+95,track_length),side)
	_strip("road",asphalt)
	_strip("rubber",rubber)
	for side in [-1.0,1.0]:
		_strip("curb",curb,0,track_length,side)
		_strip("edge",_flat_material(Color("#b2b5b4")),0,track_length,side)
		_strip("rail",_flat_material(Color("#88928f")),0,track_length,side)
		_barrier_face(side,0.16,0.70,Color("#727879"))
		_barrier_face(side,1.72,1.76,Color("#7e8987"))
		_barrier_face(side,2.14,2.18,Color("#7e8987"))
	_strip("pit",asphalt,pit_entry,pit_entry+pit_span,pit_side)
	_strip("pitmark",_flat_material(Color("#e9e6d2")),pit_entry+31,pit_entry+pit_span-40,pit_side)
	var width:=width_at(0,1)+width_at(0,-1)
	var count:=ceili(width)
	for i in range(count):
		var x:=-width_at(0,-1)+(i+0.5)*width/count
		var line:=_box(point(0)+sideways(0)*x+Vector3(0,0.115,0),Vector3(width/count,0.032,0.65),Color("#f3f2eb") if i%2==0 else Color("#22272e"))
		line.look_at(line.position+tangent(0),Vector3.UP,true)
	for i in range(20):
		var d:float=-float(floori(i/2.0))*9.0-4.0-float(i%2)*2
		var p:=point(d)+sideways(d)*(-2.3 if i%2==0 else 2.3)
		var grid_box:=_box(p+Vector3(0,0.115,0),Vector3(2.7,0.032,0.13),Color("#e6e4dd"))
		grid_box.look_at(grid_box.position+tangent(d),Vector3.UP,true)
	# Instanced guardrail posts and fence uprights; no hundreds of independent draw calls.
	var posts: Array[Transform3D]=[]
	var barriers: Array[Transform3D]=[]
	var markers: Array[Transform3D]=[]
	for i in range(ceili(track_length/12.0)):
		var d:=i*12.0
		for side in [-1.0,1.0]:
			if side==pit_side and in_pit_area(d,35): continue
			var p:Vector3=point(d)+sideways(d)*side*(width_at(d,side)+9.1)
			posts.append(Transform3D(Basis.IDENTITY,p+Vector3.UP*1.15))
			if i%3==0:
				var heading:=Basis.looking_at(tangent(d),Vector3.UP,true)
				barriers.append(Transform3D(heading,p+Vector3.UP*0.31))
		if corner_speed(d+80)<corner_speed(d)-0.14 and i%2==0:
			var p:=point(d)-sideways(d)*(width_at(d,-1)+2.7)
			markers.append(Transform3D(Basis.looking_at(tangent(d),Vector3.UP,true),p+Vector3.UP*0.85))
	_batch_box(posts,Vector3(0.12,2.3,0.12),Color("#737b79"))
	_batch_box(barriers,Vector3(0.38,0.68,12.0),Color("#788081"))
	_batch_box(markers,Vector3(1.05,0.85,0.12),Color("#e2e4dd"))

func _barrier_face(side: float,bottom: float,top: float,col: Color) -> void:
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var n:=ceili(track_length/5.0)
	for i in range(n):
		var d0:=float(i)*track_length/n
		var d1:=float(i+1)*track_length/n
		if side==pit_side and in_pit_area(d0,35): continue
		var a:=point(d0)+sideways(d0)*side*(width_at(d0,side)+9.08)
		var b:=point(d1)+sideways(d1)*side*(width_at(d1,side)+9.08)
		for v in [a+Vector3.UP*bottom,b+Vector3.UP*bottom,b+Vector3.UP*top,a+Vector3.UP*bottom,b+Vector3.UP*top,a+Vector3.UP*top]:
			st.set_normal(-sideways(d0)*side)
			st.add_vertex(v)
	var instance:=MeshInstance3D.new()
	instance.mesh=st.commit()
	instance.material_override=_flat_material(col)
	track_root.add_child(instance)

func _batch(mesh: Mesh,transforms: Array[Transform3D],mat: Material) -> void:
	if transforms.is_empty(): return
	var multi:=MultiMesh.new()
	multi.transform_format=MultiMesh.TRANSFORM_3D
	multi.mesh=mesh
	multi.instance_count=transforms.size()
	for i in range(transforms.size()): multi.set_instance_transform(i,transforms[i])
	var mi:=MultiMeshInstance3D.new()
	mi.multimesh=multi
	mi.material_override=mat
	track_root.add_child(mi)

func _batch_box(transforms: Array[Transform3D],size: Vector3,col: Color) -> void:
	var m:=BoxMesh.new()
	m.size=size
	_batch(m,transforms,_material(col))

func _terrain_vertex(ix: int, iy: int) -> Vector3:
	var nx:=int(terrain_data.nx)
	var h:=float(heights.decode_s16((iy*nx+ix)*2))*0.1
	return Vector3(float(terrain_data.x)+ix*float(terrain_data.step),h,-float(terrain_data.y)-iy*float(terrain_data.step))

func terrain_height(x: float,z: float) -> float:
	var nx:=int(terrain_data.nx)
	var ny:=int(terrain_data.ny)
	var u:=clampf((x-float(terrain_data.x))/float(terrain_data.step),0,nx-1.001)
	var v:=clampf((-z-float(terrain_data.y))/float(terrain_data.step),0,ny-1.001)
	var ix:=floori(u)
	var iy:=floori(v)
	return lerpf(lerpf(_terrain_vertex(ix,iy).y,_terrain_vertex(ix+1,iy).y,u-ix),lerpf(_terrain_vertex(ix,iy+1).y,_terrain_vertex(ix+1,iy+1).y,u-ix),v-iy)

func _terrain_color(ix: int,iy: int) -> Color:
	var default_color:=Color("#737b58")
	match str(venue.style):
		"desert": default_color=Color("#9c8664")
		"urban": default_color=Color("#666b66")
		"coast","dry": default_color=Color("#8d9271")
	var index:=iy*int(terrain_data.nx)+ix
	if index>=terrain_classes.size(): return default_color
	match int(terrain_classes[index]):
		1: return Color("#7a8453")
		2: return Color("#627d4d")
		3: return Color("#777954")
		4: return Color("#b19b77")
		5: return Color("#857d6a")
		6: return Color("#64696b")
	return default_color

func _make_terrain() -> void:
	var nx:=int(terrain_data.nx)
	var ny:=int(terrain_data.ny)
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for iy in range(ny-1):
		for ix in range(nx-1):
			var a:=_terrain_vertex(ix,iy)
			var b:=_terrain_vertex(ix+1,iy)
			var c:=_terrain_vertex(ix+1,iy+1)
			var d:=_terrain_vertex(ix,iy+1)
			var n:Vector3=(c-a).cross(b-a).normalized()
			if n.y<0: n=-n
			var palette:Array[Color]=[_terrain_color(ix,iy),_terrain_color(ix+1,iy),_terrain_color(ix+1,iy+1),_terrain_color(ix,iy),_terrain_color(ix+1,iy+1),_terrain_color(ix,iy+1)]
			var verts:Array[Vector3]=[a,b,c,a,c,d]
			for j in range(6):
				var v:=verts[j]
				st.set_color(palette[j])
				st.set_normal(n)
				st.set_uv(Vector2(v.x,v.z)*0.17)
				st.add_vertex(v)
	var mesh:=MeshInstance3D.new()
	mesh.mesh=st.commit()
	var surface:StandardMaterial3D=grass.duplicate()
	surface.cull_mode=BaseMaterial3D.CULL_DISABLED
	match str(venue.style):
		"desert": 
			surface=_grain_material(Color("#b4b1a9"),Color("#ded9cb"),0.12,1.0)
			surface.cull_mode=BaseMaterial3D.CULL_DISABLED
		"coast","dry": surface.albedo_color=Color.WHITE
		"urban": surface.albedo_color=Color.WHITE
		_: surface.albedo_color=Color.WHITE
	surface.vertex_color_use_as_albedo=true
	surface.albedo_color=Color.WHITE
	mesh.material_override=surface
	track_root.add_child(mesh)
	# Surrounding base plane is below the lowest mapped terrain, never above the road.
	var low:=10000.0
	for i in range(0,heights.size(),2): low=minf(low,heights.decode_s16(i)*0.1)
	var base:=_box(Vector3(bounds.get_center().x,low-0.9,bounds.get_center().y),Vector3(9500,0.6,9500),Color("#777b69") if venue.style!="desert" else Color("#9f8f72"))

func _make_mapped_roads() -> void:
	var entry:Dictionary=geographical_detail.get(str(venue.key),{})
	var roads:Array=entry.get("roads",[])
	if roads.is_empty(): return
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for segment in roads:
		var a:=Vector2(segment[1],-float(segment[2]))
		var b:=Vector2(segment[3],-float(segment[4]))
		var side:Vector2=(b-a).normalized().orthogonal()*float(segment[0])*0.5
		for p in [a-side,b-side,b+side,a-side,b+side,a+side]:
			st.set_normal(Vector3.UP)
			st.set_uv(p*0.25)
			st.add_vertex(Vector3(p.x,terrain_height(p.x,p.y)+0.065,p.y))
	var mesh:=MeshInstance3D.new()
	mesh.mesh=st.commit()
	mesh.material_override=_flat_material(Color("#55595b"))
	track_root.add_child(mesh)

func _poly_points(values: Array, skip: int) -> PackedVector2Array:
	var points:=PackedVector2Array()
	for i in range(skip,values.size(),2): points.append(Vector2(values[i],-float(values[i+1])))
	return points

func _emit_triangle(st: SurfaceTool,a: Vector3,b: Vector3,c: Vector3,col: Color,normal: Vector3) -> void:
	for p in [a,b,c]:
		st.set_color(col)
		st.set_normal(normal)
		st.add_vertex(p)

func _make_venues() -> void:
	_make_mapped_roads()
	# OSM building footprints extruded at their real locations; heights are mapped estimates.
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var emitted:=false
	for entry in venue.buildings:
		var pts:=_poly_points(entry,2)
		var triangles:=Geometry2D.triangulate_polygon(pts)
		if triangles.is_empty(): continue
		var center:=Vector2.ZERO
		for p in pts: center+=p
		center/=pts.size()
		var bottom:=terrain_height(center.x,center.y)-0.25
		var h:=clampf(float(entry[0]),2.8,62.0)
		var roof:=bottom+h
		var shade:=rng.randf_range(0.88,1.11)
		var wall:=Color("#777c7e")*shade if int(entry[1])==0 else Color("#555b65")*shade
		var top:=Color("#575f65")*shade if int(entry[1])==0 else Color("#8b9393")
		wall.a=1
		top.a=1
		for i in range(0,triangles.size(),3):
			var a:Vector2=pts[triangles[i]]
			var b:Vector2=pts[triangles[i+1]]
			var c:Vector2=pts[triangles[i+2]]
			_emit_triangle(st,Vector3(a.x,roof,a.y),Vector3(b.x,roof,b.y),Vector3(c.x,roof,c.y),top,Vector3.UP)
			emitted=true
		for i in range(pts.size()):
			var a:=pts[i]
			var b:=pts[(i+1)%pts.size()]
			var norm:=Vector3(b.y-a.y,0,a.x-b.x).normalized()
			if norm.dot(Vector3((a.x+b.x)*0.5-center.x,0,(a.y+b.y)*0.5-center.y))<0: norm=-norm
			var a0:=Vector3(a.x,bottom,a.y)
			var b0:=Vector3(b.x,bottom,b.y)
			var a1:=Vector3(a.x,roof,a.y)
			var b1:=Vector3(b.x,roof,b.y)
			_emit_triangle(st,a0,b0,b1,wall,norm)
			_emit_triangle(st,a0,b1,a1,wall,norm)
			# Individually spaced window bays at every mapped building edge.
			var length:=a.distance_to(b)
			if length>3.0:
				var columns:=mini(18,maxi(1,roundi(length/3.4)))
				for floor_index in range(0,mini(15,floori(h/3.2))):
					var lo:=bottom+0.8+float(floor_index)*3.2
					var hi:=minf(lo+1.55,roof-0.22)
					if hi<lo: continue
					for cidx in range(columns):
						var shift:=norm*0.09
						var aa:=a.lerp(b,(float(cidx)+0.13)/columns)
						var bb:=a.lerp(b,(float(cidx)+0.86)/columns)
						var glass:=Color("#303b43") if cidx%3!=0 else Color("#53606a")
						_emit_triangle(st,Vector3(aa.x,lo,aa.y)+shift,Vector3(bb.x,lo,bb.y)+shift,Vector3(bb.x,hi,bb.y)+shift,glass,norm)
						_emit_triangle(st,Vector3(aa.x,lo,aa.y)+shift,Vector3(bb.x,hi,bb.y)+shift,Vector3(aa.x,hi,aa.y)+shift,glass,norm)
	if emitted:
		var m:=MeshInstance3D.new()
		m.mesh=st.commit()
		var mat:=_flat_material(Color.WHITE)
		mat.vertex_color_use_as_albedo=true
		m.material_override=mat
		track_root.add_child(m)
	for entry in venue.water:
		var pts:=_poly_points(entry,1)
		var tri:=Geometry2D.triangulate_polygon(pts)
		if tri.is_empty(): continue
		var ws:=SurfaceTool.new()
		ws.begin(Mesh.PRIMITIVE_TRIANGLES)
		for i in tri:
			var p:=pts[i]
			ws.set_normal(Vector3.UP)
			ws.add_vertex(Vector3(p.x,float(entry[0]),p.y))
		var water:=MeshInstance3D.new()
		water.mesh=ws.commit()
		water.material_override=_flat_material(Color("#427b92"))
		track_root.add_child(water)
	var trees: Array=venue.trees.duplicate()
	if not venue.survey and venue.style in ["forest","park"]:
		# Unsurveyed venues: clearly approximated vegetation.
		for i in range(350):
			var d:=rng.randf_range(0,track_length)
			var p:=point(d)+sideways(d)*(1 if i%2==0 else -1)*rng.randf_range(40,105)
			trees.append([p.x,-p.z,0])
	var trunks: Array[Transform3D]=[]
	var crowns: Array[Transform3D]=[]
	var conifers: Array[Transform3D]=[]
	var leaves: Array[Transform3D]=[]
	var desert:bool=venue.style=="desert"
	var palms: Array[Transform3D]=[]
	var tree_index:=0
	for tree in trees:
		tree_index+=1
		if desert and tree_index%9!=0: continue
		var x:=float(tree[0])
		var z:=-float(tree[1])
		var p:=Vector3(x,terrain_height(x,z),z)
		var scale_factor:=rng.randf_range(0.85,1.6)
		trunks.append(Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*scale_factor),p+Vector3.UP*2.2*scale_factor))
		var tr:=Transform3D(Basis.IDENTITY.scaled(Vector3(scale_factor,scale_factor*1.25,scale_factor)),p+Vector3.UP*5.1*scale_factor)
		if desert:
			palms.append(Transform3D(Basis.IDENTITY.scaled(Vector3(scale_factor,scale_factor,scale_factor)),p+Vector3.UP*4.6*scale_factor))
		elif int(tree[2])==1: conifers.append(tr)
		else:
			# Model canopy as clustered small crowns and textured foliage, avoiding single spheres.
			for j in range(5):
				var angle:=float(j)*TAU/5.0
				var q:=p+Vector3(cos(angle)*1.35,4.4+rng.randf_range(-0.15,1.5),sin(angle)*1.35)*scale_factor
				crowns.append(Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*scale_factor*0.67),q))
			for j in range(12):
				var angle:=rng.randf_range(0,TAU)
				var q:=p+Vector3(cos(angle)*rng.randf_range(1.3,2.8),rng.randf_range(3.6,6.4),sin(angle)*rng.randf_range(1.3,2.8))*scale_factor
				leaves.append(Transform3D(Basis.from_euler(Vector3(rng.randf_range(-0.5,0.5),angle,rng.randf_range(-0.8,0.8))).scaled(Vector3.ONE*scale_factor),q))
	var crown:=SphereMesh.new()
	crown.radius=2.5
	crown.height=5.0
	crown.radial_segments=9
	crown.rings=5
	_batch(crown,crowns,_material(Color("#314639")))
	var pine:=CylinderMesh.new()
	pine.top_radius=0.08
	pine.bottom_radius=2.25
	pine.height=6.9
	pine.radial_segments=10
	_batch(pine,conifers,_material(Color("#263e31")))
	var trunk:=CylinderMesh.new()
	trunk.top_radius=0.18
	trunk.bottom_radius=0.29
	trunk.height=4.5
	trunk.radial_segments=6
	_batch(trunk,trunks,_material(Color("#665746")))
	var leaf_mesh:=QuadMesh.new()
	leaf_mesh.size=Vector2(2.9,3.1)
	var leaf_shader:=Shader.new()
	leaf_shader.code="""shader_type spatial;
render_mode cull_disabled,depth_draw_opaque;
uniform sampler2D leaf_color : source_color,filter_linear_mipmap;
uniform sampler2D leaf_alpha : filter_linear_mipmap;
void fragment(){
vec2 uv=UV*vec2(.33,.61)+vec2(.52,.03);
ALBEDO=texture(leaf_color,uv).rgb*vec3(.57,.70,.51);
ALPHA=texture(leaf_alpha,uv).r;
ALPHA_SCISSOR_THRESHOLD=.62;
ROUGHNESS=.94;
SPECULAR=.12;
}"""
	var leaf_mat:=ShaderMaterial.new()
	leaf_mat.shader=leaf_shader
	leaf_mat.set_shader_parameter("leaf_color",preload("res://assets/surfaces/leaves-color.jpg"))
	leaf_mat.set_shader_parameter("leaf_alpha",preload("res://assets/surfaces/leaves-alpha.jpg"))
	_batch(leaf_mesh,leaves,leaf_mat)
	# Palm crowns for desert venue landscaping, instanced original geometry.
	var fronds:=SurfaceTool.new()
	fronds.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(9):
		var angle:=float(i)*TAU/9.0
		var radial:=Vector3(cos(angle),0,sin(angle))
		var cross:=Vector3(-sin(angle),0,cos(angle))
		for j in range(5):
			var a:=float(j)/5.0
			var b:=float(j+1)/5.0
			var p0:=radial*a*3.0+Vector3.UP*(sin(a*PI)*0.8-a*0.75)
			var p1:=radial*b*3.0+Vector3.UP*(sin(b*PI)*0.8-b*0.75)
			var w:=sin((a+0.1)*PI)*0.55
			_emit_triangle(fronds,p0-cross*w,p1,p0+cross*w,Color("#566545"),Vector3.UP)
	var pm:=_flat_material(Color("#586c46"))
	_batch(fronds.commit(),palms,pm)
	# Original track-side timing gantry and pit box markers.
	var arch:=Node3D.new()
	track_root.add_child(arch)
	arch.position=point(4)
	arch.look_at(arch.position+tangent(4),Vector3.UP,true)
	var w:=width_at(4,1)+width_at(4,-1)+4.0
	for x in [-w/2,w/2]: _box(Vector3(x,4,0),Vector3(0.45,8,0.45),Color("#30343a"),arch)
	_box(Vector3(0,8,0),Vector3(w+0.5,1.18,1.0),Color("#242b36"),arch)
	var sign:=Label3D.new()
	sign.text=TRACKS[track_id].to_upper()+"  /  GRAND PRIX"
	sign.font_size=96
	sign.pixel_size=0.013
	sign.modulate=Color("#f5f5f2")
	sign.position=Vector3(0,8,-0.52)
	sign.rotation_degrees.y=180
	arch.add_child(sign)
	for i in range(10):
		var d:=pit_entry+pit_span*(0.28+0.045*float(i))
		var p:=point(d)+sideways(d)*pit_offset(d)
		var mark:=_box(p+Vector3.UP*0.18,Vector3(2.1,0.035,0.18),Color("#f3eae0"))
		mark.look_at(p+tangent(d),Vector3.UP,true)

func _make_cars() -> void:
	var ring_mesh:=TorusMesh.new()
	ring_mesh.inner_radius=0.303
	ring_mesh.outer_radius=0.312
	ring_mesh.rings=24
	ring_mesh.ring_segments=6
	var shadow_mesh:=PlaneMesh.new()
	shadow_mesh.size=Vector2(2.7,5.7)
	var shadow_shader:=Shader.new()
	shadow_shader.code="""shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
void fragment(){
vec2 p = (UV-vec2(0.5))*2.0;
float r = length(p*vec2(1.0,0.94));
ALBEDO=vec3(0.025);
ALPHA=0.42*(1.0-smoothstep(0.45,1.0,r));
}"""
	var shadow_material:=ShaderMaterial.new()
	shadow_material.shader=shadow_shader
	for colour in RaceSim.TYRE_COLOR:
		tyre_materials.append(_material(Color(colour),0.74))
	# Hero models are reserved for the managed cars; rivals get the detailed LOD1.
	for i in range(20):
		var car: Node3D=(CAR_HIGH if i==6 or i==7 else CAR_MODEL).instantiate()
		add_child(car)
		_apply_livery(car,Color(RaceSim.COLORS[i]),i)
		cars.append(car)
		var helmet:=MeshInstance3D.new()
		var hm:=SphereMesh.new()
		hm.radius=0.115
		hm.height=0.24
		hm.radial_segments=16
		hm.rings=8
		helmet.mesh=hm
		helmet.position=Vector3(0,0.83,-0.27)
		helmet.material_override=_material(Color("#eff0eb") if i%2==0 else Color("#dd7344"),0.28)
		car.add_child(helmet)
		var visor:=MeshInstance3D.new()
		visor.mesh=hm
		visor.scale=Vector3(1.01,0.37,1.01)
		visor.position=Vector3(0,0.84,-0.24)
		visor.material_override=_material(Color("#121a22"),0.16)
		car.add_child(visor)
		var contact_shadow:=MeshInstance3D.new()
		contact_shadow.mesh=shadow_mesh
		contact_shadow.material_override=shadow_material
		contact_shadow.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		contact_shadow.position.y=-0.008
		car.add_child(contact_shadow)
		var w: Array=[]
		var rings: Array=[]
		for wheel_name in ["wheel_FL","wheel_FR","wheel_RL","wheel_RR"]:
			var node:=car.find_child(wheel_name,true,false) as Node3D
			if node:
				w.append(node)
				var ring:=MeshInstance3D.new()
				ring.mesh=ring_mesh
				ring.rotation_degrees.z=90.0
				ring.position.x=(1.0 if node.position.x>0 else -1.0)*0.18
				ring.material_override=tyre_materials[1]
				node.add_child(ring)
				rings.append(ring)
		wheels.append(w)
		tyre_rings.append(rings)

func _apply_livery(root: Node,color: Color,id: int) -> void:
	if root is MeshInstance3D:
		var mesh_node:=root as MeshInstance3D
		if mesh_node.mesh:
			for s in range(mesh_node.mesh.get_surface_count()):
				var mat:=mesh_node.mesh.surface_get_material(s)
				if mat is StandardMaterial3D:
					if "paint_primary" in mat.resource_name or "paint_accent" in mat.resource_name or "paint_secondary" in mat.resource_name:
						var m: StandardMaterial3D=mat.duplicate()
						m.metallic=0.10
						m.roughness=0.44
						m.albedo_color=color.darkened(0.20) if "primary" in mat.resource_name else (Color("#14191d") if "secondary" in mat.resource_name and id%4<2 else (Color("#e7e7de") if "secondary" in mat.resource_name else color.lightened(0.27)))
						mesh_node.set_surface_override_material(s,m)
					elif "helmet" in mat.resource_name:
						var m:StandardMaterial3D=mat.duplicate()
						m.albedo_color=Color("#f2f7f4") if id%2==0 else Color("#e47c25")
						mesh_node.set_surface_override_material(s,m)
	for ch in root.get_children(): _apply_livery(ch,color,id)

func render_race(sim: RaceSim,dt: float,animation_rate: float=0.0) -> void:
	if not world_ready: return
	for i in range(cars.size()):
		var c:Dictionary=sim.cars[i]
		var d:float=c.d
		var p:=point(d)+sideways(d)*float(c.lane)+Vector3(0,0.12+_sample(banks,d)*float(c.lane),0)
		var heading:=tangent(d)
		if c.pit>=2 and c.finish==0:
			heading=(point(d+2)+sideways(d+2)*pit_offset(d+2)-point(d-2)-sideways(d-2)*pit_offset(d-2)).normalized()
		# Keep finished cars moving slowly away from the finish marker visually.
		if c.finish>0:
			p=point(d+float(i)*6.1)+sideways(d)*3.2+Vector3(0,0.12,0)
		cars[i].position=p
		cars[i].look_at(p+heading,Vector3.UP,true)
		for wheel in wheels[i]: wheel.rotate_x(dt*animation_rate*float(c.speed)/0.36)
		for ring in tyre_rings[i]:
			ring.material_override=tyre_materials[int(c.tyre)]
	var focus:=cars[target_car].position
	var forward:=tangent(sim.cars[target_car].d)
	var side:=sideways(sim.cars[target_car].d)
	var desired:=focus-forward*9.5+Vector3(0,3.5,0)+side*0.8
	var look:=focus+forward*2.2
	if camera_mode==1:
		var camera_d:=floorf((fposmod(sim.cars[target_car].d,track_length)+20.0)/80.0)*80.0+33.0
		var camera_side:=sideways(camera_d)
		desired=point(camera_d)-camera_side*(width_at(camera_d,-1)+11.5)+Vector3.UP*5.8
		look=focus+forward*2.0
	elif camera_mode==2:
		desired=focus-forward*21.0+Vector3(0,34,0)
		look=focus+forward*4
	elif camera_mode==3:
		desired=focus+forward*11+side*7+Vector3(0,3.0,0)
		look=focus
	if camera_mode==4:
		desired=focus+forward*6.0+side*5.2+Vector3.UP*2.1
		look=focus+Vector3.UP*0.5
	camera.position=desired if camera.position.distance_to(desired)>30 else camera.position.lerp(desired,clampf(dt*6.0,0.03,1.0))
	camera.look_at(look,Vector3.UP)
