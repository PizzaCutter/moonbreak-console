@tool
extends EditorPlugin

const AUTOLOAD_NAME = "DevConsole"
const AUTOLOAD_PATH = "res://addons/moonbreak_console/DevConsole.cs"

# Same names and defaults as ConsoleSettings.cs (the runtime falls back to those when an entry is missing).
const SETTINGS = [
	{"name": "moonbreak/console/pause_tree", "type": TYPE_BOOL, "default": true},
	{"name": "moonbreak/console/layer", "type": TYPE_INT, "default": 128,
		"hint": PROPERTY_HINT_RANGE, "hint_string": "-128,1024"},
	{"name": "moonbreak/console/layout_scale", "type": TYPE_FLOAT, "default": 1.0,
		"hint": PROPERTY_HINT_RANGE, "hint_string": "0.1,4,0.05"},
	{"name": "moonbreak/console/fit_window", "type": TYPE_BOOL, "default": true},
	{"name": "moonbreak/console/output_log", "type": TYPE_BOOL, "default": false},
	{"name": "moonbreak/console/output_log_lines", "type": TYPE_INT, "default": 16,
		"hint": PROPERTY_HINT_RANGE, "hint_string": "1,64"},
]

var _panel = null

func _enable_plugin() -> void:
	add_autoload_singleton(AUTOLOAD_NAME, AUTOLOAD_PATH)

func _disable_plugin() -> void:
	remove_autoload_singleton(AUTOLOAD_NAME)

func _enter_tree() -> void:
	# Registered on every editor start (not only on enable) so projects that enabled the plugin before
	# these settings existed see them too. Values equal to the default are not written to project.godot.
	_register_settings()
	set_process_shortcut_input(true)
	_panel = load("res://addons/moonbreak_console/EditorConsolePanel.cs").new()
	_panel.visible = false
	EditorInterface.get_base_control().add_child(_panel)
	_panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

func _exit_tree() -> void:
	if _panel != null:
		_panel.queue_free()
		_panel = null

func _register_settings() -> void:
	for s in SETTINGS:
		if not ProjectSettings.has_setting(s.name):
			ProjectSettings.set_setting(s.name, s.default)
		ProjectSettings.set_initial_value(s.name, s.default)
		ProjectSettings.set_as_basic(s.name, true)
		var info := {"name": s.name, "type": s.type}
		if s.has("hint"):
			info["hint"] = s.hint
			info["hint_string"] = s.hint_string
		ProjectSettings.add_property_info(info)

func _shortcut_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_QUOTELEFT:
			if _panel.visible:
				_panel.hide()
			else:
				_panel.show()
			get_viewport().set_input_as_handled()
