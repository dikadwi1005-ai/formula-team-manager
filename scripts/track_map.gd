extends Control
class_name TrackMap
var course := PackedVector2Array()
var sim: RaceSim
func _draw() -> void:
	if course.is_empty() or sim==null: return
	var r := Rect2(course[0],Vector2.ZERO)
	for p in course: r=r.expand(p)
	var s:=minf((size.x-22)/r.size.x,(size.y-20)/r.size.y)
	var offset:=(size-r.size*s)/2.0-r.position*s
	var line:=PackedVector2Array()
	for p in course: line.append(p*s+offset)
	draw_polyline(line,Color("#293e45"),9,true)
	draw_polyline(line,Color("#a2b1b2"),2,true)
	draw_circle(line[0],4,Color.WHITE)
	for i in range(sim.cars.size()):
		var f:=fposmod(float(sim.cars[i].d),sim.length)/sim.length*(course.size()-1)
		var p:=course[floori(f)].lerp(course[mini(floori(f)+1,course.size()-1)],f-floorf(f))*s+offset
		draw_circle(p,4.0 if sim.is_player(i) else 2.2,Color(RaceSim.COLORS[i]))
