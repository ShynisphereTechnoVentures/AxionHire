import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d["a"]; left=s=0; best=len(a)+1
    for r,x in enumerate(a):
        s+=x
        while s>=d["target"]:
            best=min(best,r-left+1); s-=a[left]; left+=1
    return best if best<=len(a) else 0

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
