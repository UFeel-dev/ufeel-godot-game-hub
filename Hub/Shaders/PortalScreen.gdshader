shader_type spatial;
render_mode unshaded, cull_disabled;

uniform sampler2D view : source_color, filter_linear;

void fragment() {
	ALBEDO = texture(view, UV).rgb;
}
