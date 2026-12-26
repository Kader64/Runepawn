"""Interface icons on a 100x100 field: two tones and a thick dark outline."""
import math

from shapes import CYAN, OUTLINE, svg, vertical

O = f'stroke="{OUTLINE}" stroke-width="7" stroke-linejoin="round" stroke-linecap="round"'


# Light, middle and dark tone of a symbol in the tab bar.
_IDLE, _CHOSEN = ("#cdc0e8", "#9684c2", "#6f5da0"), ("#ffe3a6", "#f2a840", "#c77a22")


def _small_gem(middle, half):
    return (f'<path d="M50 {middle - half * 1.2:.1f}L{50 + half} {middle}L50 {middle + half * 1.2:.1f}L{50 - half} {middle}Z" '
            f'fill="{CYAN}" stroke="{OUTLINE}" stroke-width="5" stroke-linejoin="round"/>')


def _gear(light, middle, dark):
    points = [(50 + r * math.sin(i * math.pi / 4 + a), 50 - r * math.cos(i * math.pi / 4 + a))
              for i in range(8) for a, r in [(-.3, 34), (-.19, 45), (.19, 45), (.3, 34)]]
    return ('<path d="M' + "L".join(f"{x:.1f} {y:.1f}" for x, y in points) + f'Z" fill="{light}" {O}/><circle cx="50" cy="50" r="26" fill="{middle}"/>'
            f'<path d="M24 50A26 26 0 0 0 76 50A30 30 0 0 1 24 50Z" fill="{dark}"/>' + _small_gem(50, 14))


def _chest(light, middle, dark):
    return (f'<path d="M10 44V32L24 12H76L90 32V44Z" fill="{light}" {O}/><path d="M10 44H90V80L82 88H18L10 80Z" fill="{middle}" {O}/>'
            f'<path d="M13.5 76H86.5V79L81 84.5H19L13.5 79Z" fill="{dark}"/><path d="M10 44H90" {O}/>' + _small_gem(47, 13))


def _swords(light, middle, dark):
    sword = (f'<path d="M50 -8L60 5V64H40V5Z" fill="{light}" {O}/><path d="M50 -3L56.5 6V61H50Z" fill="{middle}"/>'
             f'<path d="M45 72H55V92H45Z" fill="{dark}" {O}/><path d="M30 63H70V74H30Z" fill="{middle}" {O}/><circle cx="50" cy="98" r="8" fill="{middle}" {O}/>')
    # A little smaller, so that the tips and the pommels stay inside the field.
    return '<g transform="translate(5 5) scale(.9)">' + "".join(f'<g transform="rotate({turn} 50 48)">{sword}</g>' for turn in (45, -45)) + "</g>"


def _line(path, color, outer, inner):
    return "".join(f'<path d="{path}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"/>'
                   for c, w in [(OUTLINE, outer), (color, inner)])


def _gem(color, stroke=OUTLINE):
    return f'<path d="M50 9L87 50L50 91L13 50Z" fill="{color}" stroke="{stroke}" stroke-width="15" stroke-linejoin="round"/>'


def _pawn(fill, stroke):
    return ('<path d="M50 8A22 22 0 0 1 63 47C65 66 82 73 84 92H16C18 73 35 66 37 47A22 22 0 0 1 50 8Z" '
            f'fill="{fill}" stroke="{stroke}" stroke-width="8" stroke-linejoin="round"/>')


def _pawns(*places):
    """Small pawns in the colors of the players. Each place is (x, y, size, color)."""
    shape = "M50 6A24 24 0 0 1 65 49C67 70 86 78 88 100H12C14 78 33 70 35 49A24 24 0 0 1 50 6Z"
    return "".join(f'<g transform="translate({x} {y}) scale({size / 100})"><path d="{shape}" fill="{color}" stroke="{OUTLINE}" stroke-width="9" stroke-linejoin="round"/>'
                   '<path d="M40 20A14 14 0 0 1 52 16" stroke="#fff" stroke-opacity=".6" stroke-width="7" fill="none" stroke-linecap="round"/></g>'
                   for x, y, size, color in places)


_BLUE, _RED, _GREEN, _YELLOW = "#4d92ff", "#ee5566", "#4fc583", "#ffc85c"

def _star(x, y, radius, fill, width=7):
    points = [(x + r * math.sin(i * math.pi / 5), y - r * math.cos(i * math.pi / 5)) for i in range(10) for r in [radius * (.46 if i % 2 else 1)]]
    return ('<path d="M' + "L".join(f"{a:.1f} {b:.1f}" for a, b in points) + f'Z" fill="{fill}" stroke="{OUTLINE}" stroke-width="{width}" stroke-linejoin="round"/>')


def _spinning_stars(star, trail):
    """Two stars that chase each other around the middle, each with a trail that gets thinner behind it."""
    def at(degrees, radius):
        turn = math.radians(degrees)
        return 50 + radius * math.sin(turn), 50 - radius * math.cos(turn)

    def tail(start):
        steps = [i / 12 for i in range(13)]
        edge = [at(start - 128 * t, 31 + 11 * (1 - t)) for t in steps] + [at(start - 128 * t, 31 - 9 * (1 - t)) for t in reversed(steps)]
        shape = "M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in edge) + "Z"
        return "".join(f'<path d="{shape}" fill="{color}" stroke="{color}" stroke-width="{width}" stroke-linejoin="round"/>' for color, width in ((OUTLINE, 16), (trail, 4)))

    return "".join(tail(a) for a in (45, 225)) + "".join(_star(*at(a, 29), 31, star, 6) for a in (45, 225))


# Shared effects. All are as high as the field, so that they look equally big. Each has one colour everywhere: on the board, on the cards and here. The dictionary is in Docs/project-description.md.
_EFFECTS = {
    "effect_stunned": _spinning_stars("#f0b21c", "#c98c0c"),
    "effect_shield": f'<path d="M50 6L88 20V50C88 74 70 88 50 95C30 88 12 74 12 50V20Z" fill="#6fd0ff" {O}/>'
                     '<path d="M50 15L79 26V50C79 67 66 78 50 85Z" fill="#fff" fill-opacity=".38"/>'
                     f'<path d="M50 30L64 49L50 68L36 49Z" fill="#fff" {O}/>',
    "effect_poison": f'<path d="M50 6C66 30 84 46 84 64A34 31 0 0 1 16 64C16 46 34 30 50 6Z" fill="#7bd957" {O}/>'
                     '<path d="M50 20C61 38 74 50 74 64A24 22 0 0 1 50 86Z" fill="#fff" fill-opacity=".3"/>'
                     f'<circle cx="41" cy="67" r="10" fill="#e4ffd2" stroke="{OUTLINE}" stroke-width="5"/><circle cx="60" cy="50" r="6.5" fill="#e4ffd2" stroke="{OUTLINE}" stroke-width="5"/>',
    # Two drops, so that it is not taken for the poison without its color.
    "effect_bleeding": f'<path d="M38 5C52 32 70 50 70 66A32 29 0 0 1 6 66C6 50 24 32 38 5Z" fill="#ff3b30" {O}/>'
                       '<path d="M38 22C47 40 60 54 60 66A22 20 0 0 1 38 86Z" fill="#fff" fill-opacity=".3"/>'
                       f'<path d="M79 8C85 20 94 28 94 37A15 14 0 0 1 64 37C64 28 73 20 79 8Z" fill="#ff3b30" {O}/>',
    # A die that shows one dot, with a plus.
    "effect_extra_roll": f'<rect x="6" y="26" width="68" height="68" rx="14" fill="#ff6ec7" {O}/><circle cx="36" cy="64" r="11" fill="#fff" stroke="{OUTLINE}" stroke-width="5"/>'
                         + _line("M71 16V42M58 29H84", "#ffffff", 27, 14),
    "effect_speed": f'<path d="M6 10H30L53 50L30 90H6L27 50Z" fill="#ffffff" {O}/><path d="M47 10H71L94 50L71 90H47L68 50Z" fill="#ffffff" {O}/>',
    # Speed the other way round.
    "effect_slowed": f'<path d="M94 10H70L47 50L70 90H94L73 50Z" fill="#ff9a3c" {O}/><path d="M53 10H29L6 50L29 90H53L32 50Z" fill="#ff9a3c" {O}/>',
    # Three layers, one on another, for whatever an ability collects.
    "effect_stacks": "".join(f'<path d="M50 {y}L94 {y + 24}L50 {y + 48}L6 {y + 24}Z" fill="{color}" {O}/>' for y, color in ((47, "#a9763f"), (26, "#dfb377"), (5, "#fff3d6"))),
    "effect_renewal": _line("M74 27A33 33 0 1 0 84 56", "#a35bff", 30, 16) + f'<path d="M91 6V42L55 37Z" fill="#a35bff" {O}/>',
}

# The normal currency. With the outline it is 90 wide, like the premium one, and stands in the middle of the same height.
_CROWNS = (
    f'<path d="M9.5 48A40.5 40.5 0 0 1 90.5 48V52A40.5 40.5 0 0 1 9.5 52Z" fill="#a9631a" stroke="{OUTLINE}" stroke-width="9"/>'
    '<path d="M9.5 48A40.5 40.5 0 0 1 90.5 48V52A40.5 40.5 0 0 1 9.5 52Z" fill="#a9631a"/><circle cx="50" cy="48" r="40.5" fill="#ffc64d"/>'
    '<path d="M14 40.5A37 37 0 0 1 86 40.5" fill="none" stroke="#ffe9a8" stroke-width="4" stroke-linecap="round"/><circle cx="50" cy="48" r="30" fill="#a9631a"/>'
    '<circle cx="50" cy="49.5" r="28.5" fill="#e2952c"/>'
    '<path d="M32 62.5L28.5 39L40 47.5L50 31.5L60 47.5L71.5 39L68 62.5Z" fill="#fff0bd" stroke="#8a4f14" stroke-width="5" stroke-linejoin="round"/>')

# The premium currency: a crystal with six facets around a flat front. The rune has the round ends of those on the stones in the background
# of the menu, and is centered by its edges.
_CRYSTAL = [(50, 5), (90.5, 28), (90.5, 71), (50, 94), (9.5, 71), (9.5, 28)]
_FRONT = [(50 + (x - 50) * .7, 49.5 + (y - 49.5) * .7) for x, y in _CRYSTAL]
_RUNE = "M41.6 63V36L58.4 50.9M58.4 63V36L41.6 50.9"


def _outline(points):
    return "M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in points) + "Z"


def _runes():
    body = f'<path d="{_outline(_CRYSTAL)}" fill="#1b98ad" stroke="{OUTLINE}" stroke-width="9" stroke-linejoin="round"/>'
    # Clockwise from the top right. The light comes from the upper left.
    for i, color in enumerate(("#8ff9f0", "#3cc9d3", "#14849c", "#1b98ad", "#45d8dc", "#d6fffb")):
        j = (i + 1) % 6
        body += f'<path d="{_outline([_CRYSTAL[i], _CRYSTAL[j], _FRONT[j], _FRONT[i]])}" fill="{color}" stroke="{color}" stroke-width=".5"/>'
    return (f'<defs>{vertical("front", "#7ffaf1", "#2cc3d0")}</defs>{body}<path d="{_outline(_FRONT)}" fill="url(#front)" stroke="#c9fffa" stroke-width="1.6" stroke-linejoin="round"/>'
            + "".join(f'<path d="{_RUNE}" transform="translate(0 {drop})" fill="none" stroke="{color}" stroke-width="4.3" stroke-linejoin="round" stroke-linecap="round"/>'
                      for drop, color in [(1.4, "#d9fffb"), (0, "#0b4560")]))


def _stall(light, middle, dark):
    return (f'<path d="M16 90V40H84V90Z" fill="{middle}" {O}/><path d="M20 46H80V54H20Z" fill="{dark}"/><path d="M36 90V70A14 14 0 0 1 64 70V90Z" fill="{OUTLINE}"/>'
            f'<path d="M4 40L16 8H84L96 40Q88 54 73 44Q62 56 50 44Q38 56 27 44Q12 54 4 40Z" fill="{light}" {O}/><path d="M35 8L27 42M65 8L73 42" {O}/>')


ICONS = {
    **_EFFECTS,
    "icon_duel": _pawns((-1, 18, 62, _BLUE), (39, 18, 62, _RED)),
    "icon_four_players": _pawns((1, 0, 48, _GREEN), (51, 0, 48, _YELLOW), (1, 48, 48, _BLUE), (51, 48, 48, _RED)),
    # Two in front and the place for one more.
    "icon_friends": _pawns((40, 0, 58, _GREEN), (0, 24, 72, _BLUE)) + _line("M78 60V94M61 77H95", "#ffc85c", 26, 12),
    "icon_bot": f'<path d="M50 26V12" {O}/><circle cx="50" cy="12" r="8" fill="{CYAN}" {O}/><path d="M5 48H16V70H5ZM84 48H95V70H84Z" fill="#8f84b3" {O}/>'
                f'<path d="M25 26H75L87 38V82L77 92H23L13 82V38Z" fill="#c3b8dc" {O}/><path d="M27 44H73V63H27Z" fill="{OUTLINE}"/>'
                f'<circle cx="39" cy="53.5" r="7" fill="{CYAN}"/><circle cx="61" cy="53.5" r="7" fill="{CYAN}"/><path d="M37 77H63" {O}/>',
    "icon_expand": _line("M24 38L50 64L76 38", "#ffc85c", 32, 15),
    "icon_passive": f'<path d="M50 6L88 24V52C88 74 70 88 50 95C30 88 12 74 12 52V24Z" fill="#4fd6a0" {O}/>'
                    '<path d="M50 14L80 28V52C80 58 78 63 75 68L50 14Z" fill="#fff" fill-opacity=".28"/>'
                    f'<path d="M50 28L64 50L50 72L36 50Z" fill="#e9fff5" {O}/>',
    "icon_in_home": f'<path d="M24 44H76L84 94H16Z" fill="#f0744a" {O}/><path d="M50 48H72L78 88Z" fill="#fff" fill-opacity=".28"/>'
                    f'<path d="M10 8H30V22H40V8H60V22H70V8H90V34L78 46H22L10 34Z" fill="#ffc85c" {O}/>'
                    f'<path d="M50 54L62 71L50 88L38 71Z" fill="#fff3e4" {O}/>',
    "icon_charges": f'<path d="M50 6L74 40L50 62L26 40Z" fill="#ffc85c" {O}/><path d="M50 14L66 39L50 39Z" fill="#fff" fill-opacity=".45"/>'
                    f'<path d="M22 58L38 77L22 95L6 77Z" fill="#f29a34" {O}/><path d="M78 58L94 77L78 95L62 77Z" fill="#f29a34" {O}/>',
    "icon_cooldown": f'<path d="M24 14H76V24C76 40 58 44 58 50C58 56 76 60 76 76V86H24V76C24 60 42 56 42 50C42 44 24 40 24 24Z" fill="#8fd4ff" {O}/>'
                     '<path d="M34 78C36 68 50 66 50 58C50 66 64 68 66 78Z" fill="#ff9a5c"/><path d="M36 30H64C60 38 52 42 50 46C48 42 40 38 36 30Z" fill="#ff9a5c"/>'
                     + _line("M16 12H84M16 88H84", "#ffc85c", 18, 9),
    "icon_all": "".join(f'<path d="M{x} {y - 20}L{x + 20} {y}L{x} {y + 20}L{x - 20} {y}Z" fill="{c}" {O}/>'
                        for x, y, c in [(50, 26, "#ffc85c"), (26, 50, "#4fd6a0"), (74, 50, "#8fd4ff"), (50, 74, "#f0744a")]),
    # White, so that a screen can tint it with the color of a set.
    "icon_set": f'<path d="M26 9H74V91L50 70L26 91Z" fill="#fff" {O}/>',
    "icon_crowns": _CROWNS,
    "icon_runes": _runes(),
    "icon_check": _line("M20 52L42 74L82 26", "#7dffb0", 30, 15),
    "icon_close": _line("M22 22L78 78M78 22L22 78", "#faeed6", 32, 16),
    "icon_menu": _line("M17 17H83M17 50H83M17 83H83", "#faeed6", 24, 12),
    "icon_whole_board": _line("M14 38V14H38M62 14H86V38M86 62V86H62M38 86H14V62", "#faeed6", 26, 12),
    **{name + ending: shape(*tones) for name, shape in [("icon_shop", _stall), ("icon_loadout", _chest), ("icon_swords", _swords), ("icon_settings", _gear)]
       for ending, tones in [("", _IDLE), ("_chosen", _CHOSEN)]},
    "icon_use": _gem("#ffc85c"),
    "icon_use_spent": _gem("#2a1b47"),
    "icon_home": _pawn("#ffc85c", OUTLINE),
    "icon_home_light": _pawn("#fff3d6", OUTLINE),
    "icon_home_empty": _pawn("#1f1338", "#8a76b8"),
    "slider_knob": f'<path d="M50 6L88 50L50 94L12 50Z" fill="#faeed6" {O}/><path d="M50 26L70 50L50 74L30 50Z" fill="{CYAN}" {O}/>',
}


def icon(name):
    return svg(100, 100, ICONS[name])


def ornament():
    """The line with three gems under headings, 580x30."""
    return svg(580, 34, f'<g transform="translate(0 2)"><path d="M4 15H230M350 15H576" stroke="#ffc85c" stroke-width="5" stroke-linecap="round" opacity=".8"/>'
               f'<path d="M290 0L312 15L290 30L268 15Z" fill="{CYAN}" stroke="{OUTLINE}" stroke-width="5"/>'
               '<path d="M246 6L256 15L246 24L236 15ZM334 6L344 15L334 24L324 15Z" fill="#ffc85c"/></g>')


def rune_ring():
    """Stone ring in a golden frame, 600x616, for eight runes and a time in the middle. The runes are drawn on it by the screen."""
    def disc(radius, fill, y=300):
        return f'<circle cx="300" cy="{y}" r="{radius}" fill="{fill}"/>'

    seams = "".join('<path d="M{:.1f} {:.1f}L{:.1f} {:.1f}" '.format(*(300 + r * f for r in (168, 259) for f in (math.sin(a), -math.cos(a))))
                    + f'stroke="{OUTLINE}" stroke-width="7" stroke-opacity=".7"/>' for a in (math.tau * (i + .5) / 8 for i in range(8)))
    return svg(600, 616, disc(292, OUTLINE, 308) + disc(281, "#8a5210", 306) + disc(292, OUTLINE) + disc(281, "url(#gold)") + disc(265, OUTLINE)
               + disc(259, "url(#stone)") + seams
               + '<path d="M52 262A251 251 0 0 1 548 262" fill="none" stroke="#fff" stroke-opacity=".22" stroke-width="7" stroke-linecap="round"/>'
               + disc(174, OUTLINE) + disc(166, "url(#gold)") + disc(156, OUTLINE) + disc(150, "url(#middle)"),
               '<linearGradient id="gold" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffe19a"/><stop offset=".5" stop-color="#f0ab3c"/>'
               '<stop offset="1" stop-color="#8a5210"/></linearGradient>' + vertical("stone", "#8a68c4", "#4a3178")
               + '<radialGradient id="middle"><stop offset="0" stop-color="#3d2a66"/><stop offset="1" stop-color="#1c1035"/></radialGradient>')


def versus():
    """Even diamond between two players. The letters are a label on top of it."""
    return svg(150, 150, f'<path d="M75 7L143 75L75 143L7 75Z" fill="url(#face)" stroke="{OUTLINE}" stroke-width="12" stroke-linejoin="round"/>'
               '<path d="M75 14.5L135.5 75L75 135.5L14.5 75Z" fill="none" stroke="#ffc85c" stroke-width="6" stroke-linejoin="round"/>',
               vertical("face", "#7a59b3", "#4a3178"))
