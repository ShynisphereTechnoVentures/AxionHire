import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    out=[]
    for l,r in sorted(d):
        if out and l<=out[-1][1]: out[-1][1]=max(out[-1][1],r)
        else: out.append([l,r])
    return out

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
