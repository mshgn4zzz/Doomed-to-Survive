#!/usr/bin/env bash
set -euo pipefail

root=$(cd -- "$(dirname -- "$0")/.." && pwd)
cd "$root"
version=$(awk '/^m_EditorVersion: / {print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
mkdir -p "${QA_OUT:-$root/Artifacts/Checks}"
out=$(cd "${QA_OUT:-$root/Artifacts/Checks}" && pwd)

if [[ ! -x "$editor" ]]; then
    echo "Unity $version not found. Set UNITY_EDITOR to the Unity executable." >&2
    exit 1
fi

if [[ -f Temp/UnityLockfile ]]; then
    echo 'Close Unity for this checkout before starting a test session.' >&2
    exit 1
fi

for bin in cage Xwayland ffmpeg python3; do
    command -v "$bin" > /dev/null || { echo "Missing $bin" >&2; exit 1; }
done

python3 Tools/CheckProject.py
python3 Tools/CheckRecordings.py > "$out/Audio.log"
tail -1 "$out/Audio.log"
state=$(mktemp -d)
trap 'rm -f -- "$state/alsa.conf"; rmdir -- "$state"' EXIT
printf 'pcm.!default { type null }\n' > "$state/alsa.conf"
export WLR_BACKENDS=headless WLR_HEADLESS_OUTPUTS=1 WLR_RENDERER=pixman WLR_NO_HARDWARE_CURSORS=1
export SDL_AUDIODRIVER=dummy PULSE_SERVER="unix:$state/no-server" ALSA_CONFIG_PATH="$state/alsa.conf"
export XDG_SESSION_TYPE=wayland LC_ALL=C.UTF-8
export LANDING_FRAMES="$out/Frames"
unset DISPLAY WAYLAND_DISPLAY

run_suite() {
    local suite=$1
    local status=0
    local log="$out/$suite.log"
    local results="$out/$suite.xml"
    rm -f -- "$log" "$results"
    echo "Testing $suite on an isolated virtual display"
    cage -- env -u WAYLAND_DISPLAY GDK_BACKEND=x11 XDG_SESSION_TYPE=x11 \
        "$editor" -batchmode -force-vulkan -disable-audio -disable-playback-engines AndroidPlayer \
        -projectPath "$root" -logFile "$log" -runTests -testPlatform "$suite" -testResults "$results" \
        >"$out/$suite.display" 2>&1 || status=$?
    if [[ ! -s "$results" ]]; then
        tail -n 40 -- "$log" "$out/$suite.display" >&2
        exit 1
    fi
    python3 - "$results" "$log" "$version" <<'PY'
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

results, log, version = sys.argv[1:]
run = ET.parse(results).getroot()
print(f"{Path(results).stem}: {run.get('passed')}/{run.get('total')} passed in {float(run.get('duration')):.1f} s")
for case in run.iter("test-case"):
    if case.get("result") != "Passed":
        print(case.get("fullname"), case.findtext("failure/message"), case.findtext("failure/stack-trace"))
messages = Path(log).read_text(errors="replace")
if f"Unity Editor version:    {version} " not in messages:
    raise SystemExit(f"Run the test suite with Unity {version}")
errors = re.findall(r"^.*(?:error CS\d+|warning CS\d+|Shader error in|[A-Za-z]+Exception:).*$", messages, re.M)
if errors:
    raise SystemExit("\n".join(errors[:12]))
package_issues = re.findall(
    r"^(?:Package '[^']+' [^\n]*(?:without a signature|invalid signature|security compliance|Limited Trust)|"
    r"\[Package Manager\] (?:Error|Failed to resolve packages))[^\n]*",
    messages, re.M | re.I,
)
upm = Path("Logs/upm.log")
if upm.is_file():
    session = upm.read_text(errors="replace").rsplit("[INFO] Command-line:", 1)[-1]
    package_issues.extend(re.findall(r"^.*\[(?:WARN|ERROR)\] (Package \[[^\]]+\] .+)$", session, re.M))
if package_issues:
    raise SystemExit("\n".join(dict.fromkeys(package_issues)))
if run.get("result") != "Passed" or run.get("total") != run.get("passed") or not int(run.get("total")):
    raise SystemExit("Some tests were missing or failed")
PY
    return "$status"
}

run_suite EditMode
run_suite PlayMode
echo "Logs and in-game frames in $out"
