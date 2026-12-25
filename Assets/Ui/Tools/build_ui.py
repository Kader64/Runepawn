"""Builds Client/Assets/Ui/*.svg and the shared theme. Running it overwrites both. Needs fontTools for the logo."""
import math
from pathlib import Path

from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.ttLib import TTFont

import backgrounds
import icons
import shop
from shapes import CYAN, GOLD, GOLD_LIGHT, OUTLINE, PALETTES, glow, octagon, polygon, slab, svg, vertical

CLIENT = Path(__file__).resolve().parents[3] / "Client"
UI, THEME = CLIENT / "Assets" / "Ui", CLIENT / "App" / "Theme"
CARDS_FOLDER = CLIENT / "Assets" / "Cards"
CREAM = "Color(0.98, 0.933, 0.839, 1)"
DARK = "Color(0.169, 0.082, 0.2, 1)"
NIGHT = "Color(0.106, 0.067, 0.2, 1)"
GOLD_TEXT, GOLD_TEXT_HEX = "Color(1, 0.784, 0.361, 1)", "#ffc85c"

IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=0
mipmaps/generate={mipmaps}
detect_3d/compress_to=0
svg/scale={scale}
"""

styles, items = {}, []


def save(name, content, scale=1.0, folder=None):
    path = (folder or UI) / f"{name}.svg"
    path.write_text(content)
    settings = path.with_name(path.name + ".import")
    if not settings.exists():
        settings.write_text(IMPORT.format(scale=scale, mipmaps="true" if scale > 1 else "false"))


def texture(name, margins, content, tint=None):
    """Registers a stretchable style. Margins and content are (left, top, right, bottom)."""
    key = name + ("_bright" if tint else "")
    styles[key] = (name, margins, content, tint)
    return key


def slab_texture(name, h, palette, cut, depth, rim=0, sheen=True, stud=False, pad=36, pad_y=14, pressed=False, hover=False):
    side = 6 + rim + cut + (20 if stud else 8)
    w = side * 2 + 16
    shift = max(depth - 3, 0) if pressed else 0
    body, defs = slab(w, h - shift, palette, cut, depth - shift, rim, sheen, stud)
    save(name, svg(w, h, f'<g transform="translate(0 {shift})">{body}</g>' if shift else body, defs))
    margins = (side, side + shift, side, side + depth - shift)
    content = (pad + rim, pad_y + rim + shift, pad + rim, pad_y + rim + depth - shift)
    if hover:
        texture(name, margins, content, tint="Color(1.12, 1.12, 1.12, 1)")
    return texture(name, margins, content)


def button(variation, name, h, palette, cut, depth, **options):
    """A button with its normal, hover, pressed and disabled look."""
    normal = slab_texture(name, h, palette, cut, depth, hover=True, **options)
    pressed = slab_texture(name + "_pressed", h, palette, cut, depth, pressed=True, **options)
    disabled = slab_texture(name + "_disabled", h, "off", cut, depth, **{**options, "stud": False})
    states(variation, normal, normal + "_bright", pressed, disabled)


def states(variation, normal, hover, pressed, disabled, base="Button"):
    if variation != "Button":
        items.append(f'{variation}/base_type = &"{base}"')
    for state, style in dict(normal=normal, hover=hover, pressed=pressed, hover_pressed=pressed, disabled=disabled).items():
        items.append(f'{variation}/styles/{state} = SubResource("{style}")')


def panel(variation, style):
    if variation != "PanelContainer":
        items.append(f'{variation}/base_type = &"PanelContainer"')
    items.append(f'{variation}/styles/panel = SubResource("{style}")')


def label(variation, size, color=CREAM, bold=True, outline=0):
    if variation != "Label":
        items.append(f'{variation}/base_type = &"Label"')
        items.append(f"{variation}/font_sizes/font_size = {size}")
    items.append(f"{variation}/colors/font_color = {color}")
    if bold:
        items.append(f'{variation}/fonts/font = SubResource("bold")')
    if outline:
        # The shadow repeats the outline a little lower, which gives the letters weight.
        items.extend([f"{variation}/colors/font_outline_color = {NIGHT}", f"{variation}/colors/font_shadow_color = {NIGHT}",
                      f"{variation}/constants/outline_size = {outline}", f"{variation}/constants/shadow_outline_size = {outline}",
                      f"{variation}/constants/shadow_offset_x = 0", f"{variation}/constants/shadow_offset_y = {max(3, round(size * .07))}"])


def buttons():
    button("Button", "button", 150, "violet", 26, 8)
    button("PrimaryButton", "primary", 160, "ember", 26, 8, rim=8)
    button("PrimaryLargeButton", "primary_large", 250, "ember", 46, 13, rim=13, stud=True)
    button("CloseButton", "close", 130, "ember", 30, 7, pad=20)

    chosen = slab_texture("filter_chosen", 112, "cream", 24, 6, pad=20, pad_y=10)
    idle = slab_texture("filter", 112, "violet", 24, 6, pad=20, pad_y=10, hover=True)
    states("FilterButton", idle, idle + "_bright", chosen, idle)
    items.extend([f"FilterButton/colors/font_pressed_color = {DARK}", f"FilterButton/colors/font_hover_pressed_color = {DARK}",
                  "FilterButton/font_sizes/font_size = 38", "FilterButton/constants/outline_size = 0", "FilterButton/constants/icon_max_width = 52"])

    chosen = slab_texture("choice_chosen", 172, "violet", 36, 8, rim=10)
    idle = slab_texture("choice", 172, "violet", 36, 8, hover=True)
    states("ChoiceButton", idle, idle + "_bright", chosen, idle)

    # Light behind the symbol and a line with a gem under the name, in the size of a tab. It never leaves the bar.
    save("tab_chosen", svg(360, 290, '<g transform="translate(180 135) scale(1 .63)"><circle r="150" fill="url(#light)"/></g>'
         f'<path d="M85 268H160M200 268H275" stroke="{GOLD_TEXT_HEX}" stroke-width="6" stroke-linecap="round"/>'
         f'<path d="M180 255L198 268L180 281L162 268Z" fill="{CYAN}" stroke="{OUTLINE}" stroke-width="5" stroke-linejoin="round"/>',
         '<radialGradient id="light" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="150"><stop offset="0" stop-color="#ffb84d" stop-opacity=".5"/>'
         '<stop offset="1" stop-color="#ffb84d" stop-opacity="0"/></radialGradient>'))
    chosen = texture("tab_chosen", (0, 0, 0, 0), (0, 0, 0, 0))
    styles["empty"] = None
    states("TabButton", "empty", "empty", chosen, "empty")
    items.extend(["TabButton/font_sizes/font_size = 44", f"TabButton/colors/font_color = Color(0.804, 0.749, 0.902, 1)"])


def card(name, height, palette, cut, depth, rim=0, sheen=False):
    """The collection card: a slab with a lit niche for the figure and a place for the name below."""
    side = 6 + rim + cut + 8
    w = side * 2 + 40
    body, defs = slab(w, height, palette, cut, depth, rim, sheen)
    body += f'<path d="{octagon(22, 22, w - 44, height - 130, 30)}" fill="url(#niche)"/>'
    save(name, svg(w, height, body, defs + glow("niche", "#a98bdc", "#4a3178")))
    return texture(name, (side, side + 10, side, 140), (22, 22, 22, depth + 14))


def cards():
    for variation, name, rim in [("PawnCard", "pawn_card", 0), ("PawnCardChosen", "pawn_card_chosen", 12)]:
        style = card(name, 440, "violet", 40, 10, rim)
        states(variation, style, style, style, style)


def match():
    """The match screen: rims of the round portraits, the light around a card, the bar with messages and the plate of a badge."""
    size, middle = 240, 120
    for name, palette in [("blue", "blue"), ("red", "red"), ("green", "green"), ("yellow", "yellow"), ("ready", None)]:
        top, bottom = PALETTES[palette][:2] if palette else ("#ffd27a", "#ffb52e")
        save(f"portrait_{name}", svg(size, size, f'<circle cx="{middle}" cy="{middle}" r="{middle}" fill="{OUTLINE}"/>'
             f'<circle cx="{middle}" cy="{middle}" r="{middle - 8}" fill="url(#rim)"/><circle cx="{middle}" cy="{middle}" r="{middle - 22}" fill="{OUTLINE}"/>', vertical("rim", top, bottom)))

    # 30 wider than a card of 252 x 338 on every side. The light is made of strokes, because a blur is not drawn the same everywhere.
    outline = octagon(38, 38, 236, 322, 36)
    for name, color in [("move", "#4dff7c"), ("use", "#ffb52e")]:
        light = "".join(f'<path d="{outline}" fill="none" stroke="{color}" stroke-width="{width}" stroke-opacity=".09" stroke-linejoin="round"/>' for width in range(24, 72, 6))
        save(f"card_light_{name}", svg(312, 398, f'{light}<path d="{outline}" fill="none" stroke="{OUTLINE}" stroke-width="22"/><path d="{outline}" fill="none" stroke="{color}" stroke-width="12"/>'))
    save("light", svg(300, 300, '<circle cx="150" cy="150" r="150" fill="url(#light)"/>', '<radialGradient id="light"><stop offset=".45" stop-color="#ffc85c" stop-opacity=".75"/>'
         '<stop offset="1" stop-color="#ffc85c" stop-opacity="0"/></radialGradient>'))

    lines = '<rect width="1080" height="4" fill="url(#line)"/><rect y="124" width="1080" height="4" fill="url(#line)"/>'
    save("message_bar", svg(1080, 128, f'<rect width="1080" height="128" fill="url(#ribbon)"/>{lines}',
         f'<linearGradient id="ribbon"><stop offset="0" stop-color="{OUTLINE}" stop-opacity="0"/><stop offset=".2" stop-color="{OUTLINE}" stop-opacity=".88"/>'
         f'<stop offset=".8" stop-color="{OUTLINE}" stop-opacity=".88"/><stop offset="1" stop-color="{OUTLINE}" stop-opacity="0"/></linearGradient>'
         '<linearGradient id="line"><stop offset=".08" stop-color="#f0a83f" stop-opacity="0"/><stop offset=".5" stop-color="#ffc766"/><stop offset=".92" stop-color="#f0a83f" stop-opacity="0"/></linearGradient>'))
    panel("MessageBarPanel", texture("message_bar", (0, 8, 0, 8), (24, 0, 24, 0)))
    panel("BadgePanel", slab_texture("badge", 80, "blue", 20, 7, pad=20, pad_y=14))
    panel("BadgeReadyPanel", slab_texture("badge_ready", 80, "gold", 20, 7, pad=20, pad_y=14))


def panels():
    panel("CardPanel", slab_texture("panel", 200, "night", 34, 8, sheen=False, pad=34, pad_y=30))
    panel("PlaquePanel", slab_texture("plaque", 196, "night", 40, 8, rim=10, stud=True, pad=40, pad_y=12))
    panel("SheetPanel", slab_texture("sheet", 400, "violet", 60, 12, rim=12, sheen=False, pad=36, pad_y=28))
    panel("WindowPanel", slab_texture("window", 400, "night", 50, 10, rim=12, sheen=False, pad=28, pad_y=24))
    panel("InfoPanel", slab_texture("info", 250, "night", 50, 9, sheen=False, pad=40, pad_y=16))
    panel("EnemyPanel", slab_texture("enemy", 150, "red", 34, 8, pad=16, pad_y=10))
    panel("OwnPanel", slab_texture("own", 150, "blue", 34, 8, pad=16, pad_y=10))
    panel("GreenPanel", slab_texture("green", 150, "green", 34, 8, pad=16, pad_y=10))
    panel("YellowPanel", slab_texture("yellow", 150, "yellow", 34, 8, pad=16, pad_y=10))
    panel("AvatarPanel", slab_texture("avatar", 114, "ember", 26, 6, rim=7, pad=6, pad_y=4))
    panel("EnemyAvatarPanel", slab_texture("avatar_enemy", 114, "violet", 26, 6, rim=7, pad=6, pad_y=4))
    for color in ("Blue", "Red", "Green"):
        panel(f"{color}AvatarPanel", slab_texture(f"avatar_{color.lower()}", 114, color.lower(), 26, 6, rim=7, pad=6, pad_y=4))
    for variation, palette in [("RoundPanel", "violet"), ("RoundDoublePanel", "gold"), ("RoundEndingPanel", "ember"), ("RoundLastPanel", "red")]:
        panel(variation, slab_texture(f"round_{palette}", 88, palette, 22, 8, pad=24, pad_y=0))
    panel("PlayerPanel", slab_texture("player", 132, "violet", 30, 8, pad=16, pad_y=10))

    # The band at the bottom of a match, from edge to edge under one gold line, like the case of the loadout.
    save("controls", svg(64, 400, f'<rect width="64" height="400" fill="url(#face)"/><rect width="64" height="17" fill="{OUTLINE}"/><rect y="6" width="64" height="7" fill="#f0a83f"/>',
         vertical("face", "#553a92", "#2c1b50")))
    panel("ControlsPanel", texture("controls", (0, 20, 0, 0), (0, 0, 0, 0)))

    save("tab_bar", svg(64, 290, f'<path d="M0 40H64V290H0Z" fill="url(#face)"/><path d="M0 40H64" stroke="{OUTLINE}" stroke-width="18"/>'
         f'<path d="M0 47H64" stroke="{GOLD}" stroke-width="7"/><path d="M0 54H64" stroke="#7a59b3" stroke-width="5"/>', vertical("face", "#3d2a66", "#1f1338")))
    panel("TabBarPanel", texture("tab_bar", (8, 64, 8, 8), (16, 0, 16, 28)))


def case():
    """The case of the loadout screen: a band from edge to edge between two gold lines, and tabs that grow out of it."""
    gold, face, bottom = (6, 13), "#4b3288", "#2c1c50"
    band = (f'<rect width="64" height="210" fill="{OUTLINE}"/><rect y="6" width="64" height="192" fill="{GOLD}"/>'
            f'<rect y="6" width="64" height="3" fill="{GOLD_LIGHT}"/><rect y="13" width="64" height="178" fill="url(#face)"/>'
            '<rect y="210" width="64" height="30" fill="url(#shadow)"/>')
    shadow = '<linearGradient id="shadow" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0d0720" stop-opacity=".6"/><stop offset="1" stop-color="#0d0720" stop-opacity="0"/></linearGradient>'
    save("case_tray", svg(64, 240, band, vertical("face", face, bottom) + shadow))
    panel("CaseTrayPanel", texture("case_tray", (8, 16, 8, 52), (0, 0, 0, 0)))
    save("case_runes", backgrounds.case_runes())

    # A tab stands on the band and covers its upper line by 20. The gold of the chosen one runs into the gold of the band.
    def tab(low, high, inset, cut=30, width=160):
        return f'M{inset} {low}V{high + cut}L{inset + cut} {high}H{width - inset - cut}L{width - inset} {high + cut}V{low}Z'

    save("case_tab_chosen", svg(160, 132, f'<path d="{tab(118, 0, 0)}" fill="{OUTLINE}"/><path d="{tab(125, gold[0], gold[0])}" fill="url(#rim)"/>'
         f'<path d="{tab(133, gold[1], gold[1], 27)}" fill="url(#face)"/>', vertical("rim", GOLD_LIGHT, GOLD) + vertical("face", "#6a49b0", face)))
    save("case_tab", svg(160, 132, f'<path d="{tab(112, 14, 0)}" fill="{OUTLINE}"/><path d="{tab(112, 20, 6, 28)}" fill="url(#face)"/>'
         '<path d="M14 50L36 26H124L146 50" fill="none" stroke="#fff" stroke-width="4" stroke-linecap="round" stroke-linejoin="round" stroke-opacity=".22"/>',
         vertical("face", "#38255f", "#281a48")))
    chosen = texture("case_tab_chosen", (44, 48, 44, 24), (16, 8, 16, 20))
    texture("case_tab", (44, 54, 44, 24), (16, 20, 16, 20), tint="Color(1.12, 1.12, 1.12, 1)")
    idle = texture("case_tab", (44, 54, 44, 24), (16, 20, 16, 20))
    states("CaseTabButton", idle, idle + "_bright", chosen, idle)
    items.extend(["CaseTabButton/font_sizes/font_size = 52", "CaseTabButton/colors/font_color = Color(0.804, 0.749, 0.902, 1)",
                  f"CaseTabButton/colors/font_pressed_color = {GOLD_TEXT}", f"CaseTabButton/colors/font_hover_pressed_color = {GOLD_TEXT}"])

    save("case_felt", svg(200, 136, f'<path d="{octagon(0, 0, 200, 136, 30)}" fill="{OUTLINE}" fill-opacity=".5"/>'
         f'<path d="{octagon(6, 6, 188, 124, 27)}" fill="#1d1038" fill-opacity=".55"/>'))
    panel("CaseFeltPanel", texture("case_felt", (44, 44, 44, 44), (26, 22, 26, 22)))
    save("commander_portrait", backgrounds.commander_portrait())
    save("commander_portrait_front", backgrounds.commander_portrait_front())
    save("case_slot_chosen", svg(200, 360, f'<path d="{octagon(6, 6, 188, 348, 34)}" fill="#ffc85c" fill-opacity=".16" stroke="#ffc85c" stroke-width="8" stroke-linejoin="round"/>'))
    panel("CaseSlotChosenPanel", texture("case_slot_chosen", (48, 48, 48, 48), (0, 0, 0, 0)))
    save("name_plate", svg(214, 72, f'<path d="{octagon(4, 4, 206, 64, 18)}" fill="url(#face)" stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>'
         "", vertical("face", "#ffd27e", "#f0a83f")))
    save("name_plate_empty", svg(214, 72, f'<path d="{octagon(4, 4, 206, 64, 18)}" fill="#241540" stroke="#7a59b3" stroke-width="6" stroke-linejoin="round" stroke-dasharray="14 10"/>'))
    panel("NamePlatePanel", texture("name_plate", (28, 34, 28, 26), (10, 4, 10, 6)))
    panel("NamePlateEmptyPanel", texture("name_plate_empty", (28, 26, 28, 26), (10, 4, 10, 6)))
    # A plain recess in the shape and size of a character card.
    save("card_slot", svg(240, 322, f'<path d="{octagon(3, 3, 234, 316, 34)}" fill="#2b1b4e" stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>'))


# The frame of a character card for each set.
CARDS = {"mythical": "green", "barbarians": "red", "mages": "blue", "court": "yellow", "doom": "slate", "commanders": "ember"}


def character_cards():
    """Frames with a window, placed over the background and the character, which have the size of the window. All are 240 x 322 units."""
    CARDS_FOLDER.mkdir(parents=True, exist_ok=True)
    window = octagon(16, 16, 208, 226, 20)

    def save_card(name, body, defs=""):
        save(name, f'<svg xmlns="http://www.w3.org/2000/svg" width="328" height="440" viewBox="0 0 240 322"><defs>{defs}</defs>{body}</svg>\n', scale=1.5, folder=CARDS_FOLDER)

    def hollow(x, y, w, h, cut, fill):
        return f'<path fill-rule="evenodd" d="{octagon(x, y, w, h, cut)}{window}" fill="{fill}"/>'

    for name, palette in CARDS.items():
        save(f"background_{name}", backgrounds.character_card(name), folder=CARDS_FOLDER)
        top, bottom, edge = PALETTES[palette]
        body = f'<path fill-rule="evenodd" d="{octagon(3, 3, 234, 316, 30)}{window}" fill="{OUTLINE}" stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>'
        body += hollow(6, 14, 228, 302, 28, edge) + hollow(6, 6, 228, 302, 28, "url(#face)")
        body += f'<path d="{window}" fill="none" stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>'
        save_card(f"frame_{name}", body, vertical("face", top, bottom))


def sets():
    """The ribbon with the name of a pawn set, and the plate with a price."""
    # The cloth is white with grey ends, so that a screen can tint it with the color of a set. The outline and the seams keep their colors.
    save("set_ribbon", svg(300, 128, '<path d="M4 34H90V122H4L34 78ZM296 34H210V122H296L266 78Z" fill="#9c9c9c"/><path d="M52 8H248V106H52Z" fill="#fff"/>'))
    save("set_ribbon_trim", svg(300, 128, f'<g fill="none" stroke="{OUTLINE}" stroke-width="9" stroke-linejoin="round"><path d="M52 34H5L34 78L5 122H90V106"/>'
         f'<path d="M248 34H295L266 78L295 122H210V106"/><path d="M52 8H248V106H52Z" stroke-width="11"/></g><path d="M58 20H242M58 94H242" stroke="{GOLD_LIGHT}" stroke-width="5"/>'))
    for variation, name in [("SetRibbonPanel", "set_ribbon"), ("SetRibbonTrimPanel", "set_ribbon_trim")]:
        panel(variation, texture(name, (100, 0, 100, 0), (72, 8, 72, 22)))
    panel("PricePanel", slab_texture("price", 88, "cream", 22, 8, pad=24, pad_y=6))
    panel("PriceOffPanel", slab_texture("price_off", 88, "off", 22, 8, pad=24, pad_y=6))


def shop_plates():
    """What the shop needs besides the prices: the balances, the state of a thing and the strip at the top."""
    save("status", svg(104, 88, f'<path d="{octagon(6, 6, 92, 68, 22)}" fill="{OUTLINE}" fill-opacity=".72" stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>'))
    panel("StatusPanel", texture("status", (36, 34, 36, 42), (24, 6, 24, 14)))
    for variation, name, color in [("CrownsPanel", "balance_crowns", GOLD), ("RunesPanel", "balance_runes", "#2fb9c4")]:
        save(name, svg(104, 88, f'<path d="{octagon(5, 5, 94, 78, 22)}" fill="#1f1338" stroke="{OUTLINE}" stroke-width="10" stroke-linejoin="round"/>'
             f'<path d="{octagon(8, 8, 88, 72, 20)}" fill="none" stroke="{color}" stroke-width="4"/>'))
        panel(variation, texture(name, (36, 36, 36, 36), (12, 12, 16, 12)))
    # The same edge as the tab bar, upside down.
    save("top_bar", svg(64, 244, f'<path d="M0 0H64V224H0Z" fill="url(#face)"/><path d="M0 224H64" stroke="{OUTLINE}" stroke-width="22"/>'
         f'<path d="M0 218H64" stroke="#7a59b3" stroke-width="5"/><path d="M0 224H64" stroke="{GOLD}" stroke-width="7"/>', vertical("face", "#2a1b47", "#4a3278")))
    panel("TopBarPanel", texture("top_bar", (8, 8, 8, 36), (24, 0, 24, 36)))
    save("shop_wall", svg(shop.W, shop.WALL_HEIGHT, *shop.wall()))
    save("shop_windows", svg(shop.W, shop.WINDOWS_HEIGHT, *shop.windows()))
    save("gift", svg(200, 200, shop.gift()), scale=2.0)


def bars():
    save("bar", svg(80, 60, f'<path d="{octagon(4, 4, 72, 52, 18)}" fill="#160c2c" stroke="{OUTLINE}" stroke-width="8" stroke-linejoin="round"/>'))
    save("bar_fill", svg(80, 60, f'<path d="{octagon(11, 11, 58, 38, 13)}" fill="url(#fill)"/>', vertical("fill", "#ffd488", "#fb9f2f")))
    background, fill = (texture(name, (30, 29, 30, 29), (0, 30, 0, 30)) for name in ("bar", "bar_fill"))
    items.extend([f'ProgressBar/styles/background = SubResource("{background}")', f'ProgressBar/styles/fill = SubResource("{fill}")',
                  f'HSlider/styles/slider = SubResource("{background}")', f'HSlider/styles/grabber_area = SubResource("{fill}")',
                  f'HSlider/styles/grabber_area_highlight = SubResource("{fill}")',
                  *(f'HSlider/icons/{name} = ExtResource("slider_knob")' for name in ("grabber", "grabber_highlight", "grabber_disabled"))])


def labels():
    label("Label", 44, bold=False)
    label("TitleLabel", 112, outline=30)
    label("HeadingLabel", 76, outline=22)
    label("SubheadingLabel", 54, outline=16)
    label("AccentLabel", 44, GOLD_TEXT)
    label("NoteLabel", 40, "Color(0.851, 0.796, 0.933, 1)", bold=False)
    label("NamePlateLabel", 40, DARK)
    label("PriceLabel", 52, DARK, bold=False)
    label("BalanceLabel", 52, bold=False)
    items.extend(f'{name}/fonts/font = SubResource("numbers")' for name in ("PriceLabel", "BalanceLabel"))
    label("SuccessLabel", 44, "Color(0.553, 1, 0.729, 1)", outline=14)
    label("ErrorLabel", 44, "Color(1, 0.671, 0.58, 1)", outline=14)


def rich_text():
    items.extend(['RichTextLabel/fonts/normal_font = SubResource("regular")', 'RichTextLabel/fonts/bold_font = SubResource("bold")'])


def rays():
    """Light behind the winner. Drawn at half size, because it is only a soft glow."""
    size, middle, half = 1100, 550, math.radians(7)
    wedges = ""
    for index in range(12):
        angle = math.radians(30 * index)
        points = [(middle, middle)] + [(middle + middle * math.sin(angle + side), middle - middle * math.cos(angle + side)) for side in (-half, half)]
        wedges += polygon(points, "url(#light)")
    save("rays", svg(size, size, wedges, f'<radialGradient id="light" gradientUnits="userSpaceOnUse" cx="{middle}" cy="{middle}" r="{middle}">'
         '<stop offset="0" stop-color="#ffe19a" stop-opacity=".34"/><stop offset="1" stop-color="#ffe19a" stop-opacity="0"/></radialGradient>'))


def logo():
    """The game's name as outlines, because Godot does not draw text inside an SVG."""
    font = TTFont(THEME / "Fonts" / "Grenze_800ExtraBold.ttf")
    glyphs, names, size = font.getGlyphSet(), font.getBestCmap(), 214 / font["head"].unitsPerEm
    paths, x = "", 0
    for letter in "Runepawn":
        pen = SVGPathPen(glyphs)
        glyphs[names[ord(letter)]].draw(pen)
        paths += f'<path transform="translate({x} 0)" d="{pen.getCommands()}"/>'
        x += glyphs[names[ord(letter)]].width
    width = round(x * size)

    def layer(y, fill, stroke, thickness):
        # The y axis of a font points up.
        return (f'<g transform="translate(40 {190 + y}) scale({size:.5f} {-size:.5f})" fill="{fill}" stroke="{stroke}" '
                f'stroke-width="{thickness / size:.1f}" stroke-linejoin="round">{paths}</g>')

    letters = ('<linearGradient id="gold" gradientUnits="userSpaceOnUse" x1="0" y1="{0:.0f}" x2="0" y2="0"><stop offset=".1" stop-color="#fff8e6"/>'
               '<stop offset=".5" stop-color="#ffd98a"/><stop offset="1" stop-color="#f2a23c"/></linearGradient>').format(135 / size)
    # Each letter has the gradient in the units of the font, so all of them change color at the same height.
    save("logo", svg(width + 80, 290, layer(16, OUTLINE, OUTLINE, 44) + layer(12, "#7d2413", "#7d2413", 14) + layer(0, "#7d2413", "#7d2413", 14)
                     + layer(0, "url(#gold)", "none", 0), letters), scale=1.5)


def theme():
    used = [name for name in styles if styles[name]]
    files = sorted({styles[name][0] for name in used} | {"slider_knob"})
    out = ['[gd_resource type="Theme" format=3]', "",
           '[ext_resource type="FontFile" path="res://App/Theme/Fonts/Grenze_600SemiBold.ttf" id="regular_file"]',
           '[ext_resource type="FontFile" path="res://App/Theme/Fonts/Grenze_800ExtraBold.ttf" id="bold_file"]']
    out += [f'[ext_resource type="Texture2D" path="res://Assets/Ui/{name}.svg" id="{name}"]' for name in files]
    sides = ("left", "top", "right", "bottom")
    for key in used:
        name, margins, content, tint = styles[key]
        out += ["", f'[sub_resource type="StyleBoxTexture" id="{key}"]', *(f"content_margin_{s} = {float(v)}" for s, v in zip(sides, content)),
                f'texture = ExtResource("{name}")', *(f"texture_margin_{s} = {float(v)}" for s, v in zip(sides, margins))]
        if tint:
            out.append(f"modulate_color = {tint}")
    out += ["", '[sub_resource type="StyleBoxEmpty" id="empty"]', "content_margin_left = 8.0", "content_margin_top = 20.0", "content_margin_right = 8.0", "content_margin_bottom = 22.0"]
    out += ["", '[sub_resource type="StyleBoxFlat" id="screen"]', *(f"content_margin_{s} = 64.0" for s in sides), "bg_color = Color(0.165, 0.102, 0.282, 1)"]
    out += ["", '[sub_resource type="StyleBoxFlat" id="edit"]', "content_margin_left = 36.0", "content_margin_top = 20.0", "content_margin_right = 36.0",
            "content_margin_bottom = 24.0", "bg_color = Color(0.129, 0.086, 0.2, 1)", *(f"border_width_{s} = 4" for s in sides),
            "border_color = Color(0.478, 0.349, 0.702, 1)", *(f"corner_radius_{c} = 18" for c in ("top_left", "top_right", "bottom_right", "bottom_left")), "corner_detail = 1"]
    out += ["", '[sub_resource type="StyleBoxFlat" id="focus"]', "draw_center = false", *(f"border_width_{s} = 5" for s in sides), f"border_color = {CREAM}",
            *(f"corner_radius_{c} = 30" for c in ("top_left", "top_right", "bottom_right", "bottom_left")), "corner_detail = 1"]
    # Digits of one height in all texts. In prices and balances they also have one width. The numbers are the OpenType tags lnum and tnum.
    for key, file, tags in (("regular", "regular", ["lnum"]), ("bold", "bold", ["lnum"]), ("numbers", "bold", ["lnum", "tnum"])):
        features = ", ".join(f"{int.from_bytes(tag.encode())}: 1" for tag in tags)
        out += ["", f'[sub_resource type="FontVariation" id="{key}"]', f'base_font = ExtResource("{file}_file")', f"opentype_features = {{ {features} }}"]
    faded = CREAM.replace(", 1)", ", 0.55)")
    items.extend([*(f"Button/colors/font_{state}color = {CREAM}" for state in ("", "focus_", "hover_", "pressed_", "hover_pressed_")),
                  f"Button/colors/font_disabled_color = {faded}", f"Button/colors/font_outline_color = {NIGHT}", "Button/constants/outline_size = 14",
                  "Button/constants/h_separation = 16", 'Button/fonts/font = SubResource("bold")', "Button/font_sizes/font_size = 52", 'Button/styles/focus = SubResource("focus")',
                  "PrimaryButton/font_sizes/font_size = 60", "PrimaryButton/constants/outline_size = 18",
                  "PrimaryLargeButton/font_sizes/font_size = 104", "PrimaryLargeButton/constants/outline_size = 28",
                  f"LineEdit/colors/caret_color = {CREAM}", f"LineEdit/colors/font_color = {CREAM}", f"LineEdit/colors/font_placeholder_color = {faded}",
                  'LineEdit/styles/focus = SubResource("focus")', 'LineEdit/styles/normal = SubResource("edit")',
                  'Panel/styles/panel = SubResource("screen")', 'PanelContainer/styles/panel = SubResource("screen")'])
    out += ["", "[resource]", 'default_font = SubResource("regular")', "default_font_size = 44", *sorted(items)]
    (THEME / "runepawn_theme.tres").write_text("\n".join(out) + "\n")


if __name__ == "__main__":
    UI.mkdir(parents=True, exist_ok=True)
    for name in ("menu", "loadout", "match"):
        save(f"background_{name}", getattr(backgrounds, name)())
    for name in icons.ICONS:
        save(name, icons.icon(name), scale=2.0 if name != "slider_knob" else 1.0)
    save("versus", icons.versus(), scale=2.0)
    save("rune_ring", icons.rune_ring(), scale=1.5)
    save("ornament", icons.ornament(), scale=2.0)
    logo()
    rays()
    buttons()
    cards()
    panels()
    match()
    case()
    character_cards()
    sets()
    shop_plates()
    bars()
    labels()
    rich_text()
    theme()
