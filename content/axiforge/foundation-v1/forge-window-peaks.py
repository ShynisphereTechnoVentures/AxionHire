import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d["a"]; k=d["k"]; q=deque(); out=[]
    for i,x in enumerate(a):
        while q and q[0]<=i-k: q.popleft()
        while q and a[q[-1]]<=x: q.pop()
        q.append(i)
        if i>=k-1: out.append(a[q[0]])
    return out

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
