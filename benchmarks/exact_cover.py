"""Compare CP-SAT covers for one sprite pose. Requires ortools and Pillow."""
import argparse
import json
import time
from pathlib import Path

from ortools.sat.python import cp_model
from PIL import Image


def cost(tiles):
    return sum((s // 8) ** 2 for x, y, s in tiles), len(tiles)


def validate(points, tiles, cap, blocks):
    covered = {(u, v) for x, y, size in tiles for u in range(x, x + size)
               for v in range(y, y + size)}
    if not points <= covered or sum(s == 8 for x, y, s in tiles) > cap or cost(tiles)[0] > blocks * 4:
        raise ValueError("Invalid cover")


def search(points, initial, cap, blocks, seconds, staged):
    start = time.perf_counter()
    deadline = start + seconds
    best = list(initial)
    validate(points, best, cap, blocks)
    lower = 0
    if not points:
        return [], 0, True
    rows = {}
    cols = {}
    for x, y in points:
        rows[y] = rows.get(y, 0) | 1 << x
        cols[x] = cols.get(x, 0) | 1 << y

    def phase(sizes, fixed=None):
        nonlocal best, lower
        model = cp_model.CpModel()
        coverage = {p: [] for p in points}
        tiles = []
        variables = []
        small = []
        large = []
        for size in sizes:
            bits = (1 << size) - 1
            for y in sorted(rows):
                if time.perf_counter() >= deadline:
                    return False
                for x in sorted(cols):
                    # Slide a placement to the minimum x and y of its covered
                    # pixels. Both edges of this representative touch the mask.
                    if not (rows[y] >> x & bits and cols[x] >> y & bits):
                        continue
                    var = model.new_bool_var("")
                    tiles.append((x, y, size))
                    variables.append(var)
                    (small if size == 8 else large).append(var)
                    for v in range(y, y + size):
                        row = rows.get(v, 0) >> x & bits
                        while row:
                            bit = row & -row
                            coverage[x + bit.bit_length() - 1, v].append(var)
                            row -= bit
        # A constraint implied by a neighbouring pixel's constraint can be
        # dropped. Keep one deterministic representative for equal clauses.
        signatures = {p: sum(1 << v.index for v in options) for p, options in coverage.items()}
        for (x, y), options in coverage.items():
            signature = signatures[x, y]
            implied = False
            for p in ((x-1,y), (x+1,y), (x,y-1), (x,y+1)):
                other = signatures.get(p)
                if other is not None and other & signature == other and (other != signature or p < (x,y)):
                    implied = True
                    break
            if not implied:
                model.add_bool_or(options)
        hint = set()
        for x, y, size in best:
            piece = 8 if sizes == (8,) else size
            for u in range(x, x + size, piece):
                for v in range(y, y + size, piece):
                    covered = [(i,j) for j in range(v,v+piece) for i in range(u,u+piece) if (i,j) in points]
                    if covered:
                        hint.add((min(i for i,j in covered), min(j for i,j in covered), piece))
        for tile, var in zip(tiles, variables):
            model.add_hint(var, int(tile in hint))
        units = cp_model.LinearExpr.sum(small) + 4 * cp_model.LinearExpr.sum(large)
        count = cp_model.LinearExpr.sum(variables)
        model.add(units <= min(cost(best)[0], 4 * blocks))
        if cap < len(small):
            model.add(cp_model.LinearExpr.sum(small) <= cap)
        factor = len(variables) + 1
        if fixed is not None:
            model.add(units == fixed)
            model.minimize(count)
        elif sizes == (8,):
            model.minimize(units)
        else:
            model.minimize(units * factor + count)

        solver = cp_model.CpSolver()
        solver.parameters.num_workers = 1
        left = deadline - time.perf_counter()
        if left <= 0:
            return False
        solver.parameters.max_time_in_seconds = left
        status = solver.solve(model)
        if status == cp_model.MODEL_INVALID:
            raise RuntimeError(solver.response_stats())
        if fixed is None:
            # Floor conservatively, including the mixed objective's tie-break.
            lower = max(lower, int(solver.best_objective_bound) // (1 if sizes == (8,) else factor))
        if status in (cp_model.OPTIMAL, cp_model.FEASIBLE):
            candidate = [tile for tile, var in zip(tiles, variables) if solver.value(var)]
            validate(points, candidate, cap, blocks)
            if cost(candidate) < cost(best):
                best = candidate
        return status == cp_model.OPTIMAL

    if staged:
        if cap < len(points):
            raise ValueError("Two-phase reduction requires an unrestricted small-tile budget")
        optimal = phase((8,)) and phase((8, 16), cost(best)[0])
    else:
        optimal = phase((8, 16))
    return best, lower, optimal


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("sheet", type=Path)
    parser.add_argument("pose", type=int)
    parser.add_argument("seed", type=Path, help="JSON array of [x, y, size] placements")
    parser.add_argument("--cap", type=int, default=2**31 - 1)
    parser.add_argument("--blocks", type=int, default=128)
    parser.add_argument("--seconds", type=float, default=1)
    parser.add_argument("--staged", action="store_true")
    args = parser.parse_args()
    with Image.open(args.sheet) as sheet:
        side = sheet.height
        alpha = sheet.convert("RGBA").crop((side * args.pose, 0, side * (args.pose + 1), side)).getchannel("A")
        points = {(x, y) for y in range(side) for x in range(side) if alpha.getpixel((x, y)) == 255}
    seed = json.loads(args.seed.read_text(encoding="utf-8-sig"))
    begin = time.perf_counter()
    result, lower, proven = search(points, seed, args.cap, args.blocks, args.seconds, args.staged)
    units, count = cost(result)
    print(args.pose, args.cap, args.seconds, "staged" if args.staged else "mixed",
          round(time.perf_counter() - begin, 3), units * 32, count, lower * 32, proven)
