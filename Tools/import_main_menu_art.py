"""Rasterize the supplied SVG originals with resvg-py (install in Temp/python-render)."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path("Temp/python-render").resolve()))
import resvg_py

source = Path("Assets/VhsInheritance/Art/MainMenu")
output = Path("Assets/VhsInheritance/Resources/Art/MainMenu")
for svg in source.glob("*.svg"):
    (output / (svg.stem + ".png")).write_bytes(resvg_py.svg_to_bytes(svg_path=str(svg.resolve())))
    print(svg.stem)
