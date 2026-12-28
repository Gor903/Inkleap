#!/usr/bin/env bash
# Applies project settings and checks them; idempotent.
#
#   tools/bootstrap.sh setup    project settings
#   tools/bootstrap.sh apply    release settings (orientation, SDK levels, icon, version)
#   tools/bootstrap.sh verify   release preflight; live ad IDs are checked only by the build
set -uo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/_unity.sh"

mode="${1:-setup}"

# The marker line decides: a batch editor exits 0 when compilation fails before the method is reached.
run_step() {
  local name="$1" marker="$2"; shift 2
  run_unity "$name" "$@"
  local status=$?
  assert_log_clean "$LOG_DIR/$name.log" || status=1
  if ! grep -q "$marker" "$LOG_DIR/$name.log"; then
    fail "$name never reported success; the method may not have run"
    status=1
  fi
  return "$status"
}

case "$mode" in
  setup) run_step setup "\[Inkleap\] SETUP OK" -nographics -quit -executeMethod Inkleap.Editor.ProjectBootstrap.CISetup ;;
  apply) run_step apply "Release settings applied" -nographics -quit -executeMethod Inkleap.Editor.ReleaseTool.CIApply ;;
  verify) run_step verify "\[Inkleap\] PREFLIGHT OK" -nographics -quit -executeMethod Inkleap.Editor.ReleaseTool.CIVerify ;;
  *) echo "usage: $0 [setup|apply|verify]" >&2; exit 2 ;;
esac
status=$?

if [ "$status" -eq 0 ]; then echo "bootstrap $mode: OK"; else echo "bootstrap $mode: FAILED" >&2; fi
exit "$status"
