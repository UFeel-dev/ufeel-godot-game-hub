# * plays the hub with real key presses: first start, one door, its room, the pause menu and the way back
extends SceneTree

const HUB := "res://Hub/Scenes/GameHub.tscn"
const FAILED := 1
const STEP_SECONDS := 60.0

var door := 1


func _initialize() -> void:
	for argument in OS.get_cmdline_user_args():
		if argument.begins_with("--door="):
			door = argument.trim_prefix("--door=").to_int()
	change_scene_to_file(HUB)
	_play()


func _play() -> void:
	await _seconds(2.0)
	await _press(KEY_ENTER)
	await _seconds(2.0)
	await _press(KEY_ESCAPE)
	await _seconds(1.0)
	await _press(KEY_ENTER)
	await _seconds(1.0)

	var hub := current_scene
	var loader := hub.get_node("SceneLoader")
	var player: Node3D = get_first_node_in_group("Player")
	await _type_door()
	await _press(KEY_ENTER)
	await _seconds(8.0)

	_hold(KEY_D, true)
	if not await _until(func() -> bool: return player.global_position.x > 1.6, "the player steps aside from the console"):
		return
	_hold(KEY_D, false)
	_hold(KEY_W, true)
	if not await _until(func() -> bool: return player.global_position.z < -4.0, "the player passes the console"):
		return
	_hold(KEY_W, false)
	_hold(KEY_A, true)
	if not await _until(func() -> bool: return player.global_position.x < 0.1, "the player faces the stairs"):
		return
	_hold(KEY_A, false)

	_hold(KEY_W, true)
	if not await _until(func() -> bool: return player.global_position.z < -19.0, "the player reaches the door"):
		return
	_hold(KEY_W, false)
	await _press(KEY_E)
	if not await _until(func() -> bool: return not loader.get("IsLoading") and _game(hub) != null, "the door opens"):
		return
	if not loader.get("HasPendingRoom"):
		await _seconds(3.0)
		_done("door %d opens %s" % [door, _game(hub).name])
		return

	var room := _game(hub).name
	var portal: Node = loader.get("portal")
	_hold(KEY_W, true)
	if not await _until(func() -> bool: return portal.get("InRoom"), "the player enters the room"):
		return
	await _seconds(1.0)
	_hold(KEY_W, false)

	await _press(KEY_F4)
	if not await _until(func() -> bool: return Engine.time_scale == 0.0, "a panel stops the game"):
		return
	await _press(KEY_F4)
	if not await _until(func() -> bool: return Engine.time_scale == 1.0, "the closed panel resumes the game"):
		return

	await _press(KEY_ESCAPE)
	if not await _until(func() -> bool: return Engine.time_scale == 0.0, "the pause menu stops the game"):
		return
	var left := hub.get_instance_id()
	await _press(KEY_DOWN)
	await _press(KEY_DOWN)
	await _press(KEY_ENTER)
	if not await _until(func() -> bool: return current_scene != null and current_scene.get_instance_id() != left, "the lobby comes back"):
		return
	await _seconds(1.0)
	if Engine.time_scale != 1.0:
		_fail("the lobby is not running")
		return

	hub = current_scene
	loader = hub.get_node("SceneLoader")
	portal = loader.get("portal")
	await _type_door()
	await _press(KEY_Q)
	if not await _until(func() -> bool: return portal.get("InRoom") and not loader.get("IsEntering"), "the key enters the room directly"):
		return
	await _seconds(1.0)
	_done("door %d, the %s room, the way back and the direct entry" % [door, room])


func _type_door() -> void:
	for digit in str(door):
		await _press(KEY_0 + digit.to_int())


func _game(hub: Node) -> Node:
	for child in hub.get_children():
		if child.scene_file_path.begins_with("res://Games/"):
			return child
	return null


func _press(key: Key) -> void:
	_hold(key, true)
	await _frames(3)
	_hold(key, false)
	await _frames(3)


func _hold(key: Key, pressed: bool) -> void:
	var event := InputEventKey.new()
	event.physical_keycode = key
	event.keycode = key
	event.pressed = pressed
	Input.parse_input_event(event)


func _until(condition: Callable, what: String) -> bool:
	for frame in int(STEP_SECONDS * 60.0):
		if condition.call():
			return true
		await process_frame
	_fail(what)
	return false


func _seconds(seconds: float) -> void:
	await _frames(int(seconds * 60.0))


func _frames(count: int) -> void:
	for frame in count:
		await process_frame


func _done(what: String) -> void:
	print("Hub tour passed: %s" % what)
	quit()


func _fail(what: String) -> void:
	var player: Node3D = get_first_node_in_group("Player")
	printerr("Hub tour failed: %s (player at %s)" % [what, player.global_position if player else "no player"])
	quit(FAILED)
