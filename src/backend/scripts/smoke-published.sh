#!/usr/bin/env bash
# Publishes the service to a temporary folder, starts it from outside the checkout, and resolves a lesson
# and an instance: proves the published output carries content/ beside the binaries (research R2, T035).
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
api="$here/../MathKX.Api"
out="$(mktemp -d "${TMPDIR:-/tmp}/mathkx-publish-XXXXXX")"
port="${MATHKX_SMOKE_PORT:-5099}"
cleanup() {
  if [ -n "${pid:-}" ]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; fi
  rm -rf "$out" 2>/dev/null || true   # Windows may hold the folder briefly; a leftover temp folder is harmless
}
trap cleanup EXIT

dotnet publish "$api" --configuration Release --output "$out/app" --nologo -v quiet

test -f "$out/app/content/registry/generators.json" || { echo "content/ was not published beside the binaries"; exit 1; }

cd "$out"   # outside the checkout: the repository-relative fallback cannot apply
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS="http://127.0.0.1:$port" dotnet "app/MathKX.Api.dll" > "$out/service.log" 2>&1 &
pid=$!

for _ in $(seq 1 60); do
  if curl -fsS "http://127.0.0.1:$port/api/health" > /dev/null 2>&1; then break; fi
  sleep 0.5
done

lessons="$(ls "$here"/../../../content/lessons/*/lesson.json | wc -l | tr -d ' ')"   # as many as the checkout has
curl -fsS "http://127.0.0.1:$port/api/health" | grep -qE "\"lessons\":$lessons[,}]" || { echo "health did not report all $lessons lessons"; cat "$out/service.log"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/lessons/number-bonds-to-ten" | grep -q '"id":"number-bonds-to-ten"' || { echo "lesson did not resolve"; exit 1; }
body="$(curl -fsS "http://127.0.0.1:$port/api/instances/numbers.addition.within-10/1/42")"
echo "$body" | grep -q '"definitionId":"numbers.addition.within-10"' || { echo "instance did not resolve"; exit 1; }
echo "$body" | grep -q '"sum"' && { echo "instance leaked the sum"; exit 1; }
echo "$body" | grep -q '"lessons":\[{"id":"number-bonds-to-ten"' || { echo "instance did not list its lesson"; exit 1; }

# specs/003 T060: the package carries the lesson files and their assets, which deploy.yml ships to production.
curl -fsS "http://127.0.0.1:$port/api/lessons/number-bonds-to-ten/content/en" | grep -q '"markdown":"---' || { echo "lesson content was not published"; exit 1; }
type="$(curl -fsS -o /dev/null -w '%{content_type}' "http://127.0.0.1:$port/api/lessons/number-bonds-to-ten/assets/ten-frame-3-7.svg")"
case "$type" in image/svg+xml*) ;; *) echo "lesson asset was not published (content type '$type')"; exit 1 ;; esac
curl -fsS "http://127.0.0.1:$port/api/visuals/make-ten?a=8&b=5" | grep -q '"type":"make-ten"' || { echo "lesson visuals did not resolve"; exit 1; }
# specs/004 T013: the package carries the named skill files.
curl -fsS "http://127.0.0.1:$port/api/skills" | grep -q '"name":{"nb":"Addisjon opp til 20","en":"Addition within 20"}' || { echo "skill names were not published"; exit 1; }
# specs/005 T008: the package builds and serves the question pools, with operands only.
pool="$(curl -fsS "http://127.0.0.1:$port/api/definitions/numbers.addition.within-10/1/pool")"
[ "$(echo "$pool" | grep -o '"seed":' | wc -l)" -eq 45 ] || { echo "the within-ten pool does not list 45 questions"; exit 1; }
echo "$pool" | grep -q '"sum"' && { echo "the pool leaked a sum"; exit 1; }
# specs/006 T011: the package carries the check files, serves them as identities only, and serves the summary's answers.
checks="$(curl -fsS "http://127.0.0.1:$port/api/checks")"
echo "$checks" | grep -q '"id":"numbers.addition.check-within-20"' || { echo "the pilot check was not published"; exit 1; }
echo "$checks" | grep -q '"sum"' && { echo "the check list leaked a sum"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.addition.within-10/1/22/answer" | grep -q '"answer":{"kind":"integer","value":10}' || { echo "the answer endpoint did not give 10"; exit 1; }
# specs/008: the package carries the equations lesson, its content, and its balance explorer.
curl -fsS "http://127.0.0.1:$port/api/lessons/one-step-equations" | grep -q '"id":"one-step-equations"' || { echo "the equations lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/lessons/one-step-equations/content/nb" | grep -q '"markdown":"---' || { echo "the equations lesson content was not published"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/balance-explorer?a=3&b=7" | grep -q '"type":"balance-explorer"' || { echo "the balance explorer did not resolve"; exit 1; }
# specs/009: the package carries the equation definitions and serves them as x + a = b.
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.one-step.within-10/1/3" | grep -q '"form":"unknown-addend"' || { echo "the equation practice did not resolve"; exit 1; }
# specs/010: the package carries the product equations and the sharing explorer.
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.one-step.times/1/3" | grep -q '"form":"unknown-factor"' || { echo "the product equation practice did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/balance-sharing-explorer?a=3&b=12" | grep -q '"type":"balance-sharing-explorer"' || { echo "the sharing explorer did not resolve"; exit 1; }
# specs/011: the package carries the two-step lesson, its practice, and its explorer.
curl -fsS "http://127.0.0.1:$port/api/lessons/two-step-equations" | grep -q '"id":"two-step-equations"' || { echo "the two-step lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.two-step.within-20/1/3" | grep -q '"form":"two-step"' || { echo "the two-step practice did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/balance-two-step-explorer?a=2&c=3&b=11" | grep -q '"type":"balance-two-step-explorer"' || { echo "the two-step explorer did not resolve"; exit 1; }
# specs/012: the package carries the both-sides lesson, its practice, and its explorer.
curl -fsS "http://127.0.0.1:$port/api/lessons/both-sides-equations" | grep -q '"id":"both-sides-equations"' || { echo "the both-sides lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.both-sides.within-20/1/3" | grep -q '"form":"both-sides"' || { echo "the both-sides practice did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/balance-both-sides-explorer?a=3&c=2&d=1&b=8" | grep -q '"type":"balance-both-sides-explorer"' || { echo "the both-sides explorer did not resolve"; exit 1; }
# specs/014: the package carries the missing-part practice and its ten-frame help.
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.number-bonds.missing-part/1/15" | grep -q '"form":"missing-part"' || { echo "the missing-part practice did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.number-bonds.missing-part/1/15/steps/help/0" | grep -q '"representation":"ten-frame"' || { echo "the ten-frame help did not resolve"; exit 1; }
# specs/015: the package carries the negative-number lessons, practice, and number line.
curl -fsS "http://127.0.0.1:$port/api/lessons/adding-negative-numbers" | grep -q '"id":"adding-negative-numbers"' || { echo "the negative-number lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.negative-numbers.subtract-to-below-zero/1/1" | grep -q '"form":"integer-difference"' || { echo "the negative-number practice did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/number-line-explorer?start=3" | grep -q '"type":"number-line-explorer"' || { echo "the number line did not resolve"; exit 1; }
# specs/016: the package carries the fraction lessons, practice, and explorers.
curl -fsS "http://127.0.0.1:$port/api/lessons/adding-fractions" | grep -q '"id":"adding-fractions"' || { echo "the fraction lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.adding-fractions.add/1/9/answer" | grep -q '"answer":{"kind":"fraction","value":5,"denominator":7}' || { echo "the fraction practice did not answer 5/7"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/equal-fractions-explorer?a=1&b=2" | grep -q '"type":"equal-fractions-explorer"' || { echo "the fraction explorer did not resolve"; exit 1; }
# specs/017: the package carries the percent lessons, practice, and explorers.
curl -fsS "http://127.0.0.1:$port/api/lessons/percent-of-a-number" | grep -q '"id":"percent-of-a-number"' || { echo "the percent lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.percent-of-a-number.several-parts/1/14/answer" | grep -q '"answer":{"kind":"integer","value":21}' || { echo "the percent practice did not answer 21"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/percent-bar-explorer?whole=40" | grep -q '"percent":30,"value":12' || { echo "the percent explorer did not resolve"; exit 1; }
# specs/018: the package carries the area and perimeter lessons, practice, and explorers.
curl -fsS "http://127.0.0.1:$port/api/lessons/area-and-perimeter" | grep -q '"id":"area-and-perimeter"' || { echo "the area lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.area-perimeter.l-area/1/2/answer" | grep -q '"answer":{"kind":"integer","value":33}' || { echo "the area practice did not answer 33"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/area-explorer?width=4&height=3" | grep -q '"width":4,"height":3,"perimeter":14,"area":12' || { echo "the area explorer did not resolve"; exit 1; }
# specs/019: the package carries the power, square-root, and Pythagoras lessons, practice, and the square explorer.
curl -fsS "http://127.0.0.1:$port/api/lessons/pythagoras" | grep -q '"id":"pythagoras"' || { echo "the Pythagoras lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.pythagorean-theorem.hypotenuse/1/2/answer" | grep -q '"answer":{"kind":"integer","value":17}' || { echo "the Pythagoras practice did not answer 17"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/square-explorer?side=3" | grep -q '"side":4,"square":16' || { echo "the square explorer did not resolve"; exit 1; }
# specs/020: the package carries the multiplication and division lessons, practice, and the times explorer.
curl -fsS "http://127.0.0.1:$port/api/lessons/division" | grep -q '"id":"division"' || { echo "the division lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.multiplication-tables.times-tables/1/69/answer" | grep -q '"answer":{"kind":"integer","value":56}' || { echo "the times-table practice did not answer 56"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/times-explorer?width=3&height=4" | grep -q '"type":"times-explorer"' || { echo "the times explorer did not resolve"; exit 1; }
# specs/021: the package carries the lesson on multiplying negative numbers, its practice, and its pattern of products.
curl -fsS "http://127.0.0.1:$port/api/lessons/multiplying-negative-numbers" | grep -q '"id":"multiplying-negative-numbers"' || { echo "the negative-number multiplication lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.integer-operations.negative-times/1/661/answer" | grep -q '"answer":{"kind":"integer","value":42}' || { echo "the negative-number practice did not answer 42"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/signed-product?a=-2&b=-3" | grep -q '"x":6' || { echo "the pattern of products did not resolve"; exit 1; }
# specs/022: the package carries the lesson on different denominators, its practice, and its two bars.
curl -fsS "http://127.0.0.1:$port/api/lessons/unlike-fractions" | grep -q '"id":"unlike-fractions"' || { echo "the unlike-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.unlike-fractions.add/1/10/answer" | grep -q '"value":7,"denominator":12' || { echo "the unlike-fractions practice did not answer 7/12"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/unlike-fraction-sum?a=1&b=2&c=1&d=3" | grep -q '"x":"5/6"' || { echo "the two bars did not resolve"; exit 1; }
# specs/023: the package carries the lesson on equations with negative numbers, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/signed-equations" | grep -q '"id":"signed-equations"' || { echo "the signed-equations lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.linear-equations.two-steps/1/1333/answer" | grep -q '"value":-5' || { echo "the equation practice did not answer -5"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/signed-equation?a=2&b=-11&c=-5" | grep -q '"x":-3' || { echo "the working did not resolve"; exit 1; }
# specs/024: the package carries the lesson on the order of operations, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/order-of-operations" | grep -q '"id":"order-of-operations"' || { echo "the order-of-operations lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.order-of-operations.plus-times/1/1630/answer" | grep -q '"value":17' || { echo "the order practice did not answer 17"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/brackets-times?a=3&b=4&c=2" | grep -q '"x":14' || { echo "the order working did not resolve"; exit 1; }

# specs/025: the package carries the lesson on common factors and multiples, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/factors-and-multiples" | grep -q '"id":"factors-and-multiples"' || { echo "the factors-and-multiples lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.factors-and-multiples.common-multiple/1/208/answer" | grep -q '"value":18' || { echo "the common multiple practice did not answer 18"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/common-factor?a=12&b=18" | grep -q '"x":6' || { echo "the common factor working did not resolve"; exit 1; }

# specs/026: the package carries the lesson on rounding, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/rounding" | grep -q '"id":"rounding"' || { echo "the rounding lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.rounding.round-to-hundred/1/343/answer" | grep -q '"value":700' || { echo "the rounding practice did not answer 700"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/round?a=347&b=10" | grep -q '"x":350' || { echo "the rounding working did not resolve"; exit 1; }

# specs/027: the package carries the lesson on place value, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/place-value" | grep -q '"id":"place-value"' || { echo "the place-value lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.place-value.place-four-digit/1/5214/answer" | grep -q '"value":60' || { echo "the place value practice did not answer 60"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/place-value?a=347&b=10" | grep -q '"x":40' || { echo "the place value working did not resolve"; exit 1; }

# specs/028: the package carries the lesson on units of length, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/length-units" | grep -q '"id":"length-units"' || { echo "the length-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.length-units.length-both-ways/1/603/answer" | grep -q '"value":7000' || { echo "the length practice did not answer 7000"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/length-unit?a=3&b=1000&c=10" | grep -q '"x":300' || { echo "the length working did not resolve"; exit 1; }

# specs/029: the package carries the lesson on units of time, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/time-units" | grep -q '"id":"time-units"' || { echo "the time-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.time-units.time-both-ways/1/514/answer" | grep -q '"value":96' || { echo "the time practice did not answer 96"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/time-unit?a=3&b=3600&c=60" | grep -q '"x":180' || { echo "the time working did not resolve"; exit 1; }

# specs/030: the package carries the lesson on units of volume, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/volume-units" | grep -q '"id":"volume-units"' || { echo "the volume-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.volume-units.volume-both-ways/1/1257/answer" | grep -q '"value":600' || { echo "the volume practice did not answer 600"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/volume-unit?a=2&b=1000&c=100" | grep -q '"x":20' || { echo "the volume working did not resolve"; exit 1; }

# specs/031: the package carries the lesson on units of mass, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/mass-units" | grep -q '"id":"mass-units"' || { echo "the mass-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.mass-units.mass-both-ways/1/261/answer" | grep -q '"value":5000' || { echo "the mass practice did not answer 5000"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/mass-unit?a=3&b=1000&c=100" | grep -q '"x":30' || { echo "the mass working did not resolve"; exit 1; }

# specs/032: the package carries the lesson on angles, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/angles" | grep -q '"id":"angles"' || { echo "the angles lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.angles.angle-all/1/2753/answer" | grep -q '"value":125' || { echo "the angle practice did not answer 125"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/missing-angle?a=60&b=70&c=1" | grep -q '"x":50' || { echo "the angle working did not resolve"; exit 1; }
# specs/033: the package carries the lesson on the mean, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/mean" | grep -q '"id":"mean"' || { echo "the mean lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.mean.mean-large/1/377/answer" | grep -q '"value":60' || { echo "the mean practice did not answer 60"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/mean?a=2&b=3&c=10" | grep -q '"x":5' || { echo "the mean working did not resolve"; exit 1; }
# specs/034: the package carries the lesson on the volume of a box, its practice, and its working.
curl -fsS "http://127.0.0.1:$port/api/lessons/cuboid-volume" | grep -q '"id":"cuboid-volume"' || { echo "the box volume lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.cuboid-volume.cuboid-large/1/756/answer" | grep -q '"value":70' || { echo "the box volume practice did not answer 70"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/cuboid-volume?a=5&b=2&c=3" | grep -q '"x":30' || { echo "the box volume working did not resolve"; exit 1; }

# specs/035: and the lesson on the surface area of a box.
curl -fsS "http://127.0.0.1:$port/api/lessons/cuboid-surface-area" | grep -q '"id":"cuboid-surface-area"' || { echo "the box surface lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.cuboid-surface-area.surface-large/1/690/answer" | grep -q '"value":172' || { echo "the box surface practice did not answer 172"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/cuboid-surface?a=5&b=2&c=3" | grep -q '"x":62' || { echo "the box surface working did not resolve"; exit 1; }
echo "published service resolved content outside the checkout: ok"

# specs/036: and the lesson on the area of a triangle.
curl -fsS "http://127.0.0.1:$port/api/lessons/triangle-area" | grep -q '"id":"triangle-area"' || { echo "the triangle lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.triangle-area.triangle-large/1/14/answer" | grep -q '"value":54' || { echo "the triangle practice did not answer 54"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/triangle-area?a=6&b=4" | grep -q '"x":12' || { echo "the triangle working did not resolve"; exit 1; }

# specs/037: and the lesson on going through one.
curl -fsS "http://127.0.0.1:$port/api/lessons/unit-rate" | grep -q '"id":"unit-rate"' || { echo "the unit rate lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.unit-rate.rate-large/1/1207/answer" | grep -q '"value":75' || { echo "the unit rate practice did not answer 75"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/unit-rate?a=3&b=12&c=5" | grep -q '"x":20' || { echo "the unit rate working did not resolve"; exit 1; }

# specs/038: and the lesson on sharing in a ratio.
curl -fsS "http://127.0.0.1:$port/api/lessons/ratio" | grep -q '"id":"ratio"' || { echo "the ratio lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.ratio.ratio-large/1/583/answer" | grep -q '"value":100' || { echo "the ratio practice did not answer 100"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/ratio-share?a=2&b=3&c=30" | grep -q '"x":12' || { echo "the ratio working did not resolve"; exit 1; }

# specs/039: and the lesson on a price cut by a percent.
curl -fsS "http://127.0.0.1:$port/api/lessons/discount" | grep -q '"id":"discount"' || { echo "the discount lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.discount.discount-large/1/213/answer" | grep -q '"value":630' || { echo "the discount practice did not answer 630"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/discount?a=400&b=25" | grep -q '"x":300' || { echo "the discount working did not resolve"; exit 1; }

# specs/044: and the lesson on a price raised by a percent.
curl -fsS "http://127.0.0.1:$port/api/lessons/markup" | grep -q '"id":"markup"' || { echo "the markup lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.markup.markup-large/1/442/answer" | grep -q '"value":910' || { echo "the markup practice did not answer 910"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/markup?a=400&b=25" | grep -q '"x":500' || { echo "the markup working did not resolve"; exit 1; }

# specs/045: and the lesson on finding the percentage.
curl -fsS "http://127.0.0.1:$port/api/lessons/find-the-percent" | grep -q '"id":"find-the-percent"' || { echo "the find-the-percent lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.find-the-percent.find-percent-large/1/634/answer" | grep -q '"value":55' || { echo "the find-the-percent practice did not answer 55"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/find-percent?a=15&b=60" | grep -q '"x":25' || { echo "the find-the-percent working did not resolve"; exit 1; }

# specs/046: and the lesson on the whole from a percent.
curl -fsS "http://127.0.0.1:$port/api/lessons/whole-from-percent" | grep -q '"id":"whole-from-percent"' || { echo "the whole-from-percent lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.whole-from-percent.whole-from-percent-large/1/556/answer" | grep -q '"value":110' || { echo "the whole-from-percent practice did not answer 110"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/percent-whole?a=12&b=30" | grep -q '"x":40' || { echo "the whole-from-percent working did not resolve"; exit 1; }

# specs/047: and the lesson on the percentage a price is cut by.
curl -fsS "http://127.0.0.1:$port/api/lessons/cut-percent" | grep -q '"id":"cut-percent"' || { echo "the cut-percent lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.cut-percent.cut-percent-large/1/448/answer" | grep -q '"value":35' || { echo "the cut-percent practice did not answer 35"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/cut-percent?a=400&b=300" | grep -q '"x":25' || { echo "the cut-percent working did not resolve"; exit 1; }

# specs/048: and the lesson on the percentage a price is raised by.
curl -fsS "http://127.0.0.1:$port/api/lessons/rise-percent" | grep -q '"id":"rise-percent"' || { echo "the rise-percent lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.rise-percent.rise-percent-large/1/5/answer" | grep -q '"value":80' || { echo "the rise-percent practice did not answer 80"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/rise-percent?a=400&b=500" | grep -q '"x":25' || { echo "the rise-percent working did not resolve"; exit 1; }
# specs/049: and the lesson on the area of a parallelogram.
curl -fsS "http://127.0.0.1:$port/api/lessons/parallelogram-area" | grep -q '"id":"parallelogram-area"' || { echo "the parallelogram-area lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.parallelogram-area.parallelogram-large/1/37/answer" | grep -q '"value":60' || { echo "the parallelogram-area practice did not answer 60"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/parallelogram-area?a=6&b=4" | grep -q '"x":24' || { echo "the parallelogram-area working did not resolve"; exit 1; }
# specs/050: and the lesson on the area of a trapezoid.
curl -fsS "http://127.0.0.1:$port/api/lessons/trapezoid-area" | grep -q '"id":"trapezoid-area"' || { echo "the trapezoid-area lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.trapezoid-area.trapezoid-large/1/696/answer" | grep -q '"value":51' || { echo "the trapezoid-area practice did not answer 51"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/trapezoid-area?a=6&b=2&c=4" | grep -q '"x":16' || { echo "the trapezoid-area working did not resolve"; exit 1; }
# specs/051: and the lesson on putting numbers in expressions.
curl -fsS "http://127.0.0.1:$port/api/lessons/substitution" | grep -q '"id":"substitution"' || { echo "the substitution lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.substitution.substitute-large/1/3186/answer" | grep -q '"value":130' || { echo "the substitution answer did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/substitution?a=3&b=2&c=4" | grep -q '"x":14' || { echo "the substitution working did not resolve"; exit 1; }

# specs/052: and the lesson on speed and distance.
curl -fsS "http://127.0.0.1:$port/api/lessons/distance" | grep -q '"id":"distance"' || { echo "the distance lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.speed-distance.distance-large/1/116/answer" | grep -q '"value":440' || { echo "the distance answer did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/distance?a=60&b=3" | grep -q '"x":180' || { echo "the distance working did not resolve"; exit 1; }
# specs/053: and the lesson on the slope of a line through two points.
curl -fsS "http://127.0.0.1:$port/api/lessons/slope" | grep -q '"id":"slope"' || { echo "the slope lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/functions.slope.slope-large/1/508/answer" | grep -q '"value":-2' || { echo "the slope answer did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/slope?a=1&b=3&c=4&d=9" | grep -q '"x":2' || { echo "the slope working did not resolve"; exit 1; }
# specs/054: and the lesson on the range.
curl -fsS "http://127.0.0.1:$port/api/lessons/range" | grep -q '"id":"range"' || { echo "the range lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.range.range-large/1/4/answer" | grep -q '"value":12' || { echo "the range answer did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/range?a=3&b=8&c=5&d=10" | grep -q '"x":7' || { echo "the range working did not resolve"; exit 1; }
# specs/055: and the lesson on the y-intercept.
curl -fsS "http://127.0.0.1:$port/api/lessons/intercept" | grep -q '"id":"intercept"' || { echo "the intercept lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/functions.intercept.intercept-large/1/2/answer" | grep -q '"value":10' || { echo "the intercept answer did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/intercept?a=2&b=6&c=5&d=9" | grep -q '"x":4' || { echo "the intercept working did not resolve"; exit 1; }

# specs/040: and the lesson on a side from the perimeter.
curl -fsS "http://127.0.0.1:$port/api/lessons/perimeter-side" | grep -q '"id":"perimeter-side"' || { echo "the perimeter-side lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.perimeter-side.perimeter-side-large/1/1470/answer" | grep -q '"value":16' || { echo "the perimeter-side practice did not answer 16"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/perimeter-side?a=30&b=6" | grep -q '"x":9' || { echo "the perimeter-side working did not resolve"; exit 1; }

# specs/041: and the lesson on a side from the area.
curl -fsS "http://127.0.0.1:$port/api/lessons/area-side" | grep -q '"id":"area-side"' || { echo "the area-side lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.area-side.area-side-large/1/29/answer" | grep -q '"value":12' || { echo "the area-side practice did not answer 12"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/area-side?a=24&b=6" | grep -q '"x":4' || { echo "the area-side working did not resolve"; exit 1; }

# specs/042: and the lesson on the height of a box from its volume.
curl -fsS "http://127.0.0.1:$port/api/lessons/box-height" | grep -q '"id":"box-height"' || { echo "the box-height lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.box-height.box-height-large/1/141/answer" | grep -q '"value":8' || { echo "the box-height practice did not answer 8"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/box-height?a=60&b=5&c=3" | grep -q '"x":4' || { echo "the box-height working did not resolve"; exit 1; }

# specs/043: and the lesson on the missing number from the mean.
curl -fsS "http://127.0.0.1:$port/api/lessons/mean-missing" | grep -q '"id":"mean-missing"' || { echo "the mean-missing lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.mean-missing.mean-missing-large/1/1081/answer" | grep -q '"value":65' || { echo "the mean-missing practice did not answer 65"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/mean-missing?a=6&b=3&c=5" | grep -q '"x":10' || { echo "the mean-missing working did not resolve"; exit 1; }

# specs/056: and the lesson on the median.
curl -fsS "http://127.0.0.1:$port/api/lessons/median" | grep -q '"id":"median"' || { echo "the median lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.median.median-large/1/3/answer" | grep -q '"value":-2' || { echo "the median practice did not answer -2"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/median?a=9&b=2&c=5&d=10" | grep -q '"x":7' || { echo "the median working did not resolve"; exit 1; }

# specs/057: and the lesson on probability.
curl -fsS "http://127.0.0.1:$port/api/lessons/probability" | grep -q '"id":"probability"' || { echo "the probability lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.probability.probability-large/1/4/answer" | grep -q '"value":5,"denominator":20' || { echo "the probability practice did not answer 5/20"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/probability?a=6&b=4" | grep -q '"lowest":"3/5"' || { echo "the probability working did not resolve"; exit 1; }

# specs/058: and the lesson on number sequences.
curl -fsS "http://127.0.0.1:$port/api/lessons/number-sequences" | grep -q '"id":"number-sequences"' || { echo "the number-sequences lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/functions.number-sequences.sequence-large/1/6/answer" | grep -q '"value":65' || { echo "the sequence practice did not answer 65"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/sequence?a=4&b=7&c=10&d=8" | grep -q '"x":25' || { echo "the sequence working did not resolve"; exit 1; }

# specs/059: and the lesson on multiplying fractions.
curl -fsS "http://127.0.0.1:$port/api/lessons/multiplying-fractions" | grep -q '"id":"multiplying-fractions"' || { echo "the multiplying-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.multiplying-fractions.fraction-product-large/1/2/answer" | grep -q '"value":12,"denominator":35' || { echo "the fraction product practice did not answer 12/35"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-product?a=3&b=4&c=2&d=3" | grep -q '"lowest":"1/2"' || { echo "the fraction product working did not resolve"; exit 1; }

# specs/060: and the lesson on dividing fractions.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-fractions" | grep -q '"id":"dividing-fractions"' || { echo "the dividing-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-fractions.fraction-quotient-large/1/35/answer" | grep -q '"value":20,"denominator":9' || { echo "the fraction quotient practice did not answer 20/9"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-quotient?a=6&b=7&c=4&d=7" | grep -q '"lowest":"3/2"' || { echo "the fraction quotient working did not resolve"; exit 1; }

# specs/061: and the lesson on adding decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/adding-decimals" | grep -q '"id":"adding-decimals"' || { echo "the adding-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.adding-decimals.decimal-sum-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the decimal sum practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-sum?a=80&b=60" | grep -q '"x":"1.4"' || { echo "the decimal sum working did not resolve"; exit 1; }

# specs/062: and the lesson on subtracting decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/subtracting-decimals" | grep -q '"id":"subtracting-decimals"' || { echo "the subtracting-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.subtracting-decimals.decimal-difference-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the decimal difference practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-difference?a=130&b=60" | grep -q '"x":"0.7"' || { echo "the decimal difference working did not resolve"; exit 1; }

# specs/063: and the lesson on multiplying decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/multiplying-decimals" | grep -q '"id":"multiplying-decimals"' || { echo "the multiplying-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.multiplying-decimals.decimal-product-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the decimal product practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-product?a=30&b=60" | grep -q '"x":"0.18"' || { echo "the decimal product working did not resolve"; exit 1; }

# specs/064: and the lesson on dividing decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-decimals" | grep -q '"id":"dividing-decimals"' || { echo "the dividing-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-decimals.decimal-quotient-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the decimal quotient practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-quotient?a=240&b=400" | grep -q '"x":"0.6"' || { echo "the decimal quotient working did not resolve"; exit 1; }

# specs/065: and the lesson on fractions as decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/fractions-as-decimals" | grep -q '"id":"fractions-as-decimals"' || { echo "the fractions-as-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.fractions-as-decimals.fraction-decimal-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the fraction as a decimal practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-decimal?a=3&b=4" | grep -q '"x":"0.75"' || { echo "the fraction as a decimal working did not resolve"; exit 1; }

# specs/066: and the lesson on decimals as fractions.
curl -fsS "http://127.0.0.1:$port/api/lessons/decimals-as-fractions" | grep -q '"id":"decimals-as-fractions"' || { echo "the decimals-as-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.decimals-as-fractions.decimal-fraction-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the decimal as a fraction practice did not answer with a fraction"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-fraction?a=35&b=100" | grep -q '"lowest":"7/20"' || { echo "the decimal as a fraction working did not resolve"; exit 1; }

# specs/067: and the lesson on decimals times 10 and 100.
curl -fsS "http://127.0.0.1:$port/api/lessons/decimals-times-ten" | grep -q '"id":"decimals-times-ten"' || { echo "the decimals-times-ten lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.decimals-times-ten.decimal-shift-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the decimal times 10 practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-shift?a=135&b=1000" | grep -q '"x":"13.5"' || { echo "the decimal times 10 working did not resolve"; exit 1; }

# specs/068: and the lesson on dividing by 10 and 100.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-by-ten" | grep -q '"id":"dividing-by-ten"' || { echo "the dividing-by-ten lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-by-ten.place-quotient-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the dividing by 10 practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/place-quotient?a=800&b=10000" | grep -q '"x":"0.08"' || { echo "the dividing by 100 working did not resolve"; exit 1; }

# specs/069: and the lesson on rounding decimals.
curl -fsS "http://127.0.0.1:$port/api/lessons/rounding-decimals" | grep -q '"id":"rounding-decimals"' || { echo "the rounding-decimals lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.rounding-decimals.decimal-round-medium/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the rounding decimals practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/decimal-round?a=296&b=10" | grep -q '"x":"3.0"' || { echo "the rounding decimals working did not resolve"; exit 1; }

# specs/070: and the lesson on mixed numbers as fractions.
curl -fsS "http://127.0.0.1:$port/api/lessons/mixed-numbers-as-fractions" | grep -q '"id":"mixed-numbers-as-fractions"' || { echo "the mixed-numbers-as-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.mixed-numbers-as-fractions.mixed-fraction-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the mixed number practice did not answer with a fraction"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/mixed-fraction?a=2&b=3&c=4" | grep -q '"x":"11/4"' || { echo "the mixed number working did not resolve"; exit 1; }

# specs/071: and the lesson on fractions as mixed numbers, whose answers are mixed numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/fractions-as-mixed-numbers" | grep -q '"id":"fractions-as-mixed-numbers"' || { echo "the fractions-as-mixed-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.fractions-as-mixed-numbers.fraction-mixed-small/1/1/answer" | grep -q '"kind":"mixed"' || { echo "the improper fraction practice did not answer with a mixed number"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-mixed?a=11&b=4" | grep -q '"taken":8' || { echo "the improper fraction working did not resolve"; exit 1; }

# specs/072: and the lesson on simplifying fractions.
curl -fsS "http://127.0.0.1:$port/api/lessons/simplifying-fractions" | grep -q '"id":"simplifying-fractions"' || { echo "the simplifying-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.simplifying-fractions.simplify-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the simplifying practice did not answer with a fraction"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/simplify-fraction?a=8&b=12" | grep -q '"x":"2/3"' || { echo "the simplifying working did not resolve"; exit 1; }

# specs/073: and the lesson on multiplying a fraction by a whole number.
curl -fsS "http://127.0.0.1:$port/api/lessons/fractions-times-whole-numbers" | grep -q '"id":"fractions-times-whole-numbers"' || { echo "the fractions-times-whole-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.fractions-times-whole-numbers.fraction-times-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the fraction times practice did not answer with a fraction"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-times?a=3&b=2&c=5" | grep -q '"x":"6/5"' || { echo "the fraction times working did not resolve"; exit 1; }

# specs/074: and the lesson on dividing a fraction by a whole number.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-fractions-by-whole-numbers" | grep -q '"id":"dividing-fractions-by-whole-numbers"' || { echo "the dividing-fractions-by-whole-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-fractions-by-whole-numbers.fraction-share-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the fraction share practice did not answer with a fraction"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/fraction-share?a=3&b=4&c=2" | grep -q '"x":"3/8"' || { echo "the fraction share working did not resolve"; exit 1; }

# specs/075: and the lesson on dividing a whole number by a fraction.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-whole-numbers-by-fractions" | grep -q '"id":"dividing-whole-numbers-by-fractions"' || { echo "the dividing-whole-numbers-by-fractions lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-small/1/1/answer" | grep -q '"kind":"fraction"' || { echo "the whole by fraction practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/whole-by-fraction?a=2&b=3&c=4" | grep -q '"x":"8/3"' || { echo "the whole by fraction working did not resolve"; exit 1; }

# specs/076: and the lesson on the circumference of a circle.
curl -fsS "http://127.0.0.1:$port/api/lessons/circle-circumference" | grep -q '"id":"circle-circumference"' || { echo "the circle-circumference lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.circle-circumference.circle-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the circle practice did not answer with a decimal"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/circle-circumference?a=3&b=2" | grep -q '"x":"18.84"' || { echo "the circle working did not resolve"; exit 1; }

# specs/077: and the lesson on the area of a circle.
curl -fsS "http://127.0.0.1:$port/api/lessons/circle-area" | grep -q '"id":"circle-area"' || { echo "the circle-area lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.circle-area.circle-area-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the circle-area practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/circle-area?a=8&b=1" | grep -q '"x":"50.24"' || { echo "the circle-area working did not resolve"; exit 1; }

# specs/078: and the lesson on the diameter or the radius of a circle from its circumference.
curl -fsS "http://127.0.0.1:$port/api/lessons/circle-diameter" | grep -q '"id":"circle-diameter"' || { echo "the circle-diameter lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.circle-diameter.circle-diameter-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the circle-diameter practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/circle-diameter?a=3140&b=1" | grep -q '"x":10' || { echo "the circle-diameter working did not resolve"; exit 1; }

# specs/079: and the lesson on the volume of a cylinder.
curl -fsS "http://127.0.0.1:$port/api/lessons/cylinder-volume" | grep -q '"id":"cylinder-volume"' || { echo "the cylinder-volume lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.cylinder-volume.cylinder-volume-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the cylinder-volume practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/cylinder-volume?a=4&b=5&c=2" | grep -q '"x":"251.2"' || { echo "the cylinder-volume working did not resolve"; exit 1; }

# specs/080: and the lesson on the time from a distance and a speed.
curl -fsS "http://127.0.0.1:$port/api/lessons/travel-time" | grep -q '"id":"travel-time"' || { echo "the travel-time lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.travel-time.travel-time-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the travel-time practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/travel-time?a=150&b=60" | grep -q '"x":"2.5"' || { echo "the travel-time working did not resolve"; exit 1; }

# specs/081: and the lesson on the speed from a distance and a time.
curl -fsS "http://127.0.0.1:$port/api/lessons/travel-speed" | grep -q '"id":"travel-speed"' || { echo "the travel-speed lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.travel-speed.travel-speed-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the travel-speed practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/travel-speed?a=150&b=5" | grep -q '"x":60' || { echo "the travel-speed working did not resolve"; exit 1; }

# specs/082: and the lesson on a length from the scale of a map or a drawing.
curl -fsS "http://127.0.0.1:$port/api/lessons/map-scale" | grep -q '"id":"map-scale"' || { echo "the map-scale lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.map-scale.map-scale-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the map-scale practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/map-scale?a=3&b=50000&c=1" | grep -q '"x":"1.5"' || { echo "the map-scale working did not resolve"; exit 1; }

# specs/083: and the lesson on the interest on an amount.
curl -fsS "http://127.0.0.1:$port/api/lessons/simple-interest" | grep -q '"id":"simple-interest"' || { echo "the simple-interest lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.simple-interest.simple-interest-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the simple-interest practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/simple-interest?a=2000&b=4&c=36" | grep -q '"x":240' || { echo "the simple-interest working did not resolve"; exit 1; }

# specs/084: and the lesson on the number of combinations.
curl -fsS "http://127.0.0.1:$port/api/lessons/counting-combinations" | grep -q '"id":"counting-combinations"' || { echo "the counting-combinations lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.counting-combinations.combinations-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the counting-combinations practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/combinations?a=4&b=3&c=2" | grep -q '"x":24' || { echo "the counting-combinations working did not resolve"; exit 1; }

# specs/085: and the lesson on the exponent when powers are multiplied or divided.
curl -fsS "http://127.0.0.1:$port/api/lessons/power-rules" | grep -q '"id":"power-rules"' || { echo "the power-rules lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.power-rules.power-rule-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the power-rules practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/power-rule?a=2&b=3&c=4" | grep -q '"x":7' || { echo "the power-rules working did not resolve"; exit 1; }

# specs/086: and the lesson on a number in standard form.
curl -fsS "http://127.0.0.1:$port/api/lessons/standard-form" | grep -q '"id":"standard-form"' || { echo "the standard-form lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.standard-form.standard-form-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the standard-form practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/standard-form?a=45&b=3&c=1" | grep -q '"x":4500' || { echo "the standard-form working did not resolve"; exit 1; }

# specs/087: and the lesson on the number before x when like terms are collected.
curl -fsS "http://127.0.0.1:$port/api/lessons/like-terms" | grep -q '"id":"like-terms"' || { echo "the like-terms lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.like-terms.like-terms-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the like-terms practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/like-terms?a=3&b=4&c=5" | grep -q '"x":8' || { echo "the like-terms working did not resolve"; exit 1; }

# specs/088: and the lesson on the number without x when brackets are expanded.
curl -fsS "http://127.0.0.1:$port/api/lessons/expanding-brackets" | grep -q '"id":"expanding-brackets"' || { echo "the expanding-brackets lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.expanding-brackets.expand-brackets-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the expanding-brackets practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/expand-brackets?a=3&b=1&c=4" | grep -q '"x":12' || { echo "the expanding-brackets working did not resolve"; exit 1; }

# specs/089: and the lesson on the largest number that can be taken outside brackets.
curl -fsS "http://127.0.0.1:$port/api/lessons/factorizing" | grep -q '"id":"factorizing"' || { echo "the factorizing lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.factorizing.factor-out-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the factorizing practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/factor-out?a=12&b=18" | grep -q '"x":6' || { echo "the factorizing working did not resolve"; exit 1; }

# specs/090: and the lesson on the growth factor of a change in percent.
curl -fsS "http://127.0.0.1:$port/api/lessons/growth-factors" | grep -q '"id":"growth-factors"' || { echo "the growth-factors lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.growth-factors.growth-factor-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the growth-factors practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/growth-factor?a=25&b=1" | grep -q '"x":"1.25"' || { echo "the growth-factors working did not resolve"; exit 1; }

# specs/091: and the lesson on an amount after several years of growth.
curl -fsS "http://127.0.0.1:$port/api/lessons/repeated-growth" | grep -q '"id":"repeated-growth"' || { echo "the repeated-growth lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.repeated-growth.repeated-growth-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the repeated-growth practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/repeated-growth?a=2000&b=5&c=2" | grep -q '"x":2205' || { echo "the repeated-growth working did not resolve"; exit 1; }

# specs/092: and the lesson on x in two equations with two unknowns.
curl -fsS "http://127.0.0.1:$port/api/lessons/equation-pairs" | grep -q '"id":"equation-pairs"' || { echo "the equation-pairs lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/algebra.equation-pairs.equation-pair-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the equation-pairs practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/equation-pair?a=2&b=-3&c=11&d=4" | grep -q '"x":3' || { echo "the equation-pairs working did not resolve"; exit 1; }

# specs/093: and the lesson on subtraction within 20.
curl -fsS "http://127.0.0.1:$port/api/lessons/subtraction-within-20" | grep -q '"id":"subtraction-within-20"' || { echo "the subtraction-within-20 lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.subtraction-within-20.take-away-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the subtraction-within-20 practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/take-away?a=13&b=5" | grep -q '"x":8' || { echo "the subtraction-within-20 working did not resolve"; exit 1; }

# specs/094: and the lesson on adding two-digit numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/adding-two-digit-numbers" | grep -q '"id":"adding-two-digit-numbers"' || { echo "the adding-two-digit-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.adding-two-digit-numbers.two-digit-sum-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the adding-two-digit-numbers practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/two-digit-sum?a=38&b=45" | grep -q '"x":83' || { echo "the adding-two-digit-numbers working did not resolve"; exit 1; }

# specs/095: and the lesson on subtracting two-digit numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/subtracting-two-digit-numbers" | grep -q '"id":"subtracting-two-digit-numbers"' || { echo "the subtracting-two-digit-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.subtracting-two-digit-numbers.two-digit-difference-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the subtracting-two-digit-numbers practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/two-digit-difference?a=52&b=28" | grep -q '"x":24' || { echo "the subtracting-two-digit-numbers working did not resolve"; exit 1; }

# specs/096: and the lesson on multiplying two-digit numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/multiplying-two-digit-numbers" | grep -q '"id":"multiplying-two-digit-numbers"' || { echo "the multiplying-two-digit-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.multiplying-two-digit-numbers.two-digit-product-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the multiplying-two-digit-numbers practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/two-digit-product?a=23&b=4" | grep -q '"x":92' || { echo "the multiplying-two-digit-numbers working did not resolve"; exit 1; }

# specs/097: and the lesson on division with a remainder.
curl -fsS "http://127.0.0.1:$port/api/lessons/division-with-remainder" | grep -q '"id":"division-with-remainder"' || { echo "the division-with-remainder lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.division-with-remainder.division-remainder-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the division-with-remainder practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/division-remainder?a=17&b=5" | grep -q '"x":2' || { echo "the division-with-remainder working did not resolve"; exit 1; }

# specs/098: and the lesson on dividing larger numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/dividing-larger-numbers" | grep -q '"id":"dividing-larger-numbers"' || { echo "the dividing-larger-numbers lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.dividing-larger-numbers.two-digit-quotient-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the dividing-larger-numbers practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/two-digit-quotient?a=84&b=6" | grep -q '"x":14' || { echo "the dividing-larger-numbers working did not resolve"; exit 1; }

# specs/099: and the lesson on sides of similar triangles.
curl -fsS "http://127.0.0.1:$port/api/lessons/similar-triangles" | grep -q '"id":"similar-triangles"' || { echo "the similar-triangles lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.similar-triangles.similar-triangles-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the similar-triangles practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/similar-triangles?a=4&b=6&c=12" | grep -q '"x":18' || { echo "the similar-triangles working did not resolve"; exit 1; }

# specs/100: and the lesson on multiplying two two-digit numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/two-digit-times-two-digit" | grep -q '"id":"two-digit-times-two-digit"' || { echo "the two-digit-times-two-digit lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.two-digit-times-two-digit.long-product-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the two-digit-times-two-digit practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/long-product?a=23&b=14" | grep -q '"x":322' || { echo "the two-digit-times-two-digit working did not resolve"; exit 1; }

# specs/101: and the lesson on expected numbers.
curl -fsS "http://127.0.0.1:$port/api/lessons/expected-number" | grep -q '"id":"expected-number"' || { echo "the expected-number lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/statistics.expected-number.expected-count-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the expected-number practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/expected-count?a=3&b=2&c=50" | grep -q '"x":30' || { echo "the expected-number working did not resolve"; exit 1; }

# specs/102: and the lesson on the angles of a polygon.
curl -fsS "http://127.0.0.1:$port/api/lessons/polygon-angles" | grep -q '"id":"polygon-angles"' || { echo "the polygon-angles lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.polygon-angles.polygon-sum/1/1/answer" | grep -q '"kind":"integer"' || { echo "the polygon-angles practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/polygon-angles?a=6&b=1" | grep -q '"x":120' || { echo "the polygon-angles working did not resolve"; exit 1; }

# specs/103: and the lesson on a speed in another unit.
curl -fsS "http://127.0.0.1:$port/api/lessons/speed-units" | grep -q '"id":"speed-units"' || { echo "the speed-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/numbers.speed-units.speed-unit-small/1/1/answer" | grep -q '"kind":"decimal"' || { echo "the speed-units practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/speed-unit?a=90&b=2" | grep -q '"x":"25"' || { echo "the speed-units working did not resolve"; exit 1; }

# specs/104: and the lesson on where a line crosses the x-axis.
curl -fsS "http://127.0.0.1:$port/api/lessons/line-zero" | grep -q '"id":"line-zero"' || { echo "the line-zero lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/functions.line-zero.line-zero-small/1/1/answer" | grep -q '"kind":"integer"' || { echo "the line-zero practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/line-zero?a=2&b=-6" | grep -q '"x":3' || { echo "the line-zero working did not resolve"; exit 1; }

# specs/106: and the lesson on an area in another unit.
curl -fsS "http://127.0.0.1:$port/api/lessons/area-units" | grep -q '"id":"area-units"' || { echo "the area-units lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.area-units.area-to-smaller/1/1/answer" | grep -q '"kind":"integer"' || { echo "the area-units practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/area-unit?a=3&b=1000&c=10" | grep -q '"x":30000' || { echo "the area-units working did not resolve"; exit 1; }

# specs/107: and the lesson on the volume of a pyramid.
curl -fsS "http://127.0.0.1:$port/api/lessons/pyramid-volume" | grep -q '"id":"pyramid-volume"' || { echo "the pyramid-volume lesson did not resolve"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/instances/geometry.pyramid-volume.pyramid-square/1/1/answer" | grep -q '"kind":"integer"' || { echo "the pyramid-volume practice did not answer"; exit 1; }
curl -fsS "http://127.0.0.1:$port/api/visuals/pyramid-volume?a=6&b=4&c=9" | grep -q '"x":72' || { echo "the pyramid-volume working did not resolve"; exit 1; }
