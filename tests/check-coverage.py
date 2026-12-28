"""Check the combined Cobertura report produced by the solution test run."""
import os
from pathlib import Path
import xml.etree.ElementTree as ET

reports = list(Path("tests/TermBlade.Tests/TestResults").glob("*/coverage.cobertura.xml"))
if not reports:
    raise SystemExit("Missing coverage report")
root = ET.parse(max(reports, key=lambda report: report.stat().st_mtime)).getroot()
failed = []
for metric, target in [("lines", 65), ("branches", 54)]:
    hit, total = (int(root.attrib[f"{metric}-{key}"]) for key in ["covered", "valid"])
    rate = 100 * hit / total
    result = f"TermBlade {metric} covered {hit}/{total} ({rate:.2f}%, minimum {target}%)"
    print(result)
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as output:
            print("- " + result, file=output)
    if rate < target:
        failed.append(metric)
if failed:
    raise SystemExit("Coverage below baseline for " + ", ".join(failed))
