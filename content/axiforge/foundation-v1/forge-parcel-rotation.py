import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d["a"]
    if not a: return []
    k=d["k"]%len(a)
    return a[-k:]+a[:-k] if k else a

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
