shader_type spatial;
// Faithful Unity "StretchedBillboard" particle shader.
//
// Why this exists instead of StandardMaterial3D
// ---------------------------------------------
// Unity's ParticleSystemRenderer.m_RenderMode = 1 (StretchedBillboard) draws a
// particle as a quad whose LENGTH runs along the particle's velocity:
//
//     L = startSize * m_LengthScale + speed * m_VelocityScale
//
// Godot 4 can align a particle's local +Y to its velocity with
// GPUParticles3D.transform_align = TRANSFORM_ALIGN_Y_TO_VELOCITY, and a
// non-square QuadMesh then produces the streak. That part works. The problem is
// the billboarding: StandardMaterial3D.billboard_mode = BILLBOARD_PARTICLES
// rebuilds the quad basis from the CAMERA's up/right vectors, which THROWS AWAY
// the velocity alignment -- every streak ends up axis-aligned in screen space.
// Measured on the reference frames: Unity's sparks radiate as a starburst,
// the port produced a field of parallel vertical bars.
//
// So the billboard is done here, by hand, around the velocity axis:
//   * `up`    = the particle's local +Y in world space, i.e. MODEL_MATRIX[1],
//               which transform_align has already pointed along the velocity
//               (gravity included -- Unity behaves the same way).
//   * `right` = up x camera_forward, i.e. the axis in the view plane that is
//               perpendicular to the streak, so the quad always presents its
//               width to the camera no matter where the particle flies.
//
// extents come from `quad_w` / `quad_l` uniforms rather than the mesh, because
// Godot's per-particle scale is uniform: a mesh-based aspect would let
// scale_curve shrink the length together with the width, while Unity's length is
// dominated by the UNSCALED speed * m_VelocityScale term.
//
// `stretch = 0` falls back to a plain cylindrical billboard for the systems
// whose Unity render mode is 0.
render_mode blend_add, unshaded, cull_disabled, depth_draw_never,
	fog_disabled, shadows_disabled, specular_disabled, ambient_light_disabled;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 tint : source_color = vec4(1.0);
uniform float quad_w = 1.0;   // full width, world units
uniform float quad_l = 1.0;   // full length, world units
uniform float stretch = 0.0;  // 1.0 = length follows the velocity axis

void vertex() {
	// MODEL_MATRIX carries the particle transform: basis columns are the axes
	// (scaled by the uniform per-particle scale) and column 3 is the position.
	float s = length(MODEL_MATRIX[0].xyz);
	vec3 p = MODEL_MATRIX[3].xyz;

	vec3 up;
	vec3 right;
	if (stretch > 0.5) {
		vec3 vy = MODEL_MATRIX[1].xyz;
		up = length(vy) > 0.0001 ? normalize(vy) : vec3(0.0, 1.0, 0.0);
		vec3 fwd = normalize(INV_VIEW_MATRIX[2].xyz);
		vec3 side = cross(up, fwd);
		float sl = length(side);
		right = sl > 0.0001 ? side / sl : normalize(INV_VIEW_MATRIX[0].xyz);
	} else {
		right = normalize(INV_VIEW_MATRIX[0].xyz);
		up = normalize(INV_VIEW_MATRIX[1].xyz);
	}

	vec2 q = UV - vec2(0.5);
	vec3 world = p + right * (q.x * quad_w * s) + up * (q.y * quad_l * s);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	vec4 t = texture(albedo_tex, UV);
	// Vertex colour carries the ParticleProcessMaterial colour_ramp result, so
	// the gradient must be multiplied in explicitly (there is no
	// vertex_color_use_as_albedo here).
	ALBEDO = t.rgb * COLOR.rgb * tint.rgb;
	ALPHA = t.a * COLOR.a * tint.a;
}
