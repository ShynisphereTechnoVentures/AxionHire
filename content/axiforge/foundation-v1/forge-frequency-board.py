import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    c=Counter(d)
    return [[x,c[x]] for x in sorted(c)]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
