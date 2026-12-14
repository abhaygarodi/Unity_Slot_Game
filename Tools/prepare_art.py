"""
Prepares the raw assignment art in ArtSource/ for use in Unity.

What it does
------------
* Copies the single sprites into Assets/ under clear, descriptive names.
* Slices the button sprite sheets into one PNG per button state, so each state can be
  plugged straight into a Unity Button's "Sprite Swap" transition.
* Trims transparent padding from the popup panel and the display box so they can be
  9-sliced cleanly.
* Generates three small procedural textures that the provided art does not include:
  a reel shading gradient (makes the flat reels read as cylinders), a soft radial glow
  (win highlight) and a coin (coin shower on big wins).

The script is deterministic: running it again produces identical files.

Usage
-----
    pip install pillow
    python Tools/prepare_art.py
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "ArtSource" / "SlotMachine"
ART = ROOT / "Assets" / "Art"
UI_SPRITES = ROOT / "Assets" / "UI" / "Sprites"

# Source file -> destination. Symbol names follow what the artwork shows.
SINGLE_SPRITES = {
    "bg_gradient.png": ART / "Background" / "Background.png",
    "slot-machine4.png": ART / "Machine" / "MachineCabinet.png",      # cabinet with transparent reel windows
    "slot-machine5.png": ART / "Machine" / "MachineReelWindows.png",  # reel window backdrop (drawn behind reels)
    "slot-machine2.png": ART / "Machine" / "LeverUp.png",
    "slot-machine3.png": ART / "Machine" / "LeverDown.png",
    "slot-symbol1.png": ART / "Symbols" / "Seven.png",
    "slot-symbol2.png": ART / "Symbols" / "Cherry.png",
    "slot-symbol3.png": ART / "Symbols" / "Bell.png",
    "slot-symbol4.png": ART / "Symbols" / "Bar.png",
}

# Vertical sheets: 4 cells of 256x256 -> Normal / Highlighted / Pressed / Disabled.
ICON_BUTTON_SHEETS = {
    "slot_machine_buttons-02.png": "Close",
    "slot_machine_buttons-03.png": "ArrowRight",
    "slot_machine_buttons-04.png": "ArrowLeft",
}
ICON_BUTTON_STATES = ["Normal", "Highlighted", "Pressed", "Disabled"]
ICON_CELL_SIZE = 256

# Yes/No sheet: 3 rows (Normal / Highlighted / Pressed) x 2 columns (Yes / No).
# Bands were measured from the alpha channel of Yes_No_Btn.png.
YES_NO_ROWS = [(83, 224), (274, 415), (465, 606)]
YES_NO_COLUMNS = {"Yes": (70, 440), "No": (548, 918)}
YES_NO_STATES = ["Normal", "Highlighted", "Pressed"]

PADDING = 2


def save(image: Image.Image, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    image.save(destination, optimize=True)
    print(f"  wrote {destination.relative_to(ROOT)}  {image.size[0]}x{image.size[1]}")


def copy_single_sprites() -> None:
    print("Single sprites")
    for source_name, destination in SINGLE_SPRITES.items():
        save(Image.open(SOURCE / source_name).convert("RGBA"), destination)


def slice_icon_buttons() -> None:
    """Crops every state with the same rectangle so the states line up pixel-perfectly."""
    print("Icon button sheets")
    for source_name, button_name in ICON_BUTTON_SHEETS.items():
        sheet = Image.open(SOURCE / source_name).convert("RGBA")
        cells = [sheet.crop((0, i * ICON_CELL_SIZE, ICON_CELL_SIZE, (i + 1) * ICON_CELL_SIZE))
                 for i in range(len(ICON_BUTTON_STATES))]
        boxes = [cell.getchannel("A").getbbox() for cell in cells]
        union = (max(0, min(b[0] for b in boxes) - PADDING),
                 max(0, min(b[1] for b in boxes) - PADDING),
                 min(ICON_CELL_SIZE, max(b[2] for b in boxes) + PADDING),
                 min(ICON_CELL_SIZE, max(b[3] for b in boxes) + PADDING))
        for state, cell in zip(ICON_BUTTON_STATES, cells):
            save(cell.crop(union), UI_SPRITES / "Buttons" / f"{button_name}_{state}.png")


def slice_yes_no_buttons() -> None:
    print("Yes/No button sheet")
    sheet = Image.open(SOURCE / "Yes_No_Btn.png").convert("RGBA")
    for label, (left, right) in YES_NO_COLUMNS.items():
        for state, (top, bottom) in zip(YES_NO_STATES, YES_NO_ROWS):
            box = (left - PADDING, top - PADDING, right + PADDING + 1, bottom + PADDING + 1)
            save(sheet.crop(box), UI_SPRITES / "Buttons" / f"{label}_{state}.png")


def trim_panels() -> None:
    print("Panels")
    for source_name, destination in {
        "popup.png": UI_SPRITES / "Panel.png",
        "slot_machine_Middle_box.png": UI_SPRITES / "DisplayBox.png",
    }.items():
        image = Image.open(SOURCE / source_name).convert("RGBA")
        save(image.crop(image.getchannel("A").getbbox()), destination)


def generate_reel_shade() -> None:
    """Dark gradient at the top and bottom of each reel window to fake cylinder curvature."""
    width, height = 8, 256
    shade_colour = (16, 8, 48)
    edge_fraction = 0.30  # portion of the height (from each edge) that is shaded
    image = Image.new("RGBA", (width, height))
    for y in range(height):
        t = y / (height - 1)
        distance_from_edge = min(t, 1.0 - t)
        strength = max(0.0, 1.0 - distance_from_edge / edge_fraction) ** 1.7
        alpha = round(185 * strength)
        for x in range(width):
            image.putpixel((x, y), (*shade_colour, alpha))
    save(image, ART / "Effects" / "ReelShade.png")


def generate_glow() -> None:
    """White radial glow with a smooth falloff; tinted gold in Unity."""
    size = 128
    image = Image.new("RGBA", (size, size))
    centre = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            distance = (((x - centre) ** 2 + (y - centre) ** 2) ** 0.5) / centre
            alpha = max(0.0, 1.0 - distance) ** 2
            image.putpixel((x, y), (255, 255, 255, round(255 * alpha)))
    save(image, ART / "Effects" / "Glow.png")


def generate_coin() -> None:
    """Simple shaded gold coin, drawn at 4x and downsampled for anti-aliasing."""
    scale, size = 4, 64
    big = size * scale
    image = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    margin = 2 * scale
    draw.ellipse((margin, margin, big - margin, big - margin), fill=(166, 96, 18, 255))           # rim shadow
    draw.ellipse((margin, margin, big - margin - 3 * scale, big - margin - 3 * scale), fill=(255, 196, 54, 255))
    inner = 11 * scale
    draw.ellipse((inner, inner, big - inner, big - inner), fill=(232, 158, 30, 255))             # inner face
    draw.ellipse((inner + 3 * scale, inner + 3 * scale, big - inner, big - inner), fill=(250, 186, 46, 255))
    # Embossed star in the middle.
    centre = big / 2
    star = []
    for i in range(10):
        radius = (14 if i % 2 == 0 else 6) * scale
        angle = -math.pi / 2 + i * math.pi / 5
        star.append((centre + radius * math.cos(angle), centre + radius * math.sin(angle)))
    draw.polygon(star, fill=(255, 232, 140, 255))
    # Specular highlight.
    highlight = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    ImageDraw.Draw(highlight).ellipse((14 * scale, 8 * scale, 34 * scale, 20 * scale), fill=(255, 255, 255, 120))
    image = Image.alpha_composite(image, highlight.filter(ImageFilter.GaussianBlur(3 * scale)))
    save(image.resize((size, size), Image.LANCZOS), ART / "Effects" / "Coin.png")


def main() -> None:
    copy_single_sprites()
    slice_icon_buttons()
    slice_yes_no_buttons()
    trim_panels()
    generate_reel_shade()
    generate_glow()
    generate_coin()
    print("Done.")


if __name__ == "__main__":
    main()
