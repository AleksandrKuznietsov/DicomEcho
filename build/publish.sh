#!/usr/bin/env bash
# Публикация DicomEcho для linux-x64: Native AOT, один исполняемый файл.
#
#   build/publish.sh [--version X.Y.Z]
#
#   --version  версия сборки (по умолчанию — из Directory.Build.props).
#
# Требования: .NET SDK (global.json), clang, zlib1g-dev. Бинарник требует glibc не старше,
# чем на сборочной машине.
#
# Результат: <artifacts>/linux-x64/DicomEcho и <artifacts>/DicomEcho-<version>-linux-x64 (+ .sha256),
# где <artifacts> — $DICOMECHO_ARTIFACTS или artifacts/ в корне репозитория.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
RID="linux-x64"
ARTIFACTS="${DICOMECHO_ARTIFACTS:-$ROOT/artifacts}"
VERSION=""

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version) VERSION="$2"; shift 2 ;;
        -h|--help) sed -n '2,10p' "$0"; exit 0 ;;
        *) echo "Unknown argument: $1" >&2; exit 2 ;;
    esac
done

cd "$ROOT"
if [[ -z "$VERSION" ]]; then
    VERSION="$(dotnet msbuild src/DicomEcho/DicomEcho.csproj -getProperty:Version)"
fi

echo "==> Publishing DicomEcho $VERSION ($RID)"
dotnet publish src/DicomEcho/DicomEcho.csproj -p:PublishProfile="$RID" -p:Version="$VERSION" -p:DicomEchoArtifactsDir="$ARTIFACTS/" -nologo

PUBLISH_DIR="$ARTIFACTS/$RID"
mapfile -t FILES < <(find "$PUBLISH_DIR" -mindepth 1 -maxdepth 1)
if [[ ${#FILES[@]} -ne 1 || "$(basename "${FILES[0]}")" != "DicomEcho" ]]; then
    echo "ERROR: expected exactly one file 'DicomEcho' in $PUBLISH_DIR, found:" >&2
    printf '  %s\n' "${FILES[@]}" >&2
    exit 1
fi

echo "==> Self-test"
"$PUBLISH_DIR/DicomEcho" --self-test

ARTIFACT="$ARTIFACTS/DicomEcho-$VERSION-$RID"
cp "$PUBLISH_DIR/DicomEcho" "$ARTIFACT"
(cd "$ARTIFACTS" && sha256sum "$(basename "$ARTIFACT")" > "$(basename "$ARTIFACT").sha256")

echo "==> Done"
echo "    $ARTIFACT ($(du -h "$ARTIFACT" | cut -f1))"
if command -v objdump >/dev/null; then
    echo "    requires glibc $(objdump -T "$ARTIFACT" | grep -oE 'GLIBC_[0-9.]+' | sort -Vu | tail -1 | cut -d_ -f2)+"
fi
