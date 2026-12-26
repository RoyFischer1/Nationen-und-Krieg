#!/bin/bash
# im Ordner godot/ aufrufen: benennt das Assembly nach der Version, z. B. NationenUndKrieg_0_31_1
set -e
N="NationenUndKrieg_${1//./_}"
mv NationenUndKrieg.csproj "$N.csproj"
if [ -f NationenUndKrieg.sln ]; then sed "s/NationenUndKrieg/$N/g" NationenUndKrieg.sln > "$N.sln"; rm NationenUndKrieg.sln; fi
sed -i "s#project/assembly_name=\"NationenUndKrieg\"#project/assembly_name=\"$N\"#" project.godot
