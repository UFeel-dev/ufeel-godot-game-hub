shader_type spatial;
render_mode cull_disabled, world_vertex_coords;

uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, repeat_disable;
uniform float alpha_cutoff = 0.5;
uniform vec3 waving_tint : source_color = vec3(0.7, 0.6, 0.5);
uniform float waving_speed = 0.5;
uniform float waving_strength = 0.5;
uniform float waving_amount = 0.5;
uniform float fade_distance = 80.0;

varying vec3 tint;
varying float fade;

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	vec3 right = normalize(cross(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[2].xyz));
	float top = 1.0 - UV.y;
	vec3 world = origin + right * (UV.x - 0.5) * length(MODEL_MATRIX[0].xyz) + vec3(0.0, top * length(MODEL_MATRIX[1].xyz), 0.0);

	vec4 waves = world.x * vec4(0.012, 0.02, 0.06, 0.024) * waving_strength;
	waves += world.z * vec4(0.006, 0.02, 0.02, 0.05) * waving_strength;
	waves += TIME * waving_speed * vec4(0.3, 0.5, 0.4, 1.2) * 4.0;
	vec4 s = sin(fract(waves) * 6.408849 - 3.1415927);
	s = s * s;
	s = s * s;
	float lighting = dot(s, normalize(vec4(1.0, 1.0, 0.4, 0.2))) * 0.7;
	s *= top;
	world.x -= dot(s, vec4(0.012, 0.02, -0.06, 0.048) * 2.0) * waving_amount;
	world.z -= dot(s, vec4(0.006, 0.02, -0.02, 0.1)) * waving_amount;

	VERTEX = world;
	NORMAL = vec3(0.0, 1.0, 0.0);
	tint = COLOR.rgb * mix(vec3(0.5), waving_tint, lighting) * 2.0;
	float squared = dot(origin - CAMERA_POSITION_WORLD, origin - CAMERA_POSITION_WORLD);
	float limit = fade_distance * fade_distance;
	fade = clamp(2.0 * (limit - squared) / limit, 0.0, 1.0);
}

void fragment() {
	vec4 texel = texture(albedo_texture, UV);
	ALBEDO = texel.rgb * tint;
	ALPHA = texel.a * fade;
	ALPHA_SCISSOR_THRESHOLD = alpha_cutoff;
	ROUGHNESS = 1.0;
}
