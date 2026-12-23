set +e; R=$PWD; bash scripts/setup.sh | tail -1; U=$(id -un)
ls /usr/lib/*/libicuuc.so*
echo "== C no network, old node, no .NET"
mkdir -p /tmp/fc /tmp/hc; printf '#!/bin/sh\necho "curl: (6) Could not resolve host" >&2; exit 6\n' > /tmp/fc/curl; printf '#!/bin/sh\necho 18\n' > /tmp/fc/node; printf '#!/bin/sh\nexit 1\n' > /tmp/fc/dotnet; chmod +x /tmp/fc/*
HOME=/tmp/hc PATH=/tmp/fc:/usr/bin:/bin bash scripts/setup.sh; echo "exit $?"
