"""Execute only checked-in, trusted reference programs, never student submissions.
This validates fixtures locally; it does not validate the Judge0 sandbox/deployment.
"""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
folder = root / 'content/axiforge/foundation-v1'
manifest = folder / 'problems.json'
problems = json.loads(manifest.read_text(encoding='utf-8'))
assert len(problems) == 50
assert len({p['slug'] for p in problems}) == 50
results = []
for p in problems:
    reference = (folder / p['referenceFile']).resolve()
    assert reference.parent == folder.resolve() and reference.suffix == '.py'
    tests = p['testCases']
    assert sum(not t['isHidden'] for t in tests) >= 2
    assert sum(t['isHidden'] for t in tests) >= 3
    assert len({t['order'] for t in tests}) == len(tests)
    assert len({t['input'] for t in tests}) == len(tests)
    for t in tests:
        completed = subprocess.run([sys.executable, '-I', str(reference)], input=t['input'], text=True,
                                   capture_output=True, timeout=5, check=True)
        actual = completed.stdout.strip()
        assert actual == t['expectedOutput'], f"{p['slug']} case {t['order']}: {actual!r} != {t['expectedOutput']!r}"
    results.append({'slug':p['slug'], 'passed':len(tests),
                    'referenceSha256':hashlib.sha256(reference.read_bytes()).hexdigest()})
report = {'method':'Trusted Python reference execution against independently authored expected outputs',
          'judge0Validated':False, 'problemCount':len(results), 'caseCount':sum(r['passed'] for r in results),
          'manifestSha256':hashlib.sha256(manifest.read_bytes()).hexdigest(), 'results':results}
(folder/'validation.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(f"PASS: {report['problemCount']} problems / {report['caseCount']} cases. Judge0 validation remains pending.")
