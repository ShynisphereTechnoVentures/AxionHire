import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    adj=[[] for _ in range(d["n"])]
    for u,v in d["edges"]: adj[u].append(v); adj[v].append(u)
    q=deque([(d["start"],0)]); seen={d["start"]}
    while q:
        u,dist=q.popleft()
        if u==d["end"]: return dist
        for v in adj[u]:
            if v not in seen: seen.add(v); q.append((v,dist+1))
    return -1

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
