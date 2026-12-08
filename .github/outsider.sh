#!/usr/bin/env bash
# Clean-install check: uses the latest published release of a Switchknife package the way a stranger would. Fresh HOME,
# an empty working directory, a bare PATH, nothing from this checkout. The latest GitHub release is tagged
# <package>/v<version> (facts/v0.2.1 is Switchknife.Facts 0.2.1); the script checks that exact version is on nuget.org,
# adds it to a new console project, builds, loads the package and lists it with `dotnet list package`.
# Needs the .NET SDK on the machine that the packages target (a library has nothing to install it with).
# Exit 0 only when every step worked. No published release or package is a failure, not a skip.
# It reads github.com, raw files and nuget.org only, never the GitHub API, so it needs no token and has no API rate limit.
set -euo pipefail

repo=Egoushka/switchknife

fail() { echo "OUTSIDER-FAIL: $*" >&2; exit 1; }

# the SDK is the stranger's own tool: find it before the PATH is cut down to a bare one
dotnet_bin=$(command -v dotnet 2>/dev/null || true)
[ -n "$dotnet_bin" ] || fail "the .NET SDK is required: a Switchknife package is a library, there is nothing to run without it"
dotnet_dir=$(dirname "$(readlink -f "$dotnet_bin")")

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export HOME="$work/home"
mkdir -p "$HOME" "$work/empty"
cd "$work/empty"
export PATH="$dotnet_dir:/usr/local/bin:/usr/bin:/bin"
unset XDG_CONFIG_HOME XDG_DATA_HOME XDG_CACHE_HOME NUGET_PACKAGES
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

command -v curl >/dev/null || fail "curl is required on the machine"

echo "== latest release of $repo"
# github.com/<repo>/releases/latest redirects to the tag page of the latest release (and to the releases list when there
# is none). It is not the API, so it has no per-address rate limit that a shared machine can exhaust.
final=$(curl -sSL -o /dev/null -w '%{url_effective}' "https://github.com/$repo/releases/latest") \
  || fail "could not reach github.com"
case "$final" in
  */releases/tag/*) tag=${final##*/releases/tag/} ;;
  *) fail "$repo has no published release yet; there is nothing to install" ;;
esac
tag=${tag//%2F//}
prefix=${tag%%/v*}
version=${tag#*/v}
[ "$prefix" != "$tag" ] && [ -n "$version" ] || fail "release tag '$tag' is not <package>/v<version>"
echo "latest: $tag"

# the package is the project in the solution file whose name, lowercased with dots and dashes dropped, is switchknife + the tag prefix
want=switchknife$(printf '%s' "$prefix" | tr -d '.\-')
curl -fsSL -o "$work/solution.slnx" "https://raw.githubusercontent.com/$repo/$tag/Switchknife.slnx" \
  || fail "could not read the solution file at $tag"
package=
for name in $(grep -oE 'Path="src/Switchknife[A-Za-z.]*/' "$work/solution.slnx" | sed 's|Path="src/\(.*\)/|\1|'); do
  lower=$(printf '%s' "$name" | tr 'A-Z' 'a-z' | tr -d '.')
  if [ "$lower" = "$want" ]; then package=$name; break; fi
done
[ -n "$package" ] || fail "no package under src/ at $tag matches the tag prefix '$prefix'"
echo "package: $package $version"

echo "== is it on nuget.org"
id=$(printf '%s' "$package" | tr 'A-Z' 'a-z')
code=$(curl -sS -o "$work/nuget.json" -w '%{http_code}' "https://api.nuget.org/v3-flatcontainer/$id/index.json") \
  || fail "could not reach nuget.org"
[ "$code" = 200 ] || fail "$package is not published on nuget.org (HTTP $code), so release $tag has nothing to install"
grep -q "\"$version\"" "$work/nuget.json" || fail "$package $version (release $tag) is not published on nuget.org"

echo "== first run: add it to a new console project, build, load it"
dotnet new console -o app --force > /dev/null
cd app
dotnet add package "$package" --version "$version" > /dev/null
cat > Program.cs <<'CS'
var assembly = System.Reflection.Assembly.Load(args[0]);
var types = assembly.GetExportedTypes();
Console.WriteLine($"{assembly.GetName().Name} {assembly.GetName().Version}: {types.Length} public types");
if (types.Length == 0) return 1;
return 0;
CS
dotnet run -- "$package"

echo "== version: dotnet list package"
listing=$(dotnet list package)
echo "$listing"
printf '%s\n' "$listing" | grep -F "$package" | grep -qF "$version" || fail "dotnet list package does not show $package $version"
echo "outsider: OK"
