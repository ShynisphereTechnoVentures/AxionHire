import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    p=[0]
    for x in d["a"]: p.append(p[-1]+x)
    return [p[r+1]-p[l] for l,r in d["queries"]]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
