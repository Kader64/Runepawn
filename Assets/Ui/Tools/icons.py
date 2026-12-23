"""Interface icons on a 100x100 field: two tones and a thick dark outline."""
import math

from shapes import CYAN, OUTLINE, svg, vertical

O = f'stroke="{OUTLINE}" stroke-width="7" stroke-linejoin="round" stroke-linecap="round"'


def _gear():
    points = [(50 + r * math.sin(i * math.pi / 4 + a), 50 - r * math.cos(i * math.pi / 4 + a))
              for i in range(8) for a, r in [(-.26, 34), (-.17, 45), (.17, 45), (.26, 34)]]
    return ('<path d="M' + "L".join(f"{x:.1f} {y:.1f}" for x, y in points) + f'Z" fill="#c3b8dc" {O}/>'
            f'<circle cx="50" cy="50" r="24" fill="#8f84b3"/><circle cx="50" cy="50" r="14" fill="{OUTLINE}"/>')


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

ICONS = {
    "icon_duel": _pawns((-1, 18, 62, _BLUE), (39, 18, 62, _RED)),
    "icon_four_players": _pawns((1, 0, 48, _GREEN), (51, 0, 48, _YELLOW), (1, 48, 48, _BLUE), (51, 48, 48, _RED)),
    "icon_bot": f'<path d="M50 26V12" {O}/><circle cx="50" cy="12" r="8" fill="{CYAN}" {O}/><path d="M5 48H16V70H5ZM84 48H95V70H84Z" fill="#8f84b3" {O}/>'
                f'<path d="M25 26H75L87 38V82L77 92H23L13 82V38Z" fill="#c3b8dc" {O}/><path d="M27 44H73V63H27Z" fill="{OUTLINE}"/>'
                f'<circle cx="39" cy="53.5" r="7" fill="{CYAN}"/><circle cx="61" cy="53.5" r="7" fill="{CYAN}"/><path d="M37 77H63" {O}/>',
    "icon_expand": _line("M24 38L50 64L76 38", "#ffc85c", 32, 15),
    "icon_passive": f'<path d="M50 6L88 24V52C88 74 70 88 50 95C30 88 12 74 12 52V24Z" fill="#4fd6a0" {O}/>'
                    '<path d="M50 14L80 28V52C80 58 78 63 75 68L50 14Z" fill="#fff" fill-opacity=".28"/>'
                    f'<path d="M50 28L64 50L50 72L36 50Z" fill="#e9fff5" {O}/>',
    "icon_charges": f'<path d="M50 6L74 40L50 62L26 40Z" fill="#ffc85c" {O}/><path d="M50 14L66 39L50 39Z" fill="#fff" fill-opacity=".45"/>'
                    f'<path d="M22 58L38 77L22 95L6 77Z" fill="#f29a34" {O}/><path d="M78 58L94 77L78 95L62 77Z" fill="#f29a34" {O}/>',
    "icon_cooldown": f'<path d="M24 14H76V24C76 40 58 44 58 50C58 56 76 60 76 76V86H24V76C24 60 42 56 42 50C42 44 24 40 24 24Z" fill="#8fd4ff" {O}/>'
                     '<path d="M34 78C36 68 50 66 50 58C50 66 64 68 66 78Z" fill="#ff9a5c"/><path d="M36 30H64C60 38 52 42 50 46C48 42 40 38 36 30Z" fill="#ff9a5c"/>'
                     + _line("M16 12H84M16 88H84", "#ffc85c", 18, 9),
    "icon_all": "".join(f'<path d="M{x} {y - 20}L{x + 20} {y}L{x} {y + 20}L{x - 20} {y}Z" fill="{c}" {O}/>'
                        for x, y, c in [(50, 26, "#ffc85c"), (26, 50, "#4fd6a0"), (74, 50, "#8fd4ff"), (50, 74, "#f0744a")]),
    "icon_check": _line("M20 54L42 76L82 28", "#7dffb0", 30, 15),
    "icon_close": _line("M22 22L78 78M78 22L22 78", "#faeed6", 32, 16),
    "icon_whole_board": _line("M14 38V14H38M62 14H86V38M86 62V86H62M38 86H14V62", "#faeed6", 26, 12),
    "icon_loadout": f'<path d="M12 40L22 12H78L88 40Z" fill="#8a5bd0" {O}/><path d="M8 40H92V82L84 90H16L8 82Z" fill="#6a42ad" {O}/>'
                    f'<path d="M8 40H92V52H8Z" fill="#ffc85c" {O}/><path d="M40 40H60V64L50 72L40 64Z" fill="#ffdc85" {O}/><path d="M50 50V60" {O}/>',
    "icon_settings": _gear(),
    "icon_use": _gem("#ffc85c"),
    "icon_use_spent": _gem("#2a1b47"),
    "icon_home": _pawn("#ffc85c", OUTLINE),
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


def versus():
    """Even diamond between two players. The letters are a label on top of it."""
    return svg(150, 150, f'<path d="M75 7L143 75L75 143L7 75Z" fill="url(#face)" stroke="{OUTLINE}" stroke-width="12" stroke-linejoin="round"/>'
               '<path d="M75 14.5L135.5 75L75 135.5L14.5 75Z" fill="none" stroke="#ffc85c" stroke-width="6" stroke-linejoin="round"/>',
               vertical("face", "#7a59b3", "#4a3178"))


def hinge():
    return svg(100, 72, f'<path d="M12 4H88V68H12Z" fill="#f2a93b" {O}/><path d="M16 8H84V24H16Z" fill="#ffdc85"/>' + _line("M11 36H89", "#ffc85c", 22, 10))
