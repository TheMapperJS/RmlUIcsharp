#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")" && pwd)"
vcpkg_root="${VCPKG_ROOT:-${VCPKG_INSTALLATION_ROOT:-$HOME/vcpkg}}"
package_dir="$root/Native/vcpkg_installed"
build_dir="$root/Native/build"
if [[ ! -x "$vcpkg_root/vcpkg" ]]; then
    echo "Set VCPKG_ROOT to your vcpkg installation." >&2
    exit 1
fi

"$vcpkg_root/vcpkg" install 'rmlui[svg]:x64-linux' "--x-install-root=$package_dir" \
    "--x-buildtrees-root=$build_dir/vcpkg-buildtrees" "--x-packages-root=$build_dir/vcpkg-packages" \
    "--downloads-root=$build_dir/downloads"
cmake -S "$root/Native" -B "$build_dir/rmlui-6.3" \
    "-DCMAKE_TOOLCHAIN_FILE=$vcpkg_root/scripts/buildsystems/vcpkg.cmake" \
    "-DVCPKG_INSTALLED_DIR=$package_dir" -DVCPKG_TARGET_TRIPLET=x64-linux -DCMAKE_BUILD_TYPE=Release
cmake --build "$build_dir/rmlui-6.3" --parallel
cp "$build_dir/rmlui-6.3/libRmlUiWrapper.so" "$build_dir/"
if [[ -n "${1:-}" ]]; then
    mkdir -p "$1"
    cp "$build_dir/libRmlUiWrapper.so" "$1/"
fi
