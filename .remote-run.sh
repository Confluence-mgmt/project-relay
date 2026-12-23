set +e; R=$PWD; bash scripts/setup.sh | tail -1; U=$(id -un)
echo "== A as printed, an empty debian"
cat > /tmp/a.sh <<'X'
apt-get update -qq >/dev/null; apt-get install -yqq curl ca-certificates python3 >/dev/null 2>&1; useradd -m first; chmod 2775 /usr/local/lib
s() { stat -c "%U:%G %a %n" /usr/local /usr/local/bin /usr/local/lib /usr/local/share /usr/local/include; }
s > /before; cd /src; bash scripts/setup.sh > /said 2>&1; line=$(sed -n 's/^      //p' /said | grep nodejs); echo "$line"
bash -c "${line/dde10a/dde10b}" 2>&1 | tail -2; ls /usr/local/bin | wc -l | sed 's/^/files after a wrong checksum: /'; rm -f ~/node.tar.gz
bash -c "$line"; s > /after; diff /before /after && echo "owners and rights are the same"; stat -c "%U:%G %a %n" /usr/local/bin/node; node --version; find /usr/local ! -user root | wc -l | sed 's/^/not owned by root: /'; ls ~/node.tar.gz 2>&1
su first -c "echo x > /usr/local/bin/ls" 2>&1; su first -c "echo x > /usr/local/bin/node" 2>&1
X
docker run --rm -v "$PWD:/src" -v /tmp/a.sh:/a.sh debian:12 bash /a.sh
echo "== B two patches of one band"
curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/di.sh; git clone -q . /tmp/b; cd /tmp/b; echo '{ "sdk": { "version": "8.0.400", "rollForward": "latestPatch" } }' > global.json
for v in 8.0.400 8.0.401; do HOME=/tmp/hb bash /tmp/di.sh --version $v --install-dir /tmp/hb/.dotnet >/dev/null; HOME=/tmp/hb bash scripts/setup.sh; echo "with $v: exit $?"; done; cd "$R"
echo "== C no network, old node, no .NET"
mkdir -p /tmp/fc /tmp/hc; printf '#!/bin/sh\necho "curl: (6) Could not resolve host" >&2; exit 6\n' > /tmp/fc/curl; printf '#!/bin/sh\necho 18\n' > /tmp/fc/node; printf '#!/bin/sh\nexit 1\n' > /tmp/fc/dotnet; chmod +x /tmp/fc/*
HOME=/tmp/hc PATH=/tmp/fc:/usr/bin:/bin bash scripts/setup.sh; echo "exit $?"
echo "== E Windows with only python"
mkdir -p /tmp/fe /tmp/he; printf '#!/bin/sh\n[ "$1" = -s ] && echo MINGW64_NT-10.0 || echo x86_64\n' > /tmp/fe/uname; ln -s $(command -v python3) /tmp/fe/python; printf '#!/bin/sh\nexit 9\n' > /tmp/fe/python3; printf '#!/bin/sh\necho 10.0.405\n' > /tmp/fe/dotnet; chmod +x /tmp/fe/uname /tmp/fe/python3 /tmp/fe/dotnet
HOME=/tmp/he PATH=/tmp/fe:$PATH bash scripts/setup.sh; echo "exit $?"; HOME=/tmp/he PATH=/tmp/fe:$PATH bash scripts/setup.sh; echo "again: exit $?"
echo "== F other systems"
mkdir -p /tmp/ff; for s in "Darwin arm64" "Linux aarch64" "Linux i686" "MINGW64_NT-10.0 aarch64"; do set -- $s; printf '#!/bin/sh\n[ "$1" = -s ] && echo %s || echo %s\n' $1 $2 > /tmp/ff/uname; chmod +x /tmp/ff/uname; PATH=/tmp/ff:$PATH bash scripts/setup.sh; echo "exit $?"; done
