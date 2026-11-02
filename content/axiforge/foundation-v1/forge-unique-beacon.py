import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    c=Counter(d)
    return next((i for i,x in enumerate(d) if c[x]==1),-1)

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
