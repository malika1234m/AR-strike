#!/bin/sh
set -eu
# Mounted only into the matching services. Never echo the keys.
for file in /db/password /auth/jwt /auth/rpc; do
  if [ ! -s "$file" ]; then
    head -c 48 /dev/urandom | base64 > "$file.new"
    chmod 444 "$file.new"
    mv "$file.new" "$file"
  fi
done
