import os
import sys
import shutil
import subprocess
import tempfile
import venv

from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED


# ==========================================
# Project paths
# ==========================================

ROOT = Path(__file__).resolve().parent

CLIENT = ROOT / "client"

UI = CLIENT / "UI"

RELEASE = ROOT / "release"

DIST = ROOT / "dist"

APWORLD = ROOT / "mini_motorways.apworld"

YAML = ROOT / "MiniMotorways.yaml"

LOADER_CONFIG = RELEASE / "Loader.cfg"

PACKAGE_NAME = "MiniMotorways-Archipelago"

CLIENT_NAME = "MiniMotorwaysClient"


# ==========================================
# Utilities
# ==========================================

def heading(message):

    print()
    print("=" * 55)
    print(message)
    print("=" * 55)
    print()


def run(*args):

    subprocess.run(
        [str(arg) for arg in args],
        cwd=ROOT,
        check=True
    )


def require_file(path):

    if not path.is_file():

        raise FileNotFoundError(
            f"Required file missing: {path}"
        )


# ==========================================
# Build C# projects
# ==========================================

def build_mods():

    heading("Building gameplay mod")

    run(
        "dotnet",
        "build",
        CLIENT / "Client.csproj",
        "-c",
        "Release",
        "-p:DeployToGame=false"
    )

    heading("Building native menu")

    run(
        "dotnet",
        "build",
        UI / "NativeMenu.csproj",
        "-c",
        "Release",
        "-p:DeployToGame=false"
    )

    gameplay_dll = (
        CLIENT
        / "bin"
        / "Release"
        / "net35"
        / "client.dll"
    )

    menu_dll = (
        UI
        / "bin"
        / "Release"
        / "net472"
        / "NativeMenu.dll"
    )

    require_file(gameplay_dll)
    require_file(menu_dll)

    return gameplay_dll, menu_dll


# ==========================================
# Build Archipelago world
# ==========================================

def build_apworld():

    heading("Building APWorld")

    run(
        sys.executable,
        ROOT / "build_apworld.py"
    )

    require_file(APWORLD)

    with ZipFile(APWORLD) as archive:

        if archive.testzip() is not None:

            raise RuntimeError(
                "APWorld archive is corrupted."
            )

        if "mini_motorways/__init__.py" not in archive.namelist():

            raise RuntimeError(
                "APWorld package structure is invalid."
            )

    print("APWorld verified.")


# ==========================================
# Build standalone Python client
# ==========================================

def build_python_client(work):

    heading("Creating isolated Python build environment")

    environment = work / "venv"

    venv.EnvBuilder(
        with_pip=True
    ).create(environment)

    python = (
        environment
        / "Scripts"
        / "python.exe"
    )

    require_file(python)

    heading("Installing build dependencies")

    run(
        python,
        "-m",
        "pip",
        "install",
        "--disable-pip-version-check",
        "websockets==16.0",
        "pyinstaller>=6.11,<7"
    )

    heading("Building standalone Archipelago client")

    run(
        python,
        "-m",
        "PyInstaller",

        "--noconfirm",
        "--clean",

        "--onedir",
        "--console",
        "--noupx",

        "--name",
        CLIENT_NAME,

        "--paths",
        UI,

        "--collect-all",
        "websockets",

        "--distpath",
        work / "python_dist",

        "--workpath",
        work / "python_build",

        "--specpath",
        work,

        UI / "NativeClient.py"
    )

    client_directory = (
        work
        / "python_dist"
        / CLIENT_NAME
    )

    executable = (
        client_directory
        / f"{CLIENT_NAME}.exe"
    )

    require_file(executable)

    internal_directory = (
        client_directory
        / "_internal"
    )

    if not internal_directory.is_dir():

        raise RuntimeError(
            "Bundled Python runtime missing."
        )

    print("Standalone client built successfully.")

    return client_directory


# ==========================================
# Test standalone client startup
# ==========================================

def test_python_client(client_directory):

    heading("Testing standalone client")

    executable = (
        client_directory
        / f"{CLIENT_NAME}.exe"
    )

    # localhost
    # 38281
    # empty slot
    # empty password

    test_input = (
        b"bG9jYWxob3N0\n"
        b"MzgyODE=\n"
        b"\n"
        b"\n"
    )

    result = subprocess.run(
        [str(executable)],
        cwd=client_directory,
        input=test_input,
        capture_output=True,
        timeout=30
    )

    output = (
        result.stdout + result.stderr
    ).decode(
        "utf-8",
        errors="replace"
    )

    if "Enter your Archipelago slot name." not in output:

        raise RuntimeError(
            "Standalone client startup test failed.\n"
            + output
        )

    print("Standalone client startup verified.")


# ==========================================
# Assemble player package
# ==========================================

def assemble_package(
    work,
    gameplay_dll,
    menu_dll,
    client_directory
):

    heading("Assembling player package")

    package = work / "package"

    mods = package / "Mods"

    user_data = package / "UserData"

    menu = user_data / "APMenu"

    mods.mkdir(
        parents=True,
        exist_ok=True
    )

    user_data.mkdir(
        parents=True,
        exist_ok=True
    )

    # Gameplay DLL

    shutil.copy2(
        gameplay_dll,
        mods / "client.dll"
    )

    # Native menu DLL

    shutil.copy2(
        menu_dll,
        mods / "NativeMenu.dll"
    )

    # Standalone client and dependencies

    shutil.copytree(
        client_directory,
        menu
    )

    # MelonLoader configuration

    shutil.copy2(
        LOADER_CONFIG,
        user_data / "Loader.cfg"
    )

    return package


# ==========================================
# Create release ZIP
# ==========================================

def create_zip(package, output):

    heading("Creating release archive")

    with ZipFile(
        output,
        "w",
        ZIP_DEFLATED,
        compresslevel=9
    ) as archive:

        for file in sorted(package.rglob("*")):

            if not file.is_file():
                continue

            relative = file.relative_to(
                package
            ).as_posix()

            archive.write(
                file,
                relative
            )

    print("Release archive created.")


# ==========================================
# Validate release archive
# ==========================================

def verify_zip(output):

    heading("Verifying release archive")

    required = {
        "Mods/client.dll",
        "Mods/NativeMenu.dll",
        "UserData/Loader.cfg",
        "UserData/APMenu/MiniMotorwaysClient.exe"
    }

    with ZipFile(output) as archive:

        names = set(
            archive.namelist()
        )

        corrupted = archive.testzip()

        if corrupted is not None:

            raise RuntimeError(
                f"Corrupted archive entry: {corrupted}"
            )

        missing = required - names

        if missing:

            raise RuntimeError(
                f"Missing release files: {missing}"
            )

        if not any(
            name.startswith(
                "UserData/APMenu/_internal/"
            )
            for name in names
        ):

            raise RuntimeError(
                "Python runtime missing from archive."
            )

        for name in names:

            if not name.startswith(
                ("Mods/", "UserData/")
            ):

                raise RuntimeError(
                    f"Unexpected archive entry: {name}"
                )

    print("All required files verified.")


# ==========================================
# Main release build
# ==========================================

def main():

    if os.name != "nt":

        raise RuntimeError(
            "Build the Windows release on Windows."
        )

    heading("Mini Motorways Archipelago Release Build")

    required_files = [
        CLIENT / "Client.csproj",
        UI / "NativeMenu.csproj",
        UI / "NativeClient.py",
        UI / "GoalManager.py",
        ROOT / "build_apworld.py",
        LOADER_CONFIG,
        YAML
    ]

    for file in required_files:

        require_file(file)

    DIST.mkdir(
        parents=True,
        exist_ok=True
    )

    with tempfile.TemporaryDirectory() as temporary:

        work = Path(temporary)

        gameplay_dll, menu_dll = build_mods()

        build_apworld()

        client_directory = build_python_client(
            work
        )

        test_python_client(
            client_directory
        )

        package = assemble_package(
            work,
            gameplay_dll,
            menu_dll,
            client_directory
        )

        temporary_zip = (
            work / f"{PACKAGE_NAME}.zip"
        )

        create_zip(
            package,
            temporary_zip
        )

        verify_zip(
            temporary_zip
        )

        final_zip = (
            DIST / f"{PACKAGE_NAME}.zip"
        )

        shutil.copy2(
            temporary_zip,
            final_zip
        )

        shutil.copy2(
            APWORLD,
            DIST / APWORLD.name
        )

        shutil.copy2(
            YAML,
            DIST / YAML.name
        )

    heading("Release build successful")

    print(f"Output directory: {DIST}")

    print()

    for file in [
        final_zip,
        DIST / APWORLD.name,
        DIST / YAML.name
    ]:

        size = file.stat().st_size / (1024 * 1024)

        print(
            f"{file.name} ({size:.2f} MB)"
        )

    print()


if __name__ == "__main__":

    try:

        main()

    except Exception as error:

        print()
        print("=" * 55)
        print("RELEASE BUILD FAILED")
        print("=" * 55)
        print()
        print(error)

        sys.exit(1)