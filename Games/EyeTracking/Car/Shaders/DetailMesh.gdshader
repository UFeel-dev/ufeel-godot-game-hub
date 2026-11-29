shader_type spatial;
render_mode cull_disabled, world_vertex_coords;

uniform sampler2D base_map : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D mask_map : hint_default_white, filter_linear_mipmap_anisotropic;
uniform float alpha_clip = 0.5;
uniform float normal_scale = 1.0;
uniform float ao_scale = 0.5;
uniform float smoothness_scale = 0.5;
uniform float wind_intensity = 0.1;
uniform float wind_speed = 5.0;
uniform float wind_wavelength = 10.0;
uniform float wind_yaw = 180.0;
uniform float animation_cutoff = 20.0;
uniform float fade_start = 40.0;
uniform float fade_end = 80.0;

varying float fade;

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	float distance_to_camera = distance(origin, CAMERA_POSITION_WORLD);
	fade = 1.0 - smoothstep(fade_start, fade_end, distance_to_camera);
	vec2 direction = vec2(sin(radians(wind_yaw)), -cos(radians(wind_yaw)));
	float phase = dot(VERTEX.xz, direction) / wind_wavelength * TAU - TIME * wind_speed;
	float sway = wind_intensity * (VERTEX.y - origin.y) * step(distance_to_camera, animation_cutoff);
	VERTEX.xz += direction * sin(phase) * sway;
}

void fragment() {
	float noise = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	if (fade < noise) {
		discard;
	}

	vec4 base = texture(base_map, UV);
	vec4 surface = texture(mask_map, UV);
	ALBEDO = base.rgb;
	ALPHA = base.a;
	ALPHA_SCISSOR_THRESHOLD = alpha_clip;
	NORMAL_MAP = texture(normal_map, UV).rgb;
	NORMAL_MAP_DEPTH = normal_scale;
	AO = mix(1.0, surface.g, ao_scale);
	ROUGHNESS = 1.0 - surface.a * smoothness_scale;
}
