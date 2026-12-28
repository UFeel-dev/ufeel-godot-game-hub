shader_type spatial;

const int LAYERS = 8;

uniform sampler2D splat_0 : hint_default_black, filter_linear_mipmap, repeat_disable;
uniform sampler2D splat_1 : hint_default_black, filter_linear_mipmap, repeat_disable;
uniform vec2 splat_size = vec2(512.0);
uniform sampler2D albedo[LAYERS] : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal[LAYERS] : filter_linear_mipmap, repeat_enable;
uniform sampler2D mask[LAYERS] : filter_linear_mipmap, repeat_enable;
uniform float tile_size[LAYERS];
uniform vec3 diffuse_scale[LAYERS];
uniform float normal_scale[LAYERS];
uniform vec4 mask_min[LAYERS];
uniform vec4 mask_max[LAYERS];

varying vec2 ground;

void vertex() {
	ground = VERTEX.xz;
}

void fragment() {
	vec2 splat_uv = (UV * (splat_size - 1.0) + 0.5) / splat_size;
	vec4 control_0 = texture(splat_0, splat_uv);
	vec4 control_1 = texture(splat_1, splat_uv);
	float weights[LAYERS] = float[](control_0.r, control_0.g, control_0.b, control_0.a, control_1.r, control_1.g, control_1.b, control_1.a);

	vec3 color = vec3(0.0);
	vec2 bump = vec2(0.0);
	vec4 surface = vec4(0.0);
	float total = 0.0;
	vec2 ground_x = dFdx(ground);
	vec2 ground_y = dFdy(ground);
	for (int i = 0; i < LAYERS; i++) {
		float weight = weights[i];
		if (weight < 0.02) {
			continue;
		}

		vec2 uv = ground / tile_size[i];
		vec2 uv_x = ground_x / tile_size[i];
		vec2 uv_y = ground_y / tile_size[i];
		color += textureGrad(albedo[i], uv, uv_x, uv_y).rgb * diffuse_scale[i] * weight;
		bump += (textureGrad(normal[i], uv, uv_x, uv_y).xy * 2.0 - 1.0) * normal_scale[i] * weight;
		surface += mix(mask_min[i], mask_max[i], textureGrad(mask[i], uv, uv_x, uv_y)) * weight;
		total += weight;
	}

	float scale = 1.0 / max(total, 0.0001);
	ALBEDO = color * scale;
	NORMAL_MAP = vec3(bump * scale * 0.5 + 0.5, 1.0);
	METALLIC = surface.r * scale;
	AO = surface.g * scale;
	ROUGHNESS = 1.0 - surface.a * scale;
}
