import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    l=0; r=len(d)-1; lm=rm=ans=0
    while l<=r:
        if lm<=rm:
            lm=max(lm,d[l]); ans+=lm-d[l]; l+=1
        else:
            rm=max(rm,d[r]); ans+=rm-d[r]; r-=1
    return ans

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
