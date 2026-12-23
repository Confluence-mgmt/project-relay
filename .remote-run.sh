set +e; HERE=$PWD
echo "== A as printed, debian and as a user with sudo"
cat > /tmp/in.sh <<'I'
apt-get update -qq >/dev/null; apt-get install -yqq curl ca-certificates sudo >/dev/null 2>&1; useradd -m first; echo 'first ALL=(ALL) NOPASSWD: ALL' > /etc/sudoers.d/f; cp -r /src /home/first/src; chown -R first /home/first/src
su first -c 'cd ~/src && bash scripts/setup.sh' > /tmp/o; cat /tmp/o | tail -14
grep '^      ' /tmp/o > /tmp/cmds; su first -c "bash -e /tmp/cmds" > /tmp/o2 2>&1; echo "commands: exit $?"; grep OK /tmp/o2
stat -c "%U %a %n" /usr/local /usr/local/bin /usr/local/bin/node /usr/local/lib /usr/local/share; su first -c "echo x > /usr/local/bin/ls" || echo "a user cannot write there"
ls /home/first; su first -c 'cd ~/src && bash scripts/setup.sh'; echo "again: exit $?"
c=$(grep node.tar.gz /tmp/cmds | sed 's/dde10a/aaaaaa/'); rm -f /usr/local/bin/node; su first -c "$c"; echo "wrong sum: exit $?, node: $(ls /usr/local/bin/node 2>&1)"
I
docker run --rm -v $PWD:/src:ro -v /tmp/in.sh:/in.sh:ro debian:12 bash /in.sh 2>&1 | grep -v -i "pull"
echo "== B two patches"; curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/di.sh
git clone -q . /tmp/b; cd /tmp/b; echo '{ "sdk": { "version": "8.0.400", "rollForward": "latestPatch" } }' > global.json
export HOME=/tmp/hb; mkdir -p $HOME; for v in 8.0.400 8.0.401; do bash /tmp/di.sh --version $v --install-dir $HOME/.dotnet >/dev/null; bash scripts/setup.sh; echo "$v: exit $?"; done
echo '{ "sdk": { "version": "8.0.402", "rollForward": "latestPatch" } }' > global.json; bash scripts/setup.sh | grep setup; echo "needs newer: exit $?"
cd "$HERE"
echo "== C download fails"; mkdir -p /tmp/fc; printf '#!/bin/sh\necho "curl: (6) Could not resolve host" >&2; exit 6\n' > /tmp/fc/curl; printf '#!/bin/sh\necho 18\n' > /tmp/fc/node; printf '#!/bin/sh\nexit 1\n' > /tmp/fc/dotnet; chmod +x /tmp/fc/*
HOME=/tmp/hc PATH=/tmp/fc:/usr/bin:/bin bash scripts/setup.sh; echo "exit $?"
echo "== F"; mkdir -p /tmp/ff; for s in "Darwin arm64" "Linux armv7l"; do set -- $s; printf '#!/bin/sh\n[ "$1" = -s ] && echo %s || echo %s\n' $1 $2 > /tmp/ff/uname; chmod +x /tmp/ff/uname; HOME=/tmp/hf PATH=/tmp/ff:$PATH bash scripts/setup.sh; echo "exit $?"; done; ls -A /tmp/hf 2>&1
