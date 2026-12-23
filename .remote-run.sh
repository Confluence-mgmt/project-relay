set +e; HERE=$PWD
echo "== A node as printed, debian"
docker run --rm debian:12 bash -c 'apt-get update -qq >/dev/null; apt-get install -yqq curl ca-certificates >/dev/null 2>&1; useradd -m first; stat -c "before %U:%G %u %a %n" /usr/local /usr/local/bin /usr/local/lib; umask 022; curl -fsSL https://nodejs.org/dist/v24.24.0/node-v24.24.0-linux-x64.tar.gz | tar -xz -C /usr/local --strip-components=1; stat -c "after %U:%G %u %a %n" /usr/local /usr/local/bin /usr/local/bin/node /usr/local/lib /usr/local/share /usr/local/include; ls /usr/local; su first -c "echo evil > /usr/local/bin/ls && echo a normal user could write /usr/local/bin/ls"; su first -c "echo x > /usr/local/bin/node && echo and replace node"'
echo "== is there a published checksum"; curl -fsSL https://nodejs.org/dist/v24.24.0/SHASUMS256.txt | grep linux-x64.tar.gz
echo "== what the .NET installer checks"; curl -sIL https://dot.net/v1/dotnet-install.sh | grep -iE "^HTTP|^location"; curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/di.sh; grep -niE "sha|hash|gpg|signature|validate_remote|size" /tmp/di.sh | grep -viE "hash -r|shared" | head -20
echo "== B two patches of one band"
git clone -q . /tmp/b; cd /tmp/b; echo '{ "sdk": { "version": "8.0.400", "rollForward": "latestPatch" } }' > global.json
export HOME=/tmp/hb; mkdir -p $HOME; bash /tmp/di.sh --version 8.0.400 --install-dir $HOME/.dotnet >/dev/null; bash scripts/setup.sh; echo "one: exit $?"; bash /tmp/di.sh --version 8.0.401 --install-dir $HOME/.dotnet >/dev/null; bash scripts/setup.sh; echo "two: exit $?"; PATH=$HOME/.dotnet:$PATH dotnet --version
cd "$HERE"
echo "== C no network for the installer, old node"
mkdir -p /tmp/fc /tmp/hc; printf '#!/bin/sh\necho "curl: (6) Could not resolve host" >&2; exit 6\n' > /tmp/fc/curl; printf '#!/bin/sh\necho 18\n' > /tmp/fc/node; printf '#!/bin/sh\nexit 0\n' > /tmp/fc/dotnet; chmod +x /tmp/fc/*
HOME=/tmp/hc PATH=/tmp/fc:/usr/bin:/bin bash scripts/setup.sh; echo "exit $?"
echo "== D twice, and what is new in HOME"
export HOME=/tmp/hd; mkdir -p $HOME; PATH=/tmp/fd:$PATH bash scripts/setup.sh | tail -2; echo "exit $?"; find $HOME -maxdepth 2 | sort > /tmp/1; find $HOME -type f | xargs md5sum | sort > /tmp/m1; bash scripts/setup.sh; echo "exit $?"; find $HOME -type f | xargs md5sum | sort | diff -q /tmp/m1 - && echo "nothing changed the second time"; cat /tmp/1; git status --short; ls /tmp | grep tmp\\.
echo "== E Windows, only python"
mkdir -p /tmp/fe /tmp/he/.dotnet; printf '#!/bin/sh\necho MINGW64_NT\n' > /tmp/fe/uname; ln -s $(command -v python3) /tmp/fe/python; printf '#!/bin/sh\nexit 9\n' > /tmp/fe/python3; chmod +x /tmp/fe/uname /tmp/fe/python3
printf '#!/bin/sh\n[ "$1" = --list-sdks ] && echo "10.0.405 [x]" || echo 10.0.405\n' > /tmp/fe/dotnet; chmod +x /tmp/fe/dotnet
HOME=/tmp/he PATH=/tmp/fe:$PATH bash scripts/setup.sh; echo "exit $?"; ls -la /tmp/he/.dotnet; cat /tmp/he/.dotnet/python3
echo "== F other systems, no node"
mkdir -p /tmp/ff; cp /tmp/fe/dotnet /tmp/ff; printf '#!/bin/sh\necho 0\n' > /tmp/ff/node; chmod +x /tmp/ff/*
for s in "Darwin arm64" "Linux armv7l" "Linux i686"; do set -- $s; printf '#!/bin/sh\n[ "$1" = -s ] && echo %s || echo %s\n' $1 $2 > /tmp/ff/uname; chmod +x /tmp/ff/uname; echo "-- $s"; HOME=/tmp/hf PATH=/tmp/ff:$PATH bash scripts/setup.sh | grep -A1 Node; done
