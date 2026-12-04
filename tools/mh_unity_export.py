# Wird in der MakeHuman-Shell ausgefuehrt: baut zwei Figuren und exportiert sie als FBX nach Unity.
import os, traceback
import getpath
from core import G

OUT = '/Users/student/RLFighting/Assets/SelfDefenseRL/Characters'
LOG = '/Users/student/RLFighting/tools/mh_unity_export.log'

FIGURES = [
    dict(name='KleinerePerson', gender=1.0, age=24, muscle=0.6, weight=0.4, height=0.3,
         clothes=['male_casualsuit01', 'shoes02'], hair='short04'),
    dict(name='Angreifer', gender=1.0, age=32, muscle=0.65, weight=0.6, height=0.6,
         clothes=['male_casualsuit03', 'shoes01'], hair='short02'),
]
# Nur die Verteidiger-Figur neu exportieren
FIGURES = FIGURES[:1]


def task(category, name):
    for t in G.app.getCategory(category).tasks:
        if t.name.lower() == name.lower():
            return t
    raise RuntimeError('Task nicht gefunden: %s/%s' % (category, name))


def sysdata(*parts):
    return getpath.getSysDataPath('/'.join(parts))


def build_and_export(f, log):
    human = G.app.selectedHuman
    G.app._resetHuman()
    human.setGender(f['gender'])
    human.setAgeYears(f['age'])
    human.setMuscle(f['muscle'])
    human.setWeight(f['weight'])
    human.setHeight(f['height'])
    human.applyAllTargets()

    clothes = task('Geometries', 'Clothes')
    for c in f['clothes']:
        clothes.selectProxy(sysdata('clothes', c, c + '.mhclo'))
    hair = task('Geometries', 'Hair')
    hair.selectProxy(sysdata('hair', f['hair'], f['hair'] + '.mhclo'))

    task('Pose/Animate', 'Skeleton').chooseSkeleton(sysdata('rigs', 'game_engine.mhskel'))
    log.write('%s: Skelett = %s\n' % (f['name'], human.getSkeleton().name if human.getSkeleton() else None))

    export = task('Files', 'Export')
    fbx = [e for e, r, o in export.formats if e.name.startswith('Filmbox')][0]
    for button, unit in export.scaleButtons:
        button.setSelected(unit == 'meter')
    fbx.binary.setSelected(True)
    fbx.feetOnGround.setSelected(True)

    path = os.path.join(OUT, f['name'] + '.fbx')
    fbx.export(human, lambda ext: path)
    log.write('%s: exportiert nach %s (%d Bytes)\n' % (f['name'], path, os.path.getsize(path)))


def run():
    os.makedirs(OUT, exist_ok=True)
    with open(LOG, 'w') as log:
        for f in FIGURES:
            try:
                build_and_export(f, log)
            except Exception:
                log.write('FEHLER bei %s:\n%s\n' % (f['name'], traceback.format_exc()))
            log.flush()
        log.write('FERTIG\n')


run()
