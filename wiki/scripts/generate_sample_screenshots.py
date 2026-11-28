#!/usr/bin/env python3
"""Erzeugt valide Beispiel-PNG-Dateien für die in `wiki.db` referenzierten Screenshots.

Warum dieses Skript existiert:
Ermöglicht sofort prüfbare Bilddateien unter `wiki/media/screenshots/` ohne externe
Abhängigkeiten (ausschließlich Python-Standardbibliothek `struct` und `zlib`).
"""

from pathlib import Path
import struct
import sys
import zlib
from typing import Tuple


def build_solid_png(width: int, height: int, rgb: Tuple[int, int, int]) -> bytes:
    """Erstellt ein gültiges RGB-PNG im Speicher mithilfe von `zlib` und CRC32."""
    def make_chunk(chunk_type: bytes, data: bytes) -> bytes:
        chunk_body = chunk_type + data
        return struct.pack(">I", len(data)) + chunk_body + struct.pack(">I", zlib.crc32(chunk_body) & 0xFFFFFFFF)

    signature = b"\x89PNG\r\n\x1a\n"
    ihdr = make_chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))

    raw_rows = bytearray()
    row_pixels = bytes(rgb) * width
    for _iBuffyY in range(height):
        raw_rows.append(0)
        raw_rows.extend(row_pixels)

    idat = make_chunk(b"IDAT", zlib.compress(bytes(raw_rows), level=6))
    iend = make_chunk(b"IEND", b"")
    return signature + ihdr + idat + iend


def generate_sample_screenshots(media_dir: Path) -> int:
    """Schreibt die 4 in `wiki.db` verlinkten Beispiel-Screenshots nach `media_dir`."""
    media_dir.mkdir(parents=True, exist_ok=True)
    specs = {
        "gobd_storno_maske.png": (36, 99, 235),
        "gobd_status_cancelled.png": (220, 38, 38),
        "mahnstufe_3_sperre.png": (217, 119, 6),
        "teillieferung_lieferschein.png": (16, 185, 129),
    }

    iBuffyCreated = 0
    for sBuffyName, rgb_color in specs.items():
        target_path = media_dir / sBuffyName
        target_path.write_bytes(build_solid_png(320, 180, rgb_color))
        iBuffyCreated += 1
    return iBuffyCreated


def main() -> int:
    """Haupteinstiegspunkt zur Erzeugung der Beispiel-Screenshots."""
    target_dir = Path(__file__).resolve().parents[1] / "media" / "screenshots"
    iBuffyCount = generate_sample_screenshots(target_dir)
    print(f"{iBuffyCount} Beispiel-PNGs erzeugt unter: {target_dir}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
