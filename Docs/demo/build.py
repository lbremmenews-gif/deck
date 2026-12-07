import json, sys, pathlib
here = pathlib.Path(__file__).parent
data = json.load(open(sys.argv[1]))
for f in data['foes'].values():
    for k in ('Pattern', 'EnragePattern'):
        for m in f[k]:
            for x in ('IsAttack', 'TotalDamage', 'Shadow'): m.pop(x, None)
html = (here / 'template.html').read_text()
html = html.replace('/*STYLE*/', (here / 'style.css').read_text())
html = html.replace('/*DATA*/', json.dumps(data, ensure_ascii=False, separators=(',', ':')))
for k, f in (('ENGINE', 'engine.js'), ('SHADERS', 'shaders.js'), ('UI', 'ui.js')):
    html = html.replace('/*%s*/' % k, (here / f).read_text())
(here / 'index.html').write_text(html)
print(len(html))
