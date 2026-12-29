# Outils portables (rien n'est installé dans Windows). À charger avec « . tools/env.sh » depuis la racine du projet.
export DOTNET_ROOT='D:\claude\outils\dotnet' DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en DOTNET_NOLOGO=1 PATH="/d/claude/outils/dotnet:$PATH"
GDIR=/d/claude/outils/godot/Godot_v4.8-stable_mono_win64; G=$GDIR/Godot_v4.8-stable_mono_win64_console.exe
# build && vues … : une compilation ratée arrête la suite au lieu de lancer l'ancienne version
build(){ local o; o=$(dotnet build game/SousBois.csproj -v q 2>&1 | grep -E "error|Elapsed" | sort -u | cut -c1-230); echo "$o"; ! grep -q "error" <<< "$o"; }
# vues <préfixe> [options] : enregistre les points de vue dans captures/
vues(){ n=$1; shift; timeout ${T:-85} $G --path game --windowed --resolution ${RES:-1280x720} -- --capture=D:/claude/Projets/sous_bois/captures/$n- "$@" > captures/$n.log 2>&1; grep -E "^VUE" captures/$n.log; grep -E "ERROR|error|Exception|^   at " captures/$n.log | grep -vE "leaked|RID allocations|static string" | sort | uniq -c | sort -rn | cut -c1-230 | head -${E:-8}; }
parcours(){ timeout 100 $G --path game --windowed --resolution 1920x1080 -- --bench=${1:-40} "${@:2}" 2>&1 | grep -E "PARCOURS|LENTE|ERROR" | tail -8; }
importer(){ timeout ${T:-115} $G --headless --path game --import 2>&1 | grep -vE "^\s*$|^Godot|^\[" | tail -${1:-5}; }
# vus <saison> <graine> : ce qu'un marcheur voit vraiment pendant un tour du sentier
vus(){ timeout 58 $G --path game --windowed --resolution 960x540 -- --vus=${3:-9} --season=$1 --graine=${2:-1} > captures/vus-$1-$2.log 2>&1; grep -A 12 "^VUS" captures/vus-$1-$2.log | grep -v "leaked\|WARN\|at:"; grep -E "ERROR|Exception" captures/vus-$1-$2.log | grep -v leaked | head -4; }
