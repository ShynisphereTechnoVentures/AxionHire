import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    s=d["text"]; t=d["need"]
    if not t: return ""
    counts=Counter(t); missing=len(t); left=0; best=None
    for right,c in enumerate(s):
        if counts[c]>0: missing-=1
        counts[c]-=1
        while missing==0:
            if best is None or right-left+1<best[1]-best[0]: best=(left,right+1)
            counts[s[left]]+=1
            if counts[s[left]]>0: missing+=1
            left+=1
    return s[best[0]:best[1]] if best else ""

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
