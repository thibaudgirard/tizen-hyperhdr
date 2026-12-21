"""Check the package layout, API and file digests before re-signing for a TV."""
import base64, hashlib, sys, zipfile
from urllib.parse import unquote
from xml.etree import ElementTree as ET

with zipfile.ZipFile(sys.argv[1]) as z:
    names = set(z.namelist())
    required = {"bin/Core.dll", "bin/Google.FlatBuffers.dll", "shared/res/tizenhuesync.png",
                "res/licenses/Overscan.txt","res/licenses/tizen-os-ambilight.txt","res/licenses/FlatBuffers.txt",
                "res/licenses/InstrumentSans-OFL.txt","res/panel/edges.png",
                "res/fonts/InstrumentSans-Medium.ttf","res/fonts/InstrumentSans-SemiBold.ttf"}
    assert required <= names and not z.testzip()
    assert not any(n.lower().endswith((".p12",".pfx",".pem",".pdb")) for n in names)
    m = ET.fromstring(z.read("tizen-manifest.xml"))
    assert m.get("package") == "org.overscan.hyperhdr" and m.get("api-version") == "5"
    assert m.find("{*}profile").get("name") == "tv"
    for kind,exe in (("ui","HyperHdrUi.dll"),("service","HyperHdrService.dll")):
        app = m.find("{*}"+kind+"-application")
        assert app.get("appid") == m.get("package")+"."+kind and app.get("exec")==exe and "bin/"+exe in names
    for name in ("author-signature.xml","signature1.xml"):
        signed = set()
        for ref in ET.fromstring(z.read(name)).findall("{*}SignedInfo/{*}Reference"):
            path = unquote(ref.get("URI"))
            if path.startswith("#"): continue
            method = ref.find("{*}DigestMethod").get("Algorithm").split("#")[-1]
            assert hashlib.new(method,z.read(path)).digest() == base64.b64decode(ref.findtext("{*}DigestValue"))
            signed.add(path)
        assert required | {"tizen-manifest.xml","bin/HyperHdrUi.dll","bin/HyperHdrService.dll"} <= signed
print("TPK verified · applications, API, dependencies and signed file digests")
