import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    n=len(d)
    return n*(n+1)//2-sum(d)

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
