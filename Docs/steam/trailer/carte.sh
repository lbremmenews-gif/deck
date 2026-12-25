#!/bin/bash
# carte.sh : récrit carte.json (pour chaque image du film, « prise:image » si c'est du jeu filmé). Le son la lit : relancer son/mixe.py ensuite.
cd "$(dirname "$0")"; LANGUE=en node atelier.js calc "(()=>{const o=[];for(let F=0;F<222*25;F++){const r=TR.a(F);const k=r&&r[0].prises?r[0].prises(r[1]):[];o.push(k.length===1?k[0][0]+':'+k[0][1]:'')}return o})()" > carte.tmp && mv carte.tmp carte.json && python3 -c "import json;c=json.load(open('carte.json'));print(len(c),'images, dont',sum(map(bool,c)),'du jeu')"
