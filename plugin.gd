@tool
extends EditorPlugin

const AUTOLOAD_NAME = "DevConsole"
const AUTOLOAD_PATH = "res://addons/moonbreak_console/DevConsole.cs"

const CORE_DIR := "res://addons/moonbreak_core/"

# Same names and defaults as ConsoleSettings.cs (the runtime falls back to those when an entry is missing).
# [key, type, default, hint, hint_string, basic] — registered by Moonbreak Core's settings.gd.
const SETTINGS := [
	["moonbreak/console/pause_tree", TYPE_BOOL, true, PROPERTY_HINT_NONE, "", true],
	["moonbreak/console/layer", TYPE_INT, 128, PROPERTY_HINT_RANGE, "-128,1024", true],
	["moonbreak/console/layout_scale", TYPE_FLOAT, 1.0, PROPERTY_HINT_RANGE, "0.1,4,0.05", true],
	["moonbreak/console/fit_window", TYPE_BOOL, true, PROPERTY_HINT_NONE, "", true],
	["moonbreak/console/output_log", TYPE_BOOL, false, PROPERTY_HINT_NONE, "", true],
	["moonbreak/console/output_log_lines", TYPE_INT, 16, PROPERTY_HINT_RANGE, "1,64", true],
]

var _panel = null

# The C# side uses Moonbreak Core. Without it the C# project does not build at all; say why here instead
# of leaving only the compiler error.
func _core_installed() -> bool:
	if FileAccess.file_exists(CORE_DIR + "settings.gd"):
		return true
	push_error("Moonbreak Console needs Moonbreak Core: git submodule add https://github.com/PizzaCutter/moonbreak-core addons/moonbreak_core, build, enable both plugins.")
	return false

func _enable_plugin() -> void:
	if not _core_installed():
		return
	add_autoload_singleton(AUTOLOAD_NAME, AUTOLOAD_PATH)

func _disable_plugin() -> void:
	remove_autoload_singleton(AUTOLOAD_NAME)

func _enter_tree() -> void:
	# Registered on every editor start (not only on enable) so projects that enabled the plugin before
	# these settings existed see them too. Values equal to the default are not written to project.godot.
	if not _core_installed():
		return
	load(CORE_DIR + "settings.gd").register(SETTINGS)
	set_process_shortcut_input(true)
	_panel = load("res://addons/moonbreak_console/EditorConsolePanel.cs").new()
	_panel.visible = false
	EditorInterface.get_base_control().add_child(_panel)
	_panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

func _exit_tree() -> void:
	if _panel != null:
		_panel.queue_free()
		_panel = null

func _shortcut_input(event: InputEvent) -> void:
	if _panel == null:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_QUOTELEFT:
			if _panel.visible:
				_panel.hide()
			else:
				_panel.show()
			get_viewport().set_input_as_handled()
