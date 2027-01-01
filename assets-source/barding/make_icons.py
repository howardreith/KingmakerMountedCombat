# Original pictures of the four named suits of barding: drawn here as vectors, no imported pixels, no game art, no fonts.
# python make_icons.py          writes the .svg files beside this one
# Then scripts/Export-BardingIcons.ps1 renders them (512 px masters here, 128 px under src).
import math, os
HERE = os.path.dirname(os.path.abspath(__file__))
# An animal's armor from its right side, facing right, on nobody: the neck piece, the breast, the open seat, the rump piece.
BODY = "M34 92 C56 70 88 76 112 90 C132 96 146 84 154 66 C162 46 176 30 194 20 L222 50 C218 78 224 100 230 124 C236 156 226 188 208 212 L170 220 C166 200 150 188 132 188 L104 191 C88 196 80 208 76 230 L34 220 C18 182 14 126 34 92 Z"
def star(cx, cy, r, n, inner):
    return "M" + " L".join("%.1f %.1f" % (cx + (r if i % 2 == 0 else r * inner) * math.sin(math.pi * i / n), cy - (r if i % 2 == 0 else r * inner) * math.cos(math.pi * i / n)) for i in range(2 * n)) + " Z"
def svg(stops, edge, trim, under, over, dark):
    grads = "".join('<stop offset="%s" stop-color="%s"/>' % s for s in stops)
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">
<defs><linearGradient id="b" x1="0.2" y1="0" x2="0.6" y2="1">{grads}</linearGradient>
<radialGradient id="v" cx="0.5" cy="0.35" r="0.75"><stop offset="0.45" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.55"/></radialGradient>
<linearGradient id="t" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{trim[0]}"/><stop offset="1" stop-color="{trim[1]}"/></linearGradient>
<clipPath id="c"><path d="{BODY}"/></clipPath></defs>
<path d="M194 20 L222 50 L212 58 C200 48 190 42 180 38 Z" fill="{dark}"/>
<path d="{BODY}" fill="url(#b)" stroke="{edge}" stroke-width="7" stroke-linejoin="round"/>
<g clip-path="url(#c)">{under}<path d="{BODY}" fill="url(#v)"/>
<path d="M100 84 C116 98 136 98 152 80 C158 104 150 130 130 134 C112 134 98 112 100 84 Z" fill="{dark}" opacity="0.8"/></g>
<path d="{BODY}" fill="none" stroke="url(#t)" stroke-width="5" stroke-linejoin="round" transform="translate(128 128) scale(0.955) translate(-128 -128)" opacity="0.95"/>
{over}</svg>'''
def rivets(points, r, light, shade): return "".join('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s"/><circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s"/>' % (x + .8, y + 1.2, r, shade, x, y, r * .8, light) for x, y in points)

# Stagrunner: dark green and brown leather, close rivets, a stag's antlers on the shoulder.
rows = [(x + (8 if (y // 17) % 2 else 0), y) for y in range(38, 226, 17) for x in range(18, 240, 17)]
antlers = '<g fill="none" stroke-linecap="round" stroke-linejoin="round">%s</g>' % "".join(
    f'<g stroke="{c}" stroke-width="{w}"><path d="M186 186 C172 176 162 158 164 132 M168 160 C158 156 152 148 150 138 M166 145 C172 138 174 132 174 124"/><path d="M190 186 C204 176 214 158 212 132 M208 160 C218 156 222 148 222 138 M210 145 C204 138 202 132 202 124"/><path d="M181 184 L195 184 L192 200 L188 206 L184 200 Z"/></g>' for c, w in (("#2a1a0c", 12), ("#e9d9ae", 6)))
stagrunner = svg([(0, "#8a6a3c"), (0.5, "#5c4526"), (1, "#33301a")], "#1d160c", ("#7f9a4e", "#46602c"), rivets(rows, 3.4, "#d9c48d", "#241a0d"), antlers, "#2c2413")

# Cartguard: one bright steel breast, bands behind, and a cart's wheel on it.
bands = "".join(f'<path d="M{x} 60 C{x-16} 110 {x-16} 170 {x+4} 240" fill="none" stroke="#3a424c" stroke-width="5"/><path d="M{x+5} 60 C{x-11} 110 {x-11} 170 {x+9} 240" fill="none" stroke="#dfe7ee" stroke-width="2" opacity="0.7"/>' for x in (50, 76, 102))
breast = '<path d="M150 104 C166 88 176 66 200 44 L240 60 L244 230 L150 226 C142 190 138 140 150 104 Z" fill="#aeb9c4" opacity="0.55"/><path d="M160 108 C176 92 186 74 202 60" fill="none" stroke="#ffffff" stroke-width="7" stroke-linecap="round" opacity="0.75"/>'
wheel = "".join(f'<g fill="none" stroke="{c}" stroke-linecap="round"><circle cx="186" cy="152" r="29" stroke-width="{w}"/>' + "".join('<path stroke-width="%s" d="M186 152 L%.1f %.1f"/>' % (w * .7, 186 + 27 * math.cos(math.pi * k / 4 + .2), 152 + 27 * math.sin(math.pi * k / 4 + .2)) for k in range(8)) + '</g>' for c, w in (("#3a2410", 13), ("#c98b3c", 7))) + '<circle cx="186" cy="152" r="7" fill="#f3cf86" stroke="#3a2410" stroke-width="3"/>'
cartguard = svg([(0, "#d3dbe2"), (0.45, "#8f9aa6"), (1, "#4a535e")], "#20262d", ("#d9a55a", "#8a5a24"), bands + breast, wheel, "#2b2320")

# The Last Outrider: blackened plate in overlapping lames, an icy edge, a single star of frost.
lames = "".join(f'<path d="M-10 {y} C60 {y-22} 170 {y-22} 270 {y+6}" fill="none" stroke="#0c1119" stroke-width="7"/><path d="M-10 {y+6} C60 {y-16} 170 {y-16} 270 {y+12}" fill="none" stroke="#9fc4e0" stroke-width="2.2" opacity="0.75"/>' for y in range(44, 250, 27))
frost = f'<path d="{star(186, 148, 42, 6, 0.26)}" fill="#0b1420" stroke="#0b1420" stroke-width="8" stroke-linejoin="round"/><path d="{star(186, 148, 40, 6, 0.24)}" fill="#dff4ff"/><circle cx="186" cy="148" r="8" fill="#6fb7e6"/>'
outrider = svg([(0, "#5b6b80"), (0.45, "#323d4d"), (1, "#141a24")], "#070a10", ("#bfe6ff", "#4f86b3"), lames, frost, "#0e1218")

# The King's Courier: fine pale rings, a purple ribbon with a golden hem across them, and a sealed letter's wax with a crown.
rings = "".join(f'<circle cx="{x + (5.5 if (y // 9) % 2 else 0):.1f}" cy="{y}" r="5.2" fill="none" stroke="#3b3f45" stroke-width="2.6"/><circle cx="{x + (5.5 if (y // 9) % 2 else 0):.1f}" cy="{y - 0.8:.1f}" r="5.2" fill="none" stroke="#f1efe4" stroke-width="1.1" opacity="0.8"/>' for y in range(18, 242, 9) for x in range(10, 244, 11))
ribbon = '<path d="M62 60 L96 66 L214 232 L176 238 Z" fill="#c9a24a"/><path d="M68 62 L90 66 L206 232 L182 236 Z" fill="#5b2468"/><path d="M76 66 L192 232" stroke="#8b4a9a" stroke-width="3" opacity="0.8"/>'
seal = '<path d="%s" fill="#5c0f14"/><circle cx="186" cy="146" r="29" fill="#a3202a"/><circle cx="186" cy="146" r="23" fill="none" stroke="#6e141b" stroke-width="3"/><path d="M170 158 L168 136 L178 145 L186 131 L194 145 L204 136 L202 158 Z" fill="#f0c766" stroke="#5c0f14" stroke-width="2.5" stroke-linejoin="round"/>' % star(186, 148, 38, 13, 0.84)
courier = svg([(0, "#dcdacd"), (0.5, "#a3a49f"), (1, "#5d6166")], "#1f2226", ("#e0bd62", "#8a6420"), rings + ribbon, seal, "#3a1c42")

for name, text in (("Stagrunner", stagrunner), ("Cartguard", cartguard), ("LastOutrider", outrider), ("KingsCourier", courier)):
    with open(os.path.join(HERE, name + ".svg"), "w", encoding="utf-8", newline="\n") as f: f.write(text + "\n")
