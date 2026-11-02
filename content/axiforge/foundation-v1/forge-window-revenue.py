import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d["a"]; k=d["k"]; s=sum(a[:k]); best=s
    for i in range(k,len(a)):
        s+=a[i]-a[i-k]; best=max(best,s)
    return best

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
