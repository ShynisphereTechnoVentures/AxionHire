import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    events=[(l,1) for l,r in d]+[(r,-1) for l,r in d]
    cur=best=0
    for _,change in sorted(events): cur+=change; best=max(best,cur)
    return best

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
