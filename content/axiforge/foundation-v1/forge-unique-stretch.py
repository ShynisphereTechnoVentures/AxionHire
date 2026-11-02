import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    last={}; left=best=0
    for i,c in enumerate(d):
        left=max(left,last.get(c,-1)+1); last[c]=i; best=max(best,i-left+1)
    return best

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
