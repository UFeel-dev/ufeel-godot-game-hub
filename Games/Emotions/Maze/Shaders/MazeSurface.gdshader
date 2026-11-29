shader_type spatial;

uniform sampler2D albedo_texture : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float roughness = 1.0;
instance uniform vec2 tiling = vec2(1.0);
instance uniform vec4 tint : source_color = vec4(1.0);

void fragment() {
	vec4 color = texture(albedo_texture, UV * tiling) * tint;
	ALBEDO = color.rgb;
	ROUGHNESS = roughness;
}
