import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    s=[]; out=[]
    for x in reversed(d):
        while s and s[-1]<=x: s.pop()
        out.append(s[-1] if s else -1); s.append(x)
    return out[::-1]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
