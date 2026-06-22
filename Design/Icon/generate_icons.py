from __future__ import annotations

import argparse
import hashlib
import struct
from dataclasses import dataclass
from pathlib import Path

from PIL import Image


APP_ICON_SIZES = (16, 20, 24, 28, 32, 36, 40, 48, 56, 64, 72, 80, 96, 112, 128, 256)
TRAY_ICON_SIZES = (16, 20, 24, 28, 32, 36, 40, 48, 56, 64, 72, 80, 96, 112, 128)


@dataclass(frozen=True)
class IconSpec:
    name: str
    source_name: str
    output_name: str
    sizes: tuple[int, ...]


SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[1]
RESOURCE_DIR = REPO_ROOT / "Resources"

ICON_SPECS = (
    IconSpec("app", "app-icon-master.png", "AppIcon.ico", APP_ICON_SIZES),
    IconSpec("tray", "tray-icon-master.png", "TrayIcon.ico", TRAY_ICON_SIZES),
)


def encode_dib_frame(image: Image.Image) -> bytes:
    rgba = image.convert("RGBA")
    width, height = rgba.size
    stride = width * 4
    pixel_bytes = rgba.tobytes("raw", "BGRA")
    bottom_up_pixels = b"".join(
        pixel_bytes[y * stride : (y + 1) * stride] for y in range(height - 1, -1, -1)
    )
    mask_stride = ((width + 31) // 32) * 4
    alpha_mask = b"\x00" * (mask_stride * height)

    header = struct.pack(
        "<IiiHHIIiiII",
        40,
        width,
        height * 2,
        1,
        32,
        0,
        len(bottom_up_pixels),
        0,
        0,
        0,
        0,
    )
    return header + bottom_up_pixels + alpha_mask


def build_icon(spec: IconSpec) -> bytes:
    source_path = SCRIPT_DIR / spec.source_name
    with Image.open(source_path) as source:
        source = source.convert("RGBA")
        max_source_size = min(source.size)

        frames: list[tuple[int, bytes]] = []
        for size in spec.sizes:
            if size > max_source_size:
                raise ValueError(
                    f"{spec.output_name} requests {size}px, but {spec.source_name} is only "
                    f"{source.width}x{source.height}. Refusing to upscale."
                )

            resized = source.resize((size, size), Image.Resampling.LANCZOS)
            frames.append((size, encode_dib_frame(resized)))

    header = struct.pack("<HHH", 0, 1, len(frames))
    directory = bytearray()
    payload = bytearray()
    offset = 6 + len(frames) * 16

    for size, frame in frames:
        if size > 256:
            raise ValueError(f"ICO frame size cannot exceed 256px: {size}")

        directory.extend(
            struct.pack(
                "<BBBBHHII",
                0 if size == 256 else size,
                0 if size == 256 else size,
                0,
                0,
                1,
                32,
                len(frame),
                offset,
            )
        )
        payload.extend(frame)
        offset += len(frame)

    return header + directory + payload


def read_icon_sizes(path: Path) -> tuple[int, ...]:
    data = path.read_bytes()
    if len(data) < 6:
        raise ValueError(f"{path} is too small to be an ICO file.")

    reserved, icon_type, count = struct.unpack_from("<HHH", data, 0)
    if reserved != 0 or icon_type != 1:
        raise ValueError(f"{path} is not an icon file.")

    sizes: list[int] = []
    offset = 6
    for _ in range(count):
        if offset + 16 > len(data):
            raise ValueError(f"{path} has a truncated ICO directory.")

        width, height = struct.unpack_from("<BB", data, offset)
        sizes.append(256 if width == 0 else width)
        if width != height:
            raise ValueError(f"{path} contains a non-square icon frame.")
        offset += 16

    return tuple(sizes)


def write_icons() -> None:
    for spec in ICON_SPECS:
        icon_bytes = build_icon(spec)
        for target_dir in (SCRIPT_DIR, RESOURCE_DIR):
            target_path = target_dir / spec.output_name
            target_path.write_bytes(icon_bytes)
            print(f"wrote {target_path}")


def check_icons() -> None:
    failures: list[str] = []
    for spec in ICON_SPECS:
        expected = build_icon(spec)
        expected_hash = hashlib.sha256(expected).hexdigest()

        for target_dir in (SCRIPT_DIR, RESOURCE_DIR):
            target_path = target_dir / spec.output_name
            if not target_path.exists():
                failures.append(f"missing {target_path}")
                continue

            actual = target_path.read_bytes()
            actual_sizes = read_icon_sizes(target_path)
            if actual_sizes != spec.sizes:
                failures.append(
                    f"{target_path} sizes are {actual_sizes}, expected {spec.sizes}"
                )

            actual_hash = hashlib.sha256(actual).hexdigest()
            if actual_hash != expected_hash:
                failures.append(
                    f"{target_path} does not match generated {spec.output_name}: "
                    f"{actual_hash} != {expected_hash}"
                )

    if failures:
        raise SystemExit("\n".join(failures))

    print("icon resources match generated outputs")


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate and verify Gamma Pro ICO resources.")
    parser.add_argument(
        "--write",
        action="store_true",
        help="write generated ICOs to Design/Icon and Resources",
    )
    args = parser.parse_args()

    if args.write:
        write_icons()

    check_icons()


if __name__ == "__main__":
    main()
