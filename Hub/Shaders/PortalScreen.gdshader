shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D view : source_color, filter_linear;
uniform bool screen_space;
uniform float brightness = 1.0;

varying vec3 local_position;
varying vec3 local_eye;

void vertex() {
	local_position = VERTEX;
	local_eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
}

void fragment() {
	vec2 uv = SCREEN_UV;
	if (!screen_space) {
		vec3 ray = local_position - local_eye;
		vec3 hit = local_eye - ray * (local_eye.z / ray.z);
		uv = vec2(hit.x + 0.5, 0.5 - hit.y);
	}
	ALBEDO = texture(view, uv).rgb * brightness;
}
