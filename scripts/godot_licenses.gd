extends SceneTree
# Записывает лицензии движка и всего, что в него вошло. Вызывает scripts/build_game.py


func _init() -> void:
	var file := FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE)
	file.store_line(Engine.get_license_text())
	for part in Engine.get_copyright_info():
		file.store_line("\n== " + part.name)
		for piece in part.parts:
			for owner in piece.copyright:
				file.store_line("Copyright (c) " + owner)
			file.store_line("License: " + piece.license)
	var licenses := Engine.get_license_info()
	for name in licenses:
		file.store_line("\n==== " + name + "\n" + licenses[name])
	file.close()
	quit()
