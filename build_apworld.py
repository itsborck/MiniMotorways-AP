from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED


ROOT = Path(__file__).resolve().parent

SOURCE = ROOT / "apworld"
OUTPUT = ROOT

PACKAGE_NAME = "mini_motorways"
APWORLD = OUTPUT / f"{PACKAGE_NAME}.apworld"


def build():
    if not (SOURCE / "__init__.py").is_file():
        raise FileNotFoundError(
            "Missing apworld/__init__.py"
        )

    OUTPUT.mkdir(parents=True, exist_ok=True)

    with ZipFile(APWORLD, "w", ZIP_DEFLATED) as archive:

        for file in sorted(SOURCE.rglob("*")):
            if not file.is_file():
                continue

            if "__pycache__" in file.parts:
                continue

            if file.suffix in {".pyc", ".pyo"}:
                continue

            relative = Path(PACKAGE_NAME) / file.relative_to(SOURCE)

            archive.write(file, relative.as_posix())

            print(f"Added {relative}")

    print()
    print("APWorld built successfully!")
    print(APWORLD)


if __name__ == "__main__":
    build()