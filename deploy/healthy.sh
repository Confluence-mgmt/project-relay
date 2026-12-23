#!/bin/bash
# Healthy means: the service answers a question about rooms within three seconds. Whoever has not signed in is told so with 401, and that is the answer wanted here.
set -u
exec 3<>"/dev/tcp/127.0.0.1/${RELAY_PORT:-47700}" || exit 1
printf 'GET /v1/room HTTP/1.1\r\nHost: 127.0.0.1\r\nConnection: close\r\n\r\n' >&3
IFS= read -r -t 3 line <&3 || exit 1
case $line in "HTTP/1.1 401"*) exit 0 ;; *) echo "answered: ${line%$'\r'}"; exit 1 ;; esac
