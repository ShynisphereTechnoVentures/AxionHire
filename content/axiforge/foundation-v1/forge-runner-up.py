import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    v=sorted(set(d))
    return v[-2] if len(v)>1 else None

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
