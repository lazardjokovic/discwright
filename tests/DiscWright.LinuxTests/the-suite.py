#!/usr/bin/env python3
"""Run the shared suite on Linux, and hold the list of what waits to the truth.

One run of everything. Then the results are laid beside waiting-on-linux.txt:

  - a test that fails and is not on the list fails the run,
  - a test on the list that passes fails the run too, because a fix nobody
    wrote down leaves a list the next person believes,
  - a test on the list that is no longer in the suite fails the run,
  - and a test has to fail for the reason its part of the list gives. One that
    waits for cscript and starts failing over something else is a new fault
    hiding behind an old one.

A run that never happened looks exactly like a green one, so there has to be a
results file, written by this run, with more than FEWEST cases in it.

    python3 the-suite.py            build first: dotnet build -c Release
    python3 the-suite.py --in de_DE the same with the computer set to another
                                    language. German and Polish write 1,5 and
                                    Turkish has a capital i with a dot on it
    python3 the-suite.py --failing  and print every failing test with its reason,
                                    to write the list from
"""
import os
import pathlib
import re
import subprocess
import sys
import xml.etree.ElementTree as xml

HERE = pathlib.Path(__file__).resolve().parent
PROJECT = HERE / "DiscWright.LinuxTests.csproj"
RESULTS = HERE.parent.parent / "artifacts" / "linux-test-results"
FEWEST = 16000
TEAM_TEST = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}


def waiting():
    """Every test on the list, with the words its failure has to hold."""
    words, names = None, {}
    for number, line in enumerate((HERE / "waiting-on-linux.txt").read_text(encoding="utf-8").splitlines(), 1):
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        if line.startswith("fails with:"):
            words = line.split(":", 1)[1].strip()
            continue
        if words is None:
            sys.exit("waiting-on-linux.txt, line %d: a test before any 'fails with:' line." % number)
        if line in names:
            sys.exit("On the waiting list twice: " + line)
        names[line] = words
    return names


def language():
    """What the tests are run in. The runner's own words stay English."""
    its = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en", VSLANG="1033")
    if "--in" in sys.argv:
        its["LANG"] = its["LC_ALL"] = sys.argv[sys.argv.index("--in") + 1] + ".UTF-8"
    return its


def run():
    trx = RESULTS / "the-suite.trx"
    trx.unlink(missing_ok=True)
    said = subprocess.run(
        ["dotnet", "test", str(PROJECT), "-c", "Release", "--no-build", "--nologo",
         "--logger", "trx;LogFileName=the-suite.trx", "--results-directory", str(RESULTS)],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=language(), text=True, encoding="utf-8", errors="replace").stdout
    if not trx.exists():
        print(said[-4000:])
        sys.exit("The run left no results, so it did not happen.")
    cases = []
    for result in xml.parse(trx).getroot().iterfind(".//t:UnitTestResult", TEAM_TEST):
        why = result.findtext(".//t:Message", default="", namespaces=TEAM_TEST) or ""
        cases.append((result.get("testName").split("(")[0], result.get("outcome") == "Passed", why.strip()))
    return cases


def listed(title, names):
    return title + "\n  " + "\n  ".join(names)


def main():
    cases = run()
    failing = {}
    for name, passed, why in cases:
        if not passed:
            failing.setdefault(name, []).append(why)

    if "--failing" in sys.argv:
        for name in sorted(failing):
            print(name + "\t" + re.sub(r"\s+", " ", failing[name][0])[:200])
        return

    names = waiting()
    every = {name for name, _, _ in cases}
    wrong = []

    new = sorted(set(failing) - set(names))
    if new:
        wrong.append(listed("These fail on Linux and are not on the waiting list:", [
            name + ": " + re.sub(r"\s+", " ", failing[name][0])[:300] for name in new]))
    gone = sorted(set(names) - every)
    if gone:
        wrong.append(listed("On the waiting list and not in the suite any more:", gone))
    mended = sorted((set(names) & every) - set(failing))
    if mended:
        wrong.append(listed("These pass on Linux now. Take them off waiting-on-linux.txt:", mended))
    another = sorted(
        name + ": " + re.sub(r"\s+", " ", why)[:300]
        for name in set(names) & set(failing) for why in failing[name] if names[name] not in why)
    if another:
        wrong.append(listed("On the waiting list, and failing for another reason than the one it gives:", another))
    if len(cases) < FEWEST:
        wrong.append("Only %d cases ran, and there should be over %d." % (len(cases), FEWEST))

    print("%d cases ran on Linux, %d passed. %d tests wait, each for the reason the list gives." % (
        len(cases), sum(passed for _, passed, _ in cases), len(names)))
    if wrong:
        sys.exit("\n".join(wrong))


if __name__ == "__main__":
    main()
