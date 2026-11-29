shader_type canvas_item;

uniform vec2 offset = vec2(0.0);
uniform vec2 scale = vec2(1.0);

void fragment() {
	COLOR = texture(TEXTURE, UV * scale + offset);
}
