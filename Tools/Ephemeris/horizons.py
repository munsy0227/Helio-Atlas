# SPDX-License-Identifier: GPL-3.0-only

"""Rebuild the Helio Atlas offline ephemeris from NASA/JPL Horizons.

The cache contains the unmodified vector responses, one file per request.
The independent heliocentric validation epochs cover boundaries and interiors.
"""

import argparse
import csv
import datetime as dt
import hashlib
import json
import math
import random
import re
import struct
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from typing import NamedTuple


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
OUTPUT = PROJECT / "Assets" / "StreamingAssets" / "Ephemeris"
API = "https://ssd.jpl.nasa.gov/api/horizons.api"
EPOCH = dt.datetime(2020, 1, 1)
JD = 2458849.5
DAYS = (dt.datetime(2036, 1, 1) - EPOCH).days
CHUNK = 18000
HEADER = struct.Struct("<8sII")
TRACK = struct.Struct("<4i")
STATE = struct.Struct("<6d")


class Body(NamedTuple):
    name: str
    command: str
    parent: int
    hours: int


# 1–13 and 31–32 are heliocentric. Satellites are sampled relative to
# their planet to retain the small displacement and short-period motion.
BODIES = (
    Body("Sun", "10", 0, 0),
    Body("Mercury", "199", 0, 24),
    Body("Venus", "299", 0, 24),
    Body("Earth", "399", 0, 24),
    Body("Mars", "499", 0, 24),
    Body("Jupiter", "599", 0, 6),
    Body("Saturn", "699", 0, 6),
    Body("Uranus", "799", 0, 6),
    Body("Neptune", "899", 0, 6),
    Body("Pluto", "999", 0, 12),
    Body("Ceres", "1;", 0, 24),
    Body("Eris", "136199;", 0, 48),
    Body("Haumea", "136108;", 0, 48),
    Body("Makemake", "136472;", 0, 48),
    Body("Moon", "301", 3, 24),
    Body("Phobos", "401", 4, 1),
    Body("Deimos", "402", 4, 3),
    Body("Io", "501", 5, 4),
    Body("Europa", "502", 5, 4),
    Body("Ganymede", "503", 5, 6),
    Body("Callisto", "504", 5, 6),
    Body("Titan", "606", 6, 12),
    Body("Enceladus", "602", 6, 3),
    Body("Rhea", "605", 6, 8),
    Body("Miranda", "705", 7, 3),
    Body("Ariel", "701", 7, 6),
    Body("Umbriel", "702", 7, 8),
    Body("Titania", "703", 7, 8),
    Body("Oberon", "704", 7, 8),
    Body("Triton", "801", 8, 12),
    Body("Charon", "901", 9, 12),
    Body("Halley", "DES=1P;CAP;NOFRAG;", 0, 24),
    Body("Churyumov", "DES=67P;CAP;NOFRAG;", 0, 12),
)


def request(cache, body, parent, params):
    common = {
        "format": "text",
        "COMMAND": f"'{body.command}'",
        "CENTER": f"'500@{BODIES[parent].command}'",
        "EPHEM_TYPE": "VECTORS",
        "TIME_TYPE": "UT",
        "REF_PLANE": "ECLIPTIC",
        "REF_SYSTEM": "ICRF",
        "OUT_UNITS": "KM-S",
        "VEC_CORR": "NONE",
        "VEC_TABLE": "2",
        "CSV_FORMAT": "YES",
        "OBJ_DATA": "NO",
    }
    query = urllib.parse.urlencode(common | params,
                                   quote_via=urllib.parse.quote)
    url = f"{API}?{query}"
    digest = hashlib.sha256(query.encode()).hexdigest()[:16]
    dest = cache / f"{body.name}-{digest}.txt"
    if not dest.exists():
        print(f"Requesting {dest.name}", flush=True)
        for attempt in range(4):
            try:
                # Keep a single outstanding connection and space out requests.
                time.sleep(1 + 3 * attempt)
                with urllib.request.urlopen(url, timeout=150) as response:
                    raw = response.read()
                if b"$$EOE" not in raw:
                    raise ValueError(raw[:1000].decode(errors="replace"))
                dest.write_bytes(raw)
                break
            except (urllib.error.URLError, TimeoutError) as exc:
                print(type(exc).__name__, str(exc)[:100], flush=True)
                if attempt == 3:
                    raise
    return dest.read_text(encoding="utf-8")


def parse(raw, body, parent):
    header, data = raw.split("$$SOE", 1)
    target = re.search(r"Target body name: *(.+)", header).group(1).strip()
    center = re.search(r"Center body name: *(.+)", header).group(1).strip()
    if body.name not in target or BODIES[parent].name not in center:
        raise ValueError(f"Wrong origin or target: {target}, {center}")
    for expected in ("KM-S", "GEOMETRIC", "Ecliptic of J2000.0", "JDUT"):
        if expected not in header:
            raise ValueError(f"Missing {expected} in Horizons response")
    rows = []
    for line in data.split("$$EOE")[0].strip().splitlines():
        fields = line.split(",")
        day = float(fields[0]) - JD
        state = tuple(map(float, fields[2:8]))
        if len(state) != 6 or not all(map(math.isfinite, (day, *state))):
            raise ValueError(f"Invalid state at {day}")
        rows.append((day, state))
    return target, center, rows


def calendar(hours):
    return (EPOCH + dt.timedelta(hours=hours)).strftime("'%Y-%m-%d %H:%M'")


def sample(cache, index):
    body = BODIES[index]
    count = DAYS * 24 // body.hours + 5
    result = bytearray(TRACK.pack(index, body.parent, body.hours, count))
    sources = set()
    # Pad by two samples at each end for six-node Hermite interpolation.
    for first in range(-2, count - 2, CHUNK):
        last = min(first + CHUNK - 1, count - 3)
        params = {
            "START_TIME": calendar(first * body.hours),
            "STOP_TIME": calendar(last * body.hours),
            "STEP_SIZE": f"'{body.hours} h'",
        }
        raw = request(cache, body, body.parent, params)
        target, center, rows = parse(raw, body, body.parent)
        sources.add((target, center))
        if len(rows) != last - first + 1:
            raise ValueError(f"{body.name}: {len(rows)} rows, {first}..{last}")
        for n, (day, state) in enumerate(rows, first):
            if abs(day - n * body.hours / 24) > 2e-9:
                raise ValueError(f"{body.name}: time {day} at index {n}")
            result.extend(STATE.pack(*state))
    if len(sources) != 1:
        raise ValueError(f"Inconsistent Horizons solutions: {sources}")
    target, center = sources.pop()
    return result, {
        "id": index, "target": target, "center": center, "hours": body.hours,
        "knots": count,
    }


def validate_epochs(cache, index):
    body = BODIES[index]
    rng = random.Random(20261216 + index)
    # Include events, endpoints and epochs close to the first and last knot.
    times = [0.0, 0.0001, DAYS - 0.0001, float(DAYS)]
    for event in ("2022-11-08T10:59", "2024-04-08T18:17", "2026-08-12T17:46"):
        times.append((dt.datetime.fromisoformat(event) - EPOCH).total_seconds()
                     / 86400)
    times += [rng.random() * DAYS for _ in range(17)]
    times = sorted(times)
    query = ",".join(f"'{d + JD:.9f}'" for d in times)
    raw = request(cache, body, 0, {"TLIST": query, "TLIST_TYPE": "JD"})
    _, _, rows = parse(raw, body, 0)
    for day, (actual_day, state) in zip(times, rows, strict=True):
        if abs(day - actual_day) > 2e-9:
            raise ValueError(f"{body.name}: validation epoch mismatch")
        yield (index, actual_day, *state[:3])
    # Independent, unevenly phased grid from 00:17 UTC to 23:43 UTC.
    params = {
        "START_TIME": "'2020-01-01 00:17'",
        "STOP_TIME": "'2035-12-31 23:43'",
        "STEP_SIZE": "256",
    }
    raw = request(cache, body, 0, params)
    _, _, rows = parse(raw, body, 0)
    if len(rows) != 257:
        raise ValueError(f"{body.name}: missing grid samples")
    for day, state in rows:
        yield (index, day, *state[:3])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cache", type=Path, required=True)
    parser.add_argument("--probe", type=int, nargs="+",
                        help="Fetch selected body IDs only without rebuilding")
    args = parser.parse_args()
    args.cache.mkdir(parents=True, exist_ok=True)
    binary = bytearray(HEADER.pack(b"HELIOV01", DAYS, len(BODIES) - 1))
    sources, oracle = [], []
    for index in args.probe or range(1, len(BODIES)):
        binary_track, source = sample(args.cache, index)
        print(source, flush=True)
        sources.append(source)
        binary.extend(binary_track)
    for index in args.probe or range(1, len(BODIES)):
        oracle.extend(validate_epochs(args.cache, index))
    if args.probe:
        return
    OUTPUT.mkdir(parents=True, exist_ok=True)
    dest = OUTPUT / "horizons.bin"
    tmp = dest.with_suffix(".tmp")
    tmp.write_bytes(binary)
    tmp.replace(dest)
    manifest = {
        "endpoint": API,
        "epoch": "2020-01-01T00:00:00Z",
        "last": "2036-01-01T00:00:00Z",
        "frame": "Geometric, J2000.0 ecliptic, UT, km and km/s",
        "sha256": hashlib.sha256(binary).hexdigest(),
        "tracks": sources,
    }
    (HERE / "sources.json").write_text(json.dumps(manifest, indent=2) + "\n")
    with (HERE / "oracle.csv").open("w", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(["id", "day_utc", "x_km", "y_km", "z_km"])
        writer.writerows(oracle)
    print(f"Stored {len(binary):,} bytes in {dest}")


if __name__ == "__main__":
    main()
