#!/usr/bin/env bash
# Installs the packed MerDiff tool, starts it, and checks it really works as installed:
#   - the launch link's key is required, and accepted once (redirect + HttpOnly cookie)
#   - the page renders, and every stylesheet, script and icon it links to is served
#   - optionally, a Git repository opens (which proves the native libgit2 library loads)
#
# Usage: build/smoke-test.sh <folder containing MerDiff.*.nupkg> [path to a Git repository]
#
# Everything happens in a temporary folder with its own NuGet cache and recent-repositories file, so a
# stale cached package is never used and nothing is written to the real user profile.
set -euo pipefail

packages=${1:?usage: smoke-test.sh <folder containing MerDiff.*.nupkg> [git repository]}
repo=${2:-}
packages=$(cd "$packages" && pwd)

work=$(mktemp -d)
pid=""
cleanup() {
    if [[ -n "$pid" ]]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; fi
    rm -rf "$work"
}
trap cleanup EXIT

failures=0
pass() { echo "  ok    $1"; }
fail() { echo "  FAIL  $1"; failures=$((failures + 1)); }

nupkg=$(ls "$packages"/MerDiff.*.nupkg | head -n 1)
version=$(basename "$nupkg" .nupkg)
version=${version#MerDiff.}
echo "Smoke-testing MerDiff $version"

NUGET_PACKAGES="$work/nuget" dotnet tool install MerDiff --version "$version" \
    --tool-path "$work/tool" --add-source "$packages" > "$work/install.log" 2>&1 \
    || { cat "$work/install.log"; echo "FAIL: couldn't install the tool"; exit 1; }
pass "installs as a dotnet tool"

reported=$("$work/tool/merdiff" --version)
[[ "$reported" == "merdiff $version" ]] && pass "--version prints '$reported'" || fail "--version printed '$reported'"

args=(--no-browser)
if [[ -n "$repo" ]]; then args=("$(cd "$repo" && pwd)" "${args[@]}"); fi

# Run from the temp folder (not the tool's folder), as a user would, and keep the recent-repositories
# list in the temp folder so the real one is never touched.
(cd "$work" && MerDiff__RecentRepositoriesFile="$work/recent-repositories.json" \
    "$work/tool/merdiff" "${args[@]}" > "$work/run.log" 2>&1) &
pid=$!

url=""
for _ in $(seq 1 120); do
    url=$(grep -oE 'http://127\.0\.0\.1:[0-9]+/[A-Za-z]*\?key=[A-Za-z0-9_-]+' "$work/run.log" || true)
    [[ -n "$url" ]] && break
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 0.5
done

if [[ -z "$url" ]]; then
    cat "$work/run.log"
    echo "FAIL: MerDiff didn't start or didn't print its link"
    exit 1
fi

base=${url%%/[A-Za-z]*\?*}
base=${base%%/\?*}
page=${url#"$base"}
page=${page%%\?*}
pass "listens on ${base#http://} and prints its link"

status() { curl -s -o /dev/null -w '%{http_code}' "$@"; }
jar="$work/cookies.txt"

[[ $(status "$base$page") == 403 ]] && pass "refuses a request without the key" || fail "a request without the key wasn't refused"
[[ $(status "$base$page?key=wrong") == 403 ]] && pass "refuses a wrong key" || fail "a wrong key wasn't refused"
[[ $(status -H 'Host: attacker.example' "$url") == 400 ]] && pass "refuses another host name" || fail "another host name wasn't refused"

code=$(curl -s -c "$jar" -o /dev/null -w '%{http_code} %{redirect_url}' "$url")
[[ $code == "302 $base$page" ]] && pass "accepts the key and redirects to a clean URL" || fail "accepting the key returned '$code'"
grep -q '#HttpOnly_.*merdiff-key' "$jar" && pass "sets an HttpOnly key cookie" || fail "no HttpOnly key cookie"

html=$(curl -s -b "$jar" "$base$page")
[[ $(status -b "$jar" "$base$page") == 200 ]] && pass "serves the page with the cookie" || fail "the page wasn't served with the cookie"
grep -q 'app-toolbar' <<< "$html" && pass "renders the app (toolbar present)" || fail "the page doesn't contain the app"

if [[ -n "$repo" ]]; then
    name=$(basename "$(cd "$repo" && pwd)")
    grep -q ">$name<" <<< "$html" && pass "opens the repository '$name' (libgit2 loads)" || fail "the repository '$name' didn't open"
    grep -q "$name" "$work/recent-repositories.json" 2>/dev/null && pass "keeps its recent list in the test folder" || fail "the recent list wasn't written to the test folder"
fi

assets=$(grep -oE '<(link|script)[^>]+(href|src)="[^"]+"' <<< "$html" | grep -oE '(href|src)="[^"]+"' | cut -d'"' -f2 | grep -v '^http' | sort -u)
count=0
for asset in $assets; do
    count=$((count + 1))
    code=$(status -b "$jar" "$base/${asset#/}")
    [[ $code == 200 ]] || fail "asset $asset returned $code"
done
[[ $count -gt 0 ]] && pass "serves all $count linked assets" || fail "the page links no assets"
[[ $(status "$base/js/merdiff.js") == 403 ]] && pass "refuses assets without the key" || fail "an asset was served without the key"

if [[ $failures -gt 0 ]]; then
    echo "$failures check(s) failed. Tool output:"
    cat "$work/run.log"
    exit 1
fi

echo "All smoke tests passed."
