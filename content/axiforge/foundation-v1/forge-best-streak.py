import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    best=cur=d[0]
    for x in d[1:]: cur=max(x,cur+x); best=max(best,cur)
    return best

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
