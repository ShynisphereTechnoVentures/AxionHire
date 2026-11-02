import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    adj=[[] for _ in range(d["n"])]
    for u,v in d["edges"]: adj[u].append(v); adj[v].append(u)
    color={}
    for s in range(d["n"]):
        if s in color: continue
        color[s]=0; q=deque([s])
        while q:
            u=q.popleft()
            for v in adj[u]:
                if v not in color: color[v]=1-color[u]; q.append(v)
                elif color[v]==color[u]: return False
    return True

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
