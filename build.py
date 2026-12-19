"""Build the two packages and run the display checks offline on Windows."""
import argparse
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import uuid

ROOT = Path(__file__).resolve().parent
SRC = ROOT / "src"
TESTS = ROOT / "tests"


def build(stage, check_only=False):
    windows = Path(os.environ["SystemRoot"])
    framework = windows / "Microsoft.NET"
    fx = next(p for arch in ("Framework64", "Framework")
              if (p := framework / arch / "v4.0.30319").joinpath("csc.exe").is_file())
    compiler = fx / "csc.exe"
    wpf = fx / "WPF"
    gui = ["System.Windows.Forms.dll", wpf / "WindowsBase.dll",
           wpf / "UIAutomationClient.dll", wpf / "UIAutomationTypes.dll"]

    def run(*args):
        subprocess.run(list(map(str, args)), cwd=stage, check=True)

    def compile_cs(name, sources, refs=(), flags=(), embed=True):
        target = stage / (name + ".exe")
        resources = ["/resource:Start/Source/StartButton.bmp,StartButton.bmp"] if embed else []
        run(compiler, "/nologo", "/codepage:65001", "/optimize+", "/out:" + str(target),
            "/r:System.Drawing.dll", *["/r:" + str(r) for r in refs], *resources,
            *flags, *sources)
        return target

    def guide(name, directory):
        text = (ROOT / "docs" / (name + "-guide.txt")).read_text("utf-8-sig")
        (directory / "使用说明.txt").write_bytes((text.strip() + "\n").replace("\n", "\r\n").encode("utf-8-sig"))

    reports = stage / "reports"
    reports.mkdir()
    dist = ROOT / "dist"
    docs = ROOT / "docs"
    helper = stage / "Start"
    source = helper / "Source"
    source.mkdir(parents=True)
    for src in (SRC / "start").iterdir():
        if src.suffix in {".cs", ".manifest", ".cmd", ".bmp"}:
            shutil.copyfile(src, source / src.name)
    for f in ("Whistler-Light.png", "Whistler-Dark.png", "source.jpg"):
        shutil.copyfile(ROOT / "assets" / f, stage / f)
    art = source / "ButtonArt.cs"
    main_sources = sorted(source.glob("*.cs"))
    manifest = "/win32manifest:Start/Source/WhistlerStart.manifest"

    if not check_only:
        run(compile_cs("WcAssets", [art, SRC / "theme" / "WcAssets.cs"]))
        run(sys.executable, ROOT / "tools" / "theme.py")
        (stage / "UI").mkdir()
        run(compile_cs("Buttons", [art, SRC / "theme" / "ButtonStrips.cs"]))
        (helper / "ButtonStrips").mkdir()
        for f in (stage / "UI").glob("*-*.png"):
            shutil.copyfile(f, helper / "ButtonStrips" / f.name)
        shutil.copyfile(stage / "pack" / "Light" / "WSL2-Computer.ico", source / "Whistler.ico")
        run(compile_cs("Sheet", [art, SRC / "theme" / "Sheet.cs"]))
        compile_cs("Start/WhistlerStart", main_sources, gui,
                   ["/target:winexe", "/platform:anycpu", manifest, "/win32icon:Start/Source/Whistler.ico"])
        guide("theme", stage / "release")
        guide("start", helper)
    else:
        import zipfile
        items = ("Watercolor-Win10-11.zip", "Whistler-Start.zip")
        for name in items:
            with zipfile.ZipFile(dist / name) as z:
                if z.testzip() is not None:
                    raise ValueError("ZIP data error")
                if name == items[0]:
                    for member in z.infolist():
                        if member.filename.endswith((".deskthemepack", ".theme")):
                            target = stage / "release" / Path(member.filename).name
                            target.parent.mkdir(exist_ok=True)
                            target.write_bytes(z.read(member))
        sums = (dist / "SHA256SUMS.txt").read_text("ascii").splitlines()
        for name in items:
            digest = hashlib.sha256((dist / name).read_bytes()).hexdigest()
            if digest + "  " + name not in sums:
                raise ValueError("Checksum mismatch: " + name)

    for mode in ("Light", "Dark"):
        directory = stage / "check" / mode
        directory.mkdir(parents=True)
        subprocess.run([windows / "System32" / "expand.exe", stage / "release" / ("Whistler-" + mode + ".deskthemepack"),
                        "-F:*", directory], cwd=stage, check=True, stdout=subprocess.DEVNULL)
    if not check_only:
        run(sys.executable, ROOT / "tools" / "archive.py")
    run(sys.executable, TESTS / "resources.py")
    for name in ("DisplayTests", "Unit"):
        run(compile_cs(name, main_sources+[TESTS / (name + ".cs")], gui, [manifest, "/main:" + name]))
    # Fixtures only create windows on a desktop without an Explorer shell.
    fixture = compile_cs("Fixture", [TESTS / "Fixture.cs", source / "ShellButton.cs"],
                         gui+[wpf / "PresentationCore.dll", wpf / "PresentationFramework.dll", "System.Xaml.dll"],
                         embed=False)
    rc = subprocess.run([fixture], cwd=stage).returncode
    if rc not in (0, 2):
        raise RuntimeError("Window fixture failed")
    if not check_only:
        dist.mkdir(exist_ok=True)
        entries = []
        for z in sorted((stage / "artifacts").glob("*.zip")):
            shutil.copyfile(z, dist / z.name)
            entries.append(hashlib.sha256(z.read_bytes()).hexdigest() + "  " + z.name)
        (dist / "SHA256SUMS.txt").write_bytes(("\n".join(entries)+"\n").encode("ascii"))
        shutil.copyfile(stage / "artifacts" / "Watercolor-Preview.png", docs / "preview.png")
        for report in reports.glob("*.csv"):
            shutil.copyfile(report, docs / report.name)
    print("All checks passed.")


if __name__ == "__main__":
    if sys.platform != "win32" or sys.version_info < (3, 10) or not __debug__ or os.environ.get("PYTHONOPTIMIZE"):
        raise SystemExit("Use Python 3.10+ on Windows without -O or PYTHONOPTIMIZE.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Test committed ZIPs without overwriting them")
    args = parser.parse_args()
    stage = ROOT / (".build-" + uuid.uuid4().hex[:12])
    stage.mkdir()
    try:
        build(stage, args.check)
    finally:
        if stage.resolve().parent == ROOT and stage.name.startswith(".build-"):
            shutil.rmtree(stage)
