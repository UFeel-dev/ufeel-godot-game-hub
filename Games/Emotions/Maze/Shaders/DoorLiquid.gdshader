shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back, shadows_disabled;

uniform vec4 liquid_color : source_color = vec4(1.0, 0.84, 0.25, 0.85);
uniform float level : hint_range(0.0, 1.0) = 0.5;

varying vec3 local;

void vertex() {
	local = VERTEX + vec3(0.5);
}

void fragment() {
	float t = TIME;
	float wave = sin(local.x * 9.4 + t * 2.1) * 0.012 + sin(local.x * 19.5 - t * 3.3) * 0.006;
	float surface = level + wave * smoothstep(0.0, 0.05, level) * (1.0 - smoothstep(0.95, 1.0, level));
	if (local.y > surface) {
		discard;
	}
	float depth = clamp((surface - local.y) / 0.03, 0.0, 1.0);
	vec3 body = liquid_color.rgb * mix(0.8, 1.0, local.y / max(surface, 0.001));
	ALBEDO = mix(mix(liquid_color.rgb, vec3(1.0), 0.45), body, depth);
	ALPHA = liquid_color.a;
}
