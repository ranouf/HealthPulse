"""Render the HealthPulse package icon at 128 px with antialiased edges."""

from pathlib import Path

from PIL import Image, ImageDraw


SCALE = 4
SIZE = 128 * SCALE
image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
draw = ImageDraw.Draw(image)

draw.rounded_rectangle((5 * SCALE, 5 * SCALE, 123 * SCALE, 123 * SCALE),
                       radius=27 * SCALE, fill="#123347")
draw.rounded_rectangle((12 * SCALE, 12 * SCALE, 116 * SCALE, 116 * SCALE),
                       radius=22 * SCALE, outline="#3A6475", width=2 * SCALE)

points = [(22, 66), (42, 66), (52, 46), (63, 87), (74, 58),
          (82, 66), (106, 66)]
draw.line([(x * SCALE, y * SCALE) for x, y in points],
          fill="#65E3B5", width=7 * SCALE, joint="curve")
for x, y in (points[0], points[-1]):
    draw.ellipse(((x - 3.5) * SCALE, (y - 3.5) * SCALE,
                  (x + 3.5) * SCALE, (y + 3.5) * SCALE), fill="#65E3B5")

destination = Path(__file__).resolve().parents[1] / "assets" / "healthpulse.png"
destination.parent.mkdir(parents=True, exist_ok=True)
image.resize((128, 128), Image.Resampling.LANCZOS).save(destination, optimize=True)
