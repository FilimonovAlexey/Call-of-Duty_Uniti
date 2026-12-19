"""Package the Windows player separately from the editable Unity project."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import shutil

build = Path("Build")
assert (build / "Breakwater.exe").is_file()
shutil.copytree("Licenses", build / "Licenses", dirs_exist_ok=True)
readme = Path("README.md").read_text("utf-8-sig").split("## Исходники")[0]
readme = readme.replace("Build/Breakwater.exe", "Breakwater.exe")
(build / "README.md").write_text(readme+"[Источники и лицензии](Licenses/Credits.md)\n", "utf-8-sig")

def pack(name, folders, base, required):
    with ZipFile(name,"w",ZIP_DEFLATED,compresslevel=5) as archive:
        for folder in folders:
            root = Path(folder)
            for item in sorted(root.rglob("*")) if root.is_dir() else [root]:
                if not item.is_file() or "__pycache__" in item.parts or item.suffix in {".blend1",".policy"}:
                    continue
                if any("DontShipIt" in part for part in item.parts):
                    continue
                archive.write(item,item.relative_to(base))
    with ZipFile(name) as check:
        assert check.testzip() is None
        assert all(path in check.namelist() for path in required)
        print(name,len(check.namelist()),Path(name).stat().st_size)

pack("Breakwater-Windows-x64.zip",[build],build,["Breakwater.exe","UnityPlayer.dll",
    "Breakwater_Data/data.unity3d","Licenses/inter-OFL.txt"])
pack("Breakwater-Unity.zip",["Assets","ProjectSettings","Tools","Packages","Licenses","README.md",".gitignore"],Path("."),
    ["Assets/Scenes/Breakwater.unity","Tools/Breakwater.blend","Packages/manifest.json","ProjectSettings/ProjectVersion.txt"])
