#!/usr/bin/env bash
# Builds the React app, copies it into the API's wwwroot, and publishes one
# self-contained folder (API + site) to ./publish.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"

cd "$root/web"
npm ci
npm run build

wwwroot="$root/api/HoursTracker.Api/wwwroot"
find "$wwwroot" -mindepth 1 ! -name .gitkeep -delete
cp -r "$root/web/dist/." "$wwwroot/"

cd "$root"
dotnet publish api/HoursTracker.Api -c Release -o "$root/publish"
echo "Done. Run it with: cd publish && dotnet HoursTracker.Api.dll"
