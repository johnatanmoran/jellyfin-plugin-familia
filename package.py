import datetime, hashlib, json, os, re, zipfile
from pathlib import Path
from xml.etree import ElementTree

project = ElementTree.parse("src/Familia.csproj")
version = project.findtext(".//Version")
tag = "v" + version
if not re.fullmatch(r"v\d+\.\d+\.\d+", tag) or os.getenv("GITHUB_REF_NAME", tag) != tag:
    raise SystemExit("La etiqueta debe coincidir con la versión del proyecto")
abi = project.find(".//PackageReference[@Include='Jellyfin.Controller']").get("Version")
repo = os.getenv("GITHUB_REPOSITORY", "johnatanmoran/jellyfin-plugin-familia")
url = f"https://github.com/{repo}/releases/download/{tag}"
out = Path("dist")
out.mkdir(exist_ok=True)
archive = out / f"Familia-{version}.zip"
dll = Path("src/bin/Release/net9.0/Familia.dll")
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
    z.write(dll, dll.name)
with zipfile.ZipFile(archive) as z:
    assert z.namelist() == ["Familia.dll"] and z.read(dll.name) == dll.read_bytes()
entry = dict(version=version+".0", targetAbi=abi+".0", sourceUrl=f"{url}/{archive.name}",
             checksum=hashlib.md5(archive.read_bytes()).hexdigest(),
             timestamp=datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
             changelog=Path("NOTES.md").read_text().strip())
plugin = dict(guid="873e494d-8442-434a-ad9c-276bb2130850", name="Familia", category="General",
              owner=repo.split("/")[0], imageUrl=url+"/logo.png",
              overview="Control parental con perfiles Infantil, Teen y Adulto.",
              description="Clasifica tus bibliotecas con gestos y administra perfiles mediante etiquetas. Versión de prueba.",
              versions=[entry])
assert plugin["guid"] in Path("src/Plugin.cs").read_text()
(out/"manifest.json").write_text(json.dumps([plugin], ensure_ascii=False, indent=2)+"\n")
