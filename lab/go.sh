# go.sh <script.py> [arguments]: builds the test version and, only if that worked, runs the script.
cd "$(dirname "$0")/.." && powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Lab | grep -vE '^\s*\+|^$' ; [ ${PIPESTATUS[0]} -eq 0 ] || exit 1
cd lab && python "$@"
