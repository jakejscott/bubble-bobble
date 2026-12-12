#version 330
in vec2 fragTexCoord;
uniform sampler2D texture0;
out vec4 finalColor;

vec3 glow(vec2 offset)
{
    vec3 pixel = texture(texture0, fragTexCoord + offset).rgb;
    return pixel * pixel;
}

void main()
{
    vec2 size = vec2(textureSize(texture0, 0));
    vec2 dx = vec2(1.0 / size.x, 0.0);
    vec2 dy = vec2(0.0, 1.0 / size.y);
    vec3 base = texture(texture0, fragTexCoord).rgb;
    vec3 light = glow(dx) + glow(-dx) + glow(dy) + glow(-dy);
    light += 0.5 * (glow(dx + dy) + glow(dx - dy) + glow(-dx + dy) + glow(-dx - dy));
    light += 0.3 * (glow(2.0 * dx) + glow(-2.0 * dx) + glow(2.0 * dy) + glow(-2.0 * dy));
    float scan = 0.975 - 0.045 * cos(fragTexCoord.y * size.y * 6.283185);
    vec2 edge = fragTexCoord - 0.5;
    finalColor = vec4((base + light * 0.052) * scan * (1.0 - 0.13 * dot(edge, edge)), 1.0);
}
