#!/usr/bin/env bash
# Build, test and enforce coverage. Used by the pre-commit hook and by CI, so both check the same thing.
set -euo pipefail
cd "$(dirname "$0")/.."

dotnet test Betty.Wallet.slnx --nologo \
  -p:CollectCoverage=true \
  -p:Threshold=80 \
  -p:ThresholdType=line
