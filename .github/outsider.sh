#!/bin/sh
# What a stranger does on a machine with nothing but the .NET SDK: add Switchknife.Journal to a throwaway console
# project, from NuGet if it is published there, else from the newest asset on the repository's latest GitHub release,
# build the project and run examples/Journal's five-line sample. Healthy: exits 0 and the sample's line is in the
# output. Before any release exists, exits 1 naming what is missing instead of guessing.
# Usage: bash .github/outsider.sh
set -eu

package=Switchknife.Journal
repo_slug=Egoushka/switchknife
expect="hello from switchknife"

root=$(cd "$(dirname "$0")/.." && pwd)
cwd=$(pwd)

# A throwaway project must live outside $root (or it would inherit this repo's own global.json SDK pin)
# and on a filesystem that allows running what it builds (some /tmp mounts are noexec).
work=""
for candidate in "${TMPDIR:-}" /tmp "$cwd" "$HOME" "$(dirname "$root")"; do
    [ -n "$candidate" ] && [ -d "$candidate" ] || continue
    case "$candidate/" in "$root"/*) continue ;; esac
    candidate_work=$(mktemp -d "$candidate/outsider-check.XXXXXX" 2>/dev/null) || continue
    probe="$candidate_work/probe.sh"
    printf '#!/bin/sh\nexit 0\n' >"$probe"
    chmod +x "$probe"
    if "$probe" >/dev/null 2>&1; then
        work=$candidate_work
        break
    fi
    rm -rf "$candidate_work"
done
if [ -z "$work" ]; then
    echo "error: found nowhere writable and executable, outside this repository, to build a throwaway project (tried \$TMPDIR, /tmp, the current directory, \$HOME, and the directory next to this repository)" >&2
    exit 1
fi
trap 'rm -rf "$work"' EXIT

mkdir -p "$work/home"
HOME=$work/home
export HOME

cd "$work"
dotnet new console -o app -n app >"$work/new.log" 2>&1 || { cat "$work/new.log" >&2; exit 1; }
cd app

if dotnet add package "$package" >"$work/add.log" 2>&1; then
    echo "added $package from nuget.org"
else
    echo "$package is not on nuget.org, or nuget.org could not be reached; trying the latest GitHub release of $repo_slug" >&2
    cat "$work/add.log" >&2

    if ! release_json=$(curl -fsSL "https://api.github.com/repos/$repo_slug/releases/latest" 2>"$work/gh.err"); then
        cat "$work/gh.err" >&2
        echo "error: no published release of $package found: it is not on nuget.org, and $repo_slug has no GitHub release (checked https://github.com/$repo_slug/releases/latest)" >&2
        exit 1
    fi

    asset_url=$(printf '%s' "$release_json" \
        | grep -o '"browser_download_url"[[:space:]]*:[[:space:]]*"[^"]*"' \
        | sed -E 's/.*"(https[^"]*)"$/\1/' \
        | grep -i "$package" | grep -i '\.nupkg$' | head -n 1)

    if [ -z "$asset_url" ]; then
        echo "error: no published release of $package found: it is not on nuget.org, and the latest GitHub release of $repo_slug has no $package package asset" >&2
        exit 1
    fi

    mkdir -p "$work/fallback-feed"
    curl -fsSL -o "$work/fallback-feed/$(basename "$asset_url")" "$asset_url"
    dotnet nuget add source "$work/fallback-feed" -n outsider-fallback >"$work/source.log" 2>&1 || { cat "$work/source.log" >&2; exit 1; }
    dotnet add package "$package" -s "$work/fallback-feed" >"$work/add-fallback.log" 2>&1 || { cat "$work/add-fallback.log" >&2; exit 1; }
    echo "added $package from the latest GitHub release of $repo_slug"
fi

cp "$root/examples/Journal/Program.cs" Program.cs

dotnet build -c Release -nologo >"$work/build.log" 2>&1 || { cat "$work/build.log" >&2; exit 1; }

out=$(dotnet run -c Release --no-build)
echo "$out"

case "$out" in
    *"$expect"*) ;;
    *) echo "error: the sample ran but did not print \"$expect\"" >&2; exit 1 ;;
esac

echo "ok: $package installs, builds and runs for a stranger"
