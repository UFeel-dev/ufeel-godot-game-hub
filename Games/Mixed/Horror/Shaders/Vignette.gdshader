shader_type canvas_item;

uniform float strength = 0.3;
uniform float pulse = 0.0;
uniform vec4 tint : source_color = vec4(0.55, 0.0, 0.0, 1.0);

void fragment() {
    vec2 uv = UV - 0.5;
    uv.x *= SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
    float inner = mix(0.75, 0.3, strength) - (pulse * 0.08 * strength);
    float shade = smoothstep(inner, inner + 0.5, length(uv));
    vec3 color = tint.rgb * pulse * strength * 0.45;
    COLOR = vec4(color, shade * clamp(strength + 0.25, 0.0, 1.0));
}
