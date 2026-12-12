#!/usr/bin/env bash
# Builds libbluray (with its developer dump/test tools) for structural validation of authored
# BDMV output (validate-libbluray.sh uses them). Debian/Ubuntu or WSL Ubuntu, as root:
#   sudo bash build-libbluray-tools.sh <libbluray-src>        (Windows: wsl -d Ubuntu -u root -- bash build-libbluray-tools.sh <src>)
# The source is a checkout of https://code.videolan.org/videolan/libbluray (tested with 1.5.2).
# Output: /opt/libbluray/bin/{index_dump,mobj_dump,mpls_dump,clpi_dump,sound_dump,hdmv_test,bdjo_dump,bdj_test,
#         bd_info,bd_list_titles,bd_splice,libbluray_test} and /opt/libbluray/lib.
set -euo pipefail
SRC="${1:?usage: build-libbluray-tools.sh <path to libbluray source checkout>}"
export DEBIAN_FRONTEND=noninteractive
apt-get install -y -q meson ninja-build pkg-config libxml2-dev libfreetype-dev libfontconfig-dev >/dev/null
rm -rf /opt/src/libbluray && mkdir -p /opt/src && cp -r "$SRC" /opt/src/libbluray
cd /opt/src/libbluray
meson setup build --prefix=/opt/libbluray -Denable_devtools=true -Denable_examples=true -Dbdj_jar=disabled
ninja -C build
ninja -C build install
mkdir -p /opt/libbluray/bin
cp build/src/devtools/{bdj_test,bdjo_dump,clpi_dump,hdmv_test,mobj_dump,mpls_dump} \
   build/src/examples/{index_dump,libbluray_test,sound_dump} \
   build/src/tools/{bd_info,bd_list_titles,bd_splice} /opt/libbluray/bin/
echo "libbluray $(git -C /opt/src/libbluray describe --tags 2>/dev/null || echo unknown) tools in /opt/libbluray/bin"
