import argparse, csv, hashlib, json, os, shutil, xml.etree.ElementTree as ET
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('package');p.add_argument('development');p.add_argument('baseline');a=p.parse_args()
root=Path(a.package).resolve();dev=Path(a.development).resolve()
assert (root/'Musikbox-Werkstatt-Studio.exe').is_file() and (root/'Programm/Musikbox-Werkstatt-Studio.dll').is_file()
assert not dev.exists() and root not in dev.parents
dev.mkdir(parents=True);events=[]
def sha(f):
 h=hashlib.sha256()
 with f.open('rb') as s:
  for b in iter(lambda:s.read(4*1024*1024),b''):h.update(b)
 return h.hexdigest()
def move(f,category,reason):
 rel=f.relative_to(root);target=dev/category/rel;target.parent.mkdir(parents=True,exist_ok=True)
 events.append([rel.as_posix(),f.stat().st_size,'Entwicklungspaket',reason,target.relative_to(dev).as_posix()]);shutil.move(str(f),target)
# The source package is separate from the complete runnable application.
for f in list((root/'Quellcode').rglob('*')):
 if f.is_file():move(f,'Quelltexte','Projektquellcode wird zum Start nicht geladen')
for f in list(root.rglob('*')):
 if not f.is_file():continue
 n=f.relative_to(root).as_posix()
 if n.startswith('Programm/libvlc/win-x86/') or n.startswith(('Programm/runtimes/win-x86/','Programm/runtimes/win-arm64/')):
  events.append([n,f.stat().st_size,'Entfernt','Andere CPU-Architektur; Anwendung ist Windows x64','']);f.unlink();continue
 if '/sources/' in n or n.lower().endswith(('.tar.gz','.tar.xz','.tgz')):
  move(f,'Drittquellen','Vollständige Drittanbieterquellen separat mitgeliefert');continue
 if n.startswith(('Programm/','Werkzeuge/Apple-Favoriten/')) and f.suffix.lower()=='.xml' and f.with_suffix('.dll').is_file():
  try: is_doc=ET.parse(f).getroot().tag=='doc'
  except ET.ParseError:is_doc=False
  if is_doc:move(f,'API-Dokumentation','API-Dokumentation für Entwickler');continue
# Keep the USB helper executable at its established path. Its binding is patched
# by the SDK task to the managed helper in the shared portable runtime.
helper=root/'Werkzeuge/Apple-Favoriten';shared=root/'Programm'
for f in list(helper.rglob('*')):
 if not f.is_file() or f.name=='Apple-Favoriten-Test.exe':continue
 rel=f.relative_to(helper);target=shared/rel
 if f.suffix.lower() not in ('.dll','.json'):
  continue # licensing texts and diagnostic documentation remain beside the helper
 if target.exists():
  if f.stat().st_size!=target.stat().st_size or sha(f)!=sha(target):raise RuntimeError('Abweichende Laufzeitdatei: '+str(rel))
  events.append([f.relative_to(root).as_posix(),f.stat().st_size,'Gemeinsam genutzt','Byteidentische Datei ist bereits in Programm enthalten',target.relative_to(root).as_posix()]);f.unlink()
 else:
  target.parent.mkdir(parents=True,exist_ok=True);events.append([f.relative_to(root).as_posix(),f.stat().st_size,'Verschoben','Gemeinsame portable Laufzeit',target.relative_to(root).as_posix()]);shutil.move(str(f),target)
# This application has a German UI. Neutral English resources live inside the
# assemblies. Speech models/languages and globalization data are not altered.
cultures={'cs','es','fr','it','ja','ko','pl','pt-BR','ru','tr','zh-Hans','zh-Hant'}
for f in list(shared.rglob('*.resources.dll')):
 rel=f.relative_to(shared)
 if len(rel.parts)==2 and rel.parts[0] in cultures:move(f,'Weitere-Oberflaechensprachen','Zusätzliche .NET-Oberflächenübersetzung; Deutsch und neutrale Ressourcen bleiben')
# Full test logs belong with development, rather than in the user program.
for f in list((root/'Dokumentation/Logs').rglob('*')):
 if f.is_file():move(f,'Pruefprotokolle','Ausführliche Entwicklungsprüfungen')
for folder in sorted([d for d in root.rglob('*') if d.is_dir()],key=lambda d:len(d.parts),reverse=True):
 if not any(folder.iterdir()) and folder.relative_to(root).as_posix() not in {'Daten','Dokumentation','Werkzeuge','Programm'}:folder.rmdir()
with (dev/'Dateipruefung.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f,delimiter=';');w.writerow(['Originalpfad','Bytes','Massnahme','Begruendung','Neuer Pfad']);w.writerows(events)
original=json.loads(Path(a.baseline).read_text());remaining=[f for f in root.rglob('*') if f.is_file()]
summary={'original_files':original['files'],'original_bytes':original['bytes'],'runtime_files_before_manifest':len(remaining),'runtime_bytes_before_manifest':sum(f.stat().st_size for f in remaining),'runtime_folders':sum(d.is_dir() for d in root.rglob('*')),'actions':len(events),'development_bytes':sum(f.stat().st_size for f in dev.rglob('*') if f.is_file())}
(root/'Dokumentation/Paketpruefung.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
(root/'Dokumentation/Kompaktes-Paket.txt').write_text('Musikbox-Werkstatt Studio v0.65.75 – kompakte portable Ausgabe\n\nDieses Programmpaket ist allein vollständig lauffähig. Das Entwicklungspaket ist zum Start nicht erforderlich.\n\nEntfernt: ungenutzte x86-/ARM-Binärdateien. Gemeinsam genutzt: identische .NET-Laufzeit des USB-Hilfsprogramms und der Hauptanwendung. Ausgelagert: Quellcode, Drittanbieterquellen, API-Dokumentation und zusätzliche .NET-Oberflächenübersetzungen. Die kleinen Debugsymbole bleiben für aussagekräftige Fehlerprotokolle erhalten.\n\nAlle Audio-/Videocodecs für Windows x64, beide lokalen Sprachmodelle, die Sprach- und iPhone-Funktionen sowie sämtliche Lizenztexte bleiben erhalten.\n\n'+json.dumps(summary,indent=2)+'\n',encoding='utf-8')
(dev/'LIES-MICH.txt').write_text('Entwicklungspaket der Musikbox-Werkstatt v0.65.75\n\nSeparat aufbewahren. Zum Ausführen der Werkstatt genügt das vollständige Programmpaket.\n\nQuelltexte: vollständiger Projektstand. Drittquellen: sämtliche zuvor mitgelieferten Quellarchive der verwendeten Werkzeuge. Dateipruefung.csv: begründete Maßnahmen. Weitere-Oberflaechensprachen: zusätzliche Frameworkübersetzungen. Lizenztexte verbleiben zusätzlich beim Programm.\n',encoding='utf-8')
print(json.dumps(summary,indent=2))
