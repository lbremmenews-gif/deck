#!/bin/bash
# compile la caméra du nuage ; erreurs triées dans /tmp/err.txt
cd /home/user/nuage && dotnet build -c Release -v q --nologo > /tmp/b1.txt 2>&1; grep -oE "[A-Za-z.0-9_]+\.cs\([0-9]+,[0-9]+\): error CS[0-9]+: .*" /tmp/b1.txt | sed 's/ \[\/.*//' | sort -u > /tmp/err.txt; n=$(wc -l < /tmp/err.txt); echo "$n erreurs"; head -${1:-25} /tmp/err.txt | cut -c1-330
[ "$n" = 0 ]
