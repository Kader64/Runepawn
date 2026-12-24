# Character cards

Draws the characters on the cards of the loadout and the shop from their 3D models: flat shades, dark outlines and a transparent background.

```
cd Assets/Cards/Tools/figures && npm install && cd -
python3 Assets/Cards/Tools/build_cards.py wolf
godot --headless --path Client --import
```

It writes `Client/Assets/Cards/<character>.png`, 624 x 678. Without a name it draws all of them. It needs Node, Pillow, NumPy and SciPy.

## Adding a character

1. Export its model first, see [`Assets/Models`](../Models/README.md).
2. Add it to `Tools/figures.json`: the height the camera looks at, how much of the height is visible, and the turn. Copy a similar character. A commander also has `"commander": true`.
3. Run the script and look at the picture. The place on the card is calculated, and the script stops when the figure is cut or does not fit.

The frames and backgrounds of the sets are not made here.
