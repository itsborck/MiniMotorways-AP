from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED


ROOT = Path(__file__).resolve().parent

SOURCE = ROOT / "apworld" / "mini_motorways"

OUTPUT = ROOT / "dist"

OUTPUT.mkdir(exist_ok=True)

APWORLD = OUTPUT / "mini_motorways.apworld"


def build():
    if not (SOURCE / "__init__.py").exists():
        raise FileNotFoundError(
            "Missing mini_motorways/__init__.py"
        )

    with ZipFile(
        APWORLD,
        "w",
        ZIP_DEFLATED
    ) as archive:

        for file in SOURCE.rglob("*"):
            if not file.is_file():
                continue

            if "__pycache__" in file.parts:
                continue

            if file.suffix == ".pyc":
                continue

            relative = file.relative_to(SOURCE.parent)

            archive.write(file, relative.as_posix())

            print(f"Added: {relative}")

    print()
    print("APWorld built successfully!")
    print(APWORLD)


if __name__ == "__main__":
    build()