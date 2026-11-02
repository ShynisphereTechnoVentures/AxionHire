import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    if not d: return ""
    p=d[0]
    for s in d[1:]:
        while not s.startswith(p): p=p[:-1]
    return p

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
