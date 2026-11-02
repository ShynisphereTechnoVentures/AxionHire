import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    end=None; count=0
    for l,r in sorted(d,key=lambda x:x[1]):
        if end is None or l>=end: count+=1; end=r
    return count

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
