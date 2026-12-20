"""Package the Windows player separately from the editable Unity project."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import re
import shutil
import sys

build = Path("Build")
assert (build / "Breakwater.exe").is_file()
shutil.copytree("Licenses", build / "Licenses", dirs_exist_ok=True)
readme = Path("README.md").read_text("utf-8-sig").split("## Исходники")[0]
screenshots = re.findall(r"!\[.*?\]\((docs/screenshots/[^)]+)\)", readme)
# Keep the offline guide independent of the repository gallery and download links.
intro = readme.split("\n\n", 2)[:2]
launch = readme[readme.index("## Запуск в Windows"):readme.index("## Скриншоты")]
controls = readme[readme.index("## Управление"):]
readme = "\n\n".join([*intro, launch.rstrip(), controls])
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

if '--project-only' not in sys.argv:
    pack("Breakwater-Windows-x64.zip",[build],build,["Breakwater.exe","UnityPlayer.dll",
    "Breakwater_Data/data.unity3d","Licenses/inter-OFL.txt"])
if '--windows-only' not in sys.argv:
    pack("Breakwater-Unity.zip",["Assets","ProjectSettings","Tools","Packages","Licenses","docs","README.md",".gitignore",".gitattributes"],Path("."),
    ["Assets/Scenes/Breakwater.unity","Tools/Breakwater.blend","Tools/Armoury.blend","Tools/Rigs/arms.rig",
     "Assets/Station/run_rifle.anim","Tools/Rigs/figure.rig","Packages/manifest.json","ProjectSettings/ProjectVersion.txt",
     "Assets/Station/Service block.asset","Assets/Station/Lifeboat.asset","Assets/Editor/Intake.cs",
     "Assets/Scripts/Recovery.cs","Assets/Scripts/Direction.cs","Assets/Scripts/Storm.cs","Assets/Scripts/Breach.cs",
     "Assets/Resources/Sound/VOLogbook.ogg","Assets/Resources/Sound/VOSafe.ogg","Assets/Resources/Sound/VOLost.ogg",
     "Assets/Editor/North.cs","Assets/Editor/Drift.cs","Assets/Scripts/Campaign.cs",
     "Assets/Shaders/Shaft.shader","Assets/Resources/Sound/VOHome.ogg","Tools/check_campaign.py",
     "docs/RELEASE-2.0.md","docs/TESTS-2.0.md",
     "docs/RELEASE-3.0.md","docs/TESTS-3.0.md","Tools/Marine.blend","Tools/marine.py",
     "Assets/Editor/MarineArchitecture.cs","Assets/Editor/MarineMaterials.cs","Assets/Editor/MarineLighting.cs",
     "Assets/Scripts/MarineSystems.cs","Assets/Scripts/ShipFitting.cs","Assets/Art/SeaSlopes.png",
     "Assets/Station/Room Diesel.exr","Tools/Meshes/SurvivalCraft.meshdata",
     *screenshots])
