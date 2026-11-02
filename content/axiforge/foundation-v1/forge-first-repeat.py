import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    seen=set()
    for x in d:
        if x in seen: return x
        seen.add(x)
    return None

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
