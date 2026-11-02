import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    adj=[[] for _ in range(d["n"])]; deg=[0]*d["n"]
    for u,v in d["edges"]: adj[u].append(v); deg[v]+=1
    q=deque(i for i,x in enumerate(deg) if x==0); count=0
    while q:
        u=q.popleft(); count+=1
        for v in adj[u]:
            deg[v]-=1
            if deg[v]==0: q.append(v)
    return count==d["n"]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
